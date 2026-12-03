using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using Dln;

namespace CSH030Ex
{
    public sealed class CalibrationRomReadForm : Form
    {
        private static readonly int[] BaseAddresses = { 0x50, 0x52, 0x54, 0x56 };

        internal static void Open(Form owner, Global settings, string cameraId, Func<bool> inspectionRunning)
        {
            try
            {
                if (inspectionRunning()) throw new InvalidOperationException("검사와 측정을 종료한 후 EEPROM을 읽으세요.");
                CalibrationRomReader.ValidateCamera(cameraId);
                if (!EepromWindowPassword.Authorize(owner, settings.m_RootDirectory, settings.GetPassword())) return;
                string folder = Path.Combine(settings.m_RootDirectory, "DoNotTouch");
#if OFFLINE
                using (var session = new OfflineEepromConnection())
                using (var form = new CalibrationRomReadForm(session.Read, cameraId, folder, 0x50, inspectionRunning))
                    form.ShowDialog(owner);
#else
                var driver = settings.fGraph?.mDriverIC;
                if (driver == null) throw new IOException("Diolan 드라이버가 초기화되지 않았습니다.");
                using (var form = new CalibrationRomReadForm(driver.ReadCalibrationEeprom, cameraId, folder,
                    driver.m_BU242_EEPROM_Addr, inspectionRunning))
                    form.ShowDialog(owner);
#endif
            }
            catch (Exception ex)
            {
                MessageBox.Show(owner, ex.Message, "EEPROM", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        public CalibrationRomReadForm()
            : this(null, "", "", 0x50, () => false)
        {
        }

        private CalibrationRomReadForm(Action<int, int, byte[]> readRom, string cameraId, string folder,
            int preferredAddress, Func<bool> inspectionRunning)
        {
            Text = "CSH ROM Reader";
            Font = new Font("맑은 고딕", 10);
            ClientSize = new Size(640, 220);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            ShowInTaskbar = false;
            MinimizeBox = MaximizeBox = false;
            AutoScaleMode = AutoScaleMode.Font;
            var layout = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(14)
            };
            Controls.Add(layout);
            layout.Controls.Add(new Label { Text = $"카메라 ID  {cameraId}", AutoSize = true });
            layout.Controls.Add(new Label { Text = $"저장 위치  {folder}", AutoSize = true, MaximumSize = new Size(600, 0) });
            layout.Controls.Add(new Label { Text = "EEPROM 주소", AutoSize = true });
            var slave = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 165 };
            foreach (int address in BaseAddresses) slave.Items.Add($"0x{address:X2} / 0x{address + 1:X2}");
            slave.SelectedIndex = Math.Max(0, Array.IndexOf(BaseAddresses, preferredAddress));
            layout.Controls.Add(slave);
            var read = new Button { Text = "보정 3파일 읽기", AutoSize = true, Enabled = readRom != null };
            var close = new Button { Text = "닫기", AutoSize = true };
            var actions = new FlowLayoutPanel { AutoSize = true };
            actions.Controls.AddRange(new Control[] { read, close });
            layout.Controls.Add(actions);
            var status = new Label { AutoSize = true };
            layout.Controls.Add(status);
            bool busy = false;
            FormClosing += (sender, args) => { if (busy) args.Cancel = true; };
            close.Click += (sender, args) => Close();
            read.Click += async (sender, args) =>
            {
                if (busy) return;
                busy = true;
                read.Enabled = close.Enabled = slave.Enabled = false;
                try
                {
                    if (inspectionRunning()) throw new InvalidOperationException("검사와 측정을 종료한 후 EEPROM을 읽으세요.");
                    status.Text = "EEPROM 읽기 및 CRC 검증 중…";
                    await CalibrationRomReader.RestoreAsync(this, readRom, BaseAddresses[slave.SelectedIndex], cameraId, folder);
                    status.Text = "읽기 작업 종료";
                }
                catch (Exception ex)
                {
                    status.Text = "읽기 실패";
                    MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                finally
                {
                    busy = false;
                    read.Enabled = close.Enabled = slave.Enabled = true;
                }
            };
        }
    }

    public partial class AFDrvIC
    {
        internal void ReadCalibrationEeprom(int slave, int address, byte[] buffer)
        {
            var ports = DLNi2c.Where(port => port != null && port.Enabled).Distinct().ToArray();
            if (ports.Length != 1) throw new IOException("활성 Diolan I²C 포트가 하나인지 확인하세요.");
            var timeout = Stopwatch.StartNew();
            while (m_bOccupied)
            {
                if (timeout.ElapsedMilliseconds >= 2000) throw new IOException("Diolan 포트가 사용 중입니다.");
                Thread.Sleep(1);
            }
            if (F_Main.isTesting) throw new IOException("검사 중에는 EEPROM을 읽을 수 없습니다.");
            m_bOccupied = true;
            try { CalibrationEepromPort.Read(ports[0], slave, address, buffer); }
            finally { m_bOccupied = false; }
        }
    }

    internal static class CalibrationEepromPort
    {
        internal static void Read(Dln.I2cMaster.Port port, int slave, int address, byte[] buffer)
        {
            try { port.Read(slave, 2, address, buffer); }
            catch (Exception ex)
            {
                throw new IOException($"DLN 읽기 실패 · slave 0x{slave:X2}, 주소 0x{address:X4} · {ex.Message}", ex);
            }
        }
    }

#if OFFLINE
    internal sealed class OfflineEepromConnection : IDisposable
    {
        private readonly Connection connection;
        private Dln.I2cMaster.Port port;
        private bool originalEnabled;
        private int originalFrequency;
        private bool restorePort;

        internal OfflineEepromConnection()
        {
            connection = Library.Connect("localhost", Connection.DefaultPort);
            try
            {
                if (Device.Count() != 1) throw new IOException("Diolan 장치를 한 대 연결하세요.");
                var device = Device.Open(0);
                if (device.I2cMaster.Ports.Count == 0) throw new IOException("Diolan에 I²C 포트가 없습니다.");
                port = device.I2cMaster.Ports[0];
                originalEnabled = port.Enabled;
                originalFrequency = port.Frequency;
                restorePort = true;
                SetFrequency(100000);
                if (!port.Enabled) port.Enabled = true;
            }
            catch (Exception setupError)
            {
                try { Dispose(); }
                catch (Exception cleanupError) { throw new AggregateException(setupError, cleanupError); }
                throw;
            }
        }

        internal void Read(int slave, int address, byte[] buffer) =>
            CalibrationEepromPort.Read(port, slave, address, buffer);

        private void SetFrequency(int frequency)
        {
            if (port.Frequency == frequency) return;
            if (port.Enabled && port.Restrictions.Frequency == Restriction.MustBeDisabled) port.Enabled = false;
            port.Frequency = frequency;
        }

        public void Dispose()
        {
            if (!connection.Connected) return;
            try
            {
                if (restorePort)
                {
                    SetFrequency(originalFrequency);
                    if (port.Enabled != originalEnabled) port.Enabled = originalEnabled;
                }
            }
            finally { Library.Disconnect(connection); }
        }
    }
#endif

    internal static class EepromWindowPassword
    {
        internal static bool Authorize(IWin32Window owner, string rootDirectory, string adminPassword)
        {
            string path = Path.Combine(rootDirectory, "RunData", "EEPROM_PWtext.txt");
            bool create = !File.Exists(path);
            string saved = null;
            if (!create)
            {
                using (var reader = File.OpenText(path)) saved = reader.ReadLine();
                if (string.IsNullOrWhiteSpace(saved))
                    throw new InvalidDataException($"EEPROM 창 암호 파일의 첫 줄에 암호를 입력하세요.\r\n{path}");
            }

            using (var dialog = new Form
            {
                Text = create ? "EEPROM 창 암호 설정" : "EEPROM 창 암호",
                FormBorderStyle = FormBorderStyle.FixedDialog,
                StartPosition = owner == null ? FormStartPosition.CenterScreen : FormStartPosition.CenterParent,
                MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false,
                ClientSize = new Size(390, create ? 160 : 112)
            })
            {
                var layout = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown,
                    WrapContents = false, Padding = new Padding(8) };
                var password = new TextBox { UseSystemPasswordChar = true, Width = 360 };
                var repeat = new TextBox { UseSystemPasswordChar = true, Width = 360 };
                layout.Controls.Add(new Label { Text = "EEPROM 창 암호", AutoSize = true });
                layout.Controls.Add(password);
                if (create)
                {
                    layout.Controls.Add(new Label { Text = "암호 확인 (8자 이상)", AutoSize = true });
                    layout.Controls.Add(repeat);
                }
                else repeat.Dispose();

                var buttons = new FlowLayoutPanel { AutoSize = true };
                var ok = new Button { Text = "확인", DialogResult = DialogResult.OK };
                var cancel = new Button { Text = "취소", DialogResult = DialogResult.Cancel };
                buttons.Controls.AddRange(new Control[] { ok, cancel });
                layout.Controls.Add(buttons);
                dialog.Controls.Add(layout);
                dialog.AcceptButton = ok;
                dialog.CancelButton = cancel;
                dialog.Shown += (sender, args) => password.Focus();

                if (dialog.ShowDialog(owner) != DialogResult.OK) return false;
                if (string.Equals(password.Text, adminPassword, StringComparison.Ordinal))
                    throw new UnauthorizedAccessException("관리자 암호와 다른 EEPROM 창 암호를 사용하세요.");

                if (!create)
                {
                    if (!string.Equals(password.Text, saved, StringComparison.Ordinal))
                        throw new UnauthorizedAccessException("EEPROM 창 암호가 일치하지 않습니다.");
                    return true;
                }

                if (string.IsNullOrWhiteSpace(password.Text) || password.Text.Length < 8 || password.Text != repeat.Text)
                    throw new InvalidOperationException("암호는 8자 이상이어야 하고 확인 입력과 일치해야 합니다.");
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                using (var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
                using (var writer = new StreamWriter(file))
                    writer.WriteLine(password.Text);
                return true;
            }
        }
    }
}

