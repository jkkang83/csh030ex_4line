using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CSH030Ex
{
    internal static class CalibrationRomReader
    {
        private const int HeaderSize = 256;
        private static readonly byte[] Magic = Encoding.ASCII.GetBytes("EECAL001");
        private static readonly string[] Names = { "CropPos", "LastOrgROI", "ScaleNTheta" };
        private static readonly string[] Extensions = { ".xml", ".txt", ".txt" };
        private static readonly int[] OldOffsets = { 0x100, 0x1100, 0x1900 };
        private static readonly int[] OldLimits = { 4096, 2048, 7936 };
        private static readonly int[] CurrentOffsets = { 0x100, 0x2100, 0x4100 };

        internal static void ValidateCamera(string cameraId)
        {
            if (string.IsNullOrEmpty(cameraId) || !Regex.IsMatch(cameraId, @"\A[A-Za-z0-9_-]{1,16}\z"))
                throw new InvalidOperationException("현재 카메라 ID를 확인하세요.");
        }

        internal static string[] FilePaths(string folder, string cameraId)
        {
            ValidateCamera(cameraId);
            return Names.Select((name, i) => Path.Combine(folder, name + cameraId + Extensions[i])).ToArray();
        }

        internal static async Task RestoreAsync(Form owner, Action<int, int, byte[]> read, int baseSlave, string cameraId, string folder)
        {
            string[] paths = FilePaths(folder, cameraId);
            var set = await Task.Run(() => Read(read, cameraId, baseSlave));
            if (owner.IsDisposed || owner.Disposing) return;

            var updates = new List<FileUpdate>();
            int kept = 0, identical = 0;
            for (int i = 0; i < paths.Length; i++)
            {
                string path = paths[i];
                byte[] existing = File.Exists(path) ? File.ReadAllBytes(path) : null;
                if (existing != null)
                {
                    if (existing.SequenceEqual(set.Files[i]))
                    {
                        identical++;
                        continue;
                    }
                    DialogResult choice = ShowDifference(owner, Path.GetFileName(path), existing, set.Files[i]);
                    if (choice == DialogResult.Cancel) return;
                    if (choice != DialogResult.Yes)
                    {
                        kept++;
                        continue;
                    }
                }
                updates.Add(new FileUpdate(path, existing, set.Files[i]));
            }

            await Task.Run(() => Save(updates, folder));
            if (!owner.IsDisposed)
                MessageBox.Show(owner, $"ROM {set.Bank} 영역 · 저장 {updates.Count}개 · 기존 유지 {kept}개 · 동일 {identical}개\r\n{folder}",
                    "보정 파일 복원", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        internal sealed class RomSet
        {
            internal readonly string Bank;
            internal readonly byte[][] Files;
            internal RomSet(string bank, byte[][] files) { Bank = bank; Files = files; }
        }

        internal static RomSet Read(Action<int, int, byte[]> read, string cameraId, int baseSlave)
        {
            ValidateBaseSlave(baseSlave);
            var errors = new List<string>();
            var a = TryReadBank(read, baseSlave, cameraId, "A", 0, errors);
            var b = TryReadBank(read, baseSlave, cameraId, "B", 0x10000, errors);
            return a ?? b ?? throw new InvalidDataException($"카메라 {cameraId}의 유효한 ROM 세트가 없습니다.\r\n{string.Join("\r\n", errors)}");
        }

        private static RomSet TryReadBank(Action<int, int, byte[]> read, int baseSlave, string cameraId, string bank, int start, List<string> errors)
        {
            try
            {
                byte[] header = ReadBytes(read, baseSlave, start, HeaderSize);
                int version = header[8] | (header[9] << 8);
                if (!Magic.SequenceEqual(header.Take(8)) || version < 1 || version > 3 ||
                    (header[10] | (header[11] << 8)) != HeaderSize || header[20] != 1 ||
                    header[21] < 1 || header[21] > 16 || header[22] != Names.Length ||
                    ReadUInt32(header, 252) != Crc32(header, 252))
                    throw new InvalidDataException("헤더 형식 또는 CRC 오류");

                string storedId = Encoding.ASCII.GetString(header, 24, header[21]);
                if (!string.Equals(storedId, cameraId, StringComparison.Ordinal))
                    throw new InvalidDataException($"카메라 ID 불일치 (ROM: {storedId})");

                var files = new byte[Names.Length][];
                for (int i = 0; i < files.Length; i++)
                {
                    uint length = ReadUInt32(header, 40 + 8 * i);
                    int limit = version == 1 ? OldLimits[i] : 8192;
                    if (length == 0 || length > limit) throw new InvalidDataException($"{Names[i]} 길이 오류");
                    int offset = version == 1 ? OldOffsets[i] : CurrentOffsets[i];
                    files[i] = ReadBytes(read, baseSlave, start + offset, (int)length);
                    if (ReadUInt32(header, 44 + 8 * i) != Crc32(files[i], files[i].Length))
                        throw new InvalidDataException($"{Names[i]} CRC 오류");
                }
                return new RomSet(bank, files);
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidDataException)
            {
                errors.Add($"{bank} 영역: {ex.Message}");
                return null;
            }
        }

        private static byte[] ReadBytes(Action<int, int, byte[]> read, int baseSlave, int address, int length)
        {
            var bytes = new byte[length];
            for (int offset = 0; offset < length;)
            {
                int current = address + offset;
                int wordAddress = current & 0xFFFF;
                int count = Math.Min(256, Math.Min(length - offset, 0x10000 - wordAddress));
                var chunk = new byte[count];
                read(baseSlave | (current >> 16), wordAddress, chunk);
                Buffer.BlockCopy(chunk, 0, bytes, offset, count);
                offset += count;
            }
            return bytes;
        }

        private static void ValidateBaseSlave(int address)
        {
            if (address != 0x50 && address != 0x52 && address != 0x54 && address != 0x56)
                throw new ArgumentOutOfRangeException(nameof(address), "EEPROM 기본 슬레이브 주소가 잘못됐습니다.");
        }

        private static uint ReadUInt32(byte[] bytes, int index) =>
            (uint)bytes[index] | ((uint)bytes[index + 1] << 8) | ((uint)bytes[index + 2] << 16) | ((uint)bytes[index + 3] << 24);

        internal static uint Crc32(byte[] bytes, int length)
        {
            uint crc = uint.MaxValue;
            for (int i = 0; i < length; i++)
            {
                crc ^= bytes[i];
                for (int bit = 0; bit < 8; bit++)
                    crc = (crc >> 1) ^ ((crc & 1) != 0 ? 0xEDB88320u : 0);
            }
            return ~crc;
        }

        private sealed class FileUpdate
        {
            internal readonly string Path;
            internal readonly byte[] Existing;
            internal readonly byte[] Data;
            internal FileUpdate(string path, byte[] existing, byte[] data) { Path = path; Existing = existing; Data = data; }
        }

        private static void Save(List<FileUpdate> updates, string folder)
        {
            if (updates.Count == 0) return;
            Directory.CreateDirectory(folder);
            var staged = new List<string>();
            try
            {
                foreach (var update in updates)
                {
                    string temp = System.IO.Path.Combine(folder, ".rom-" + Guid.NewGuid().ToString("N") + ".tmp");
                    using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write))
                    {
                        staged.Add(temp);
                        stream.Write(update.Data, 0, update.Data.Length);
                    }
                    if (!File.ReadAllBytes(temp).SequenceEqual(update.Data))
                        throw new IOException($"저장 데이터 비교 실패: {update.Path}");
                }
                foreach (var update in updates)
                {
                    if (update.Existing == null)
                    {
                        if (File.Exists(update.Path) || Directory.Exists(update.Path))
                            throw new IOException($"비교 중 대상이 생성됐습니다. 다시 시도하세요: {update.Path}");
                    }
                    else if (!File.Exists(update.Path) || !File.ReadAllBytes(update.Path).SequenceEqual(update.Existing))
                        throw new IOException($"비교 중 기존 파일이 변경됐습니다. 다시 시도하세요: {update.Path}");
                }
                for (int i = 0; i < updates.Count; i++)
                {
                    var update = updates[i];
                    if (update.Existing == null) File.Move(staged[i], update.Path);
                    else File.Replace(staged[i], update.Path, null);
                }
            }
            finally
            {
                foreach (string temp in staged)
                {
                    try { File.Delete(temp); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
        }

        private static DialogResult ShowDifference(Form owner, string name, byte[] existing, byte[] fromRom)
        {
            int first = 0;
            while (first < Math.Min(existing.Length, fromRom.Length) && existing[first] == fromRom[first]) first++;
            using (var form = new Form { Text = name + " 비교", StartPosition = FormStartPosition.CenterParent,
                ClientSize = new Size(1000, 560), MinimumSize = new Size(650, 350), ShowInTaskbar = false })
            {
                var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4, Padding = new Padding(10) };
                layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
                layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
                layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
                layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                var summary = new Label { AutoSize = true, Text = $"첫 바이트 차이: 0x{first:X} · PC {ByteAt(existing, first)} / ROM {ByteAt(fromRom, first)}. 표시된 색은 내용이 다른 줄입니다." };
                layout.Controls.Add(summary, 0, 0);
                layout.SetColumnSpan(summary, 2);
                layout.Controls.Add(new Label { AutoSize = true, Text = $"기존 PC 파일 ({existing.Length:N0} 바이트)" }, 0, 1);
                layout.Controls.Add(new Label { AutoSize = true, Text = $"EEPROM 파일 ({fromRom.Length:N0} 바이트)" }, 1, 1);
                string[] pc = ReadLines(existing), rom = ReadLines(fromRom);
                var left = DiffPane(pc, rom);
                var right = DiffPane(rom, pc);
                layout.Controls.Add(left, 0, 2);
                layout.Controls.Add(right, 1, 2);

                var romButton = new Button { Text = "ROM 파일로 교체", DialogResult = DialogResult.Yes, AutoSize = true };
                var keepButton = new Button { Text = "기존 파일 유지", DialogResult = DialogResult.No, AutoSize = true };
                var cancelButton = new Button { Text = "전체 취소", DialogResult = DialogResult.Cancel, AutoSize = true };
                var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.RightToLeft };
                buttons.Controls.AddRange(new Control[] { cancelButton, keepButton, romButton });
                layout.Controls.Add(buttons, 0, 3);
                layout.SetColumnSpan(buttons, 2);
                form.Controls.Add(layout);
                form.AcceptButton = keepButton;
                form.CancelButton = cancelButton;
                form.Shown += (sender, args) =>
                {
                    ScrollToDifference(left, pc, rom);
                    ScrollToDifference(right, rom, pc);
                    keepButton.Focus();
                };
                return form.ShowDialog(owner);
            }
        }

        private static string ByteAt(byte[] bytes, int index) => index < bytes.Length ? $"0x{bytes[index]:X2}" : "끝";

        private static string[] ReadLines(byte[] bytes)
        {
            using (var reader = new StreamReader(new MemoryStream(bytes), Encoding.UTF8, true))
                return reader.ReadToEnd().Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        }

        private static RichTextBox DiffPane(string[] lines, string[] other)
        {
            var pane = new RichTextBox { Dock = DockStyle.Fill, ReadOnly = true, WordWrap = false,
                DetectUrls = false, Font = new Font("Consolas", 10), Text = string.Join("\n", lines) };
            int position = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                if ((i >= other.Length || !string.Equals(lines[i], other[i], StringComparison.Ordinal)) && lines[i].Length > 0)
                {
                    pane.Select(position, lines[i].Length);
                    pane.SelectionBackColor = Color.LemonChiffon;
                }
                position += lines[i].Length + 1;
            }
            pane.Select(0, 0);
            return pane;
        }

        private static void ScrollToDifference(RichTextBox pane, string[] lines, string[] other)
        {
            int line = 0;
            while (line < Math.Min(lines.Length, other.Length) && lines[line] == other[line]) line++;
            int offset = pane.GetFirstCharIndexFromLine(Math.Min(line, lines.Length - 1));
            if (offset < 0) return;
            pane.Select(offset, 0);
            pane.ScrollToCaret();
        }
    }

}
