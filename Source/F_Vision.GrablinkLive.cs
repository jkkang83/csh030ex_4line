using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Basler.Pylon;
using Euresys.EGrabber;
using OpenCvSharp;
using S2System.Vision;
using Camera = Basler.Pylon.Camera;
using PixelFormat = System.Drawing.Imaging.PixelFormat;
using Size = System.Drawing.Size;

namespace CSH030Ex
{
    public partial class FVision
    {
        private const string GrablinkSettingsDirectory = @"C:\CSHTest\DoNotTouch";
        private System.Windows.Forms.Timer grablinkDisplayTimer;
        private Label grablinkStatus;
        private Button saveGrablinkBmp;
        private CancellationTokenSource grablinkRun;
        private GrablinkPreviewFrame pendingGrablinkFrame;
        private byte[] displayedGrablinkPixels;
        private bool closeGrablinkWindow;
        private long grablinkReceived;
        private string grablinkFormat;

        private sealed class GrablinkPreviewFrame
        {
            internal readonly Bitmap Image;
            internal readonly byte[] Pixels;

            internal GrablinkPreviewFrame(Bitmap image, byte[] pixels)
            {
                Image = image;
                Pixels = pixels;
            }
        }

        internal static FVision CreateGrablinkLiveWindow()
        {
            var vision = new FVision();
            vision.ConfigureGrablinkLiveWindow();
            return vision;
        }

        private void ConfigureGrablinkLiveWindow()
        {
            grablinkDisplayTimer = new System.Windows.Forms.Timer { Interval = 66 };
            Load -= FVision_Load;
            VisibleChanged -= FVision_VisibleChanged;
            FormClosing -= FVision_FormClosing;
            FormClosing += CloseGrablinkLive;
            FormClosed += (sender, args) =>
            {
                grablinkDisplayTimer.Dispose();
                pictureBox2.Image?.Dispose();
                pictureBox2.Image = null;
            };

            foreach (Control control in Controls)
                control.Hide();

            btnLive2.Click -= btnLive2_Click;
            btnLive2.Click += RunGrablinkLive;
            btnHalt2.Click -= btnHalt2_Click;
            btnHalt2.Click += (sender, args) => grablinkRun?.Cancel();
            btnHalt2.Enabled = false;

            pictureBox2.DoubleClick -= ShowSubMarkView;
            pictureBox2.Dock = DockStyle.Fill;
            pictureBox2.BackColor = Color.Black;
            pictureBox2.SizeMode = PictureBoxSizeMode.Zoom;

            grablinkStatus = new Label
            {
                AutoSize = true,
                ForeColor = Color.White,
                Text = "Press Live to configure the Basler camera and start acquisition."
            };
            var commands = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
            commands.Controls.Add(btnLive2);
            commands.Controls.Add(btnHalt2);
            saveGrablinkBmp = new Button { Text = "Save Raw BMP", AutoSize = true, Enabled = false };
            saveGrablinkBmp.Click += SaveGrablinkBmp;
            commands.Controls.Add(saveGrablinkBmp);
            commands.Controls.Add(grablinkStatus);

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1 };
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.Controls.Add(commands, 0, 0);
            layout.Controls.Add(pictureBox2, 0, 1);
            Controls.Add(layout);
            layout.BringToFront();
            btnLive2.Show();
            btnHalt2.Show();
            pictureBox2.Show();

            Text = "CSH030Ex - Grablink Live";
            FormBorderStyle = FormBorderStyle.Sizable;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1100, 420);
            grablinkDisplayTimer.Tick += ShowGrablinkFrame;
        }

        private async void RunGrablinkLive(object sender, EventArgs args)
        {
            if (grablinkRun != null)
                return;

            using (var run = new CancellationTokenSource())
            {
                grablinkRun = run;
                grablinkReceived = 0;
                grablinkFormat = null;
                displayedGrablinkPixels = null;
                saveGrablinkBmp.Enabled = false;
                pictureBox2.Image?.Dispose();
                pictureBox2.Image = null;
                btnLive2.Enabled = false;
                btnHalt2.Enabled = true;
                grablinkStatus.Text = "Opening Basler camera and Grablink...";
                grablinkDisplayTimer.Start();
                try
                {
                    await Task.Run(() => AcquireGrablinkLive(run.Token));
                    grablinkStatus.Text = $"Stopped. Received buffers: {Interlocked.Read(ref grablinkReceived)}";
                }
                catch (Exception ex)
                {
                    grablinkStatus.Text = "Grablink Live failed.";
                    if (!closeGrablinkWindow)
                        MessageBox.Show(this, ex.Message, "Grablink Live", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                finally
                {
                    grablinkDisplayTimer.Stop();
                    Interlocked.Exchange(ref pendingGrablinkFrame, null)?.Image.Dispose();
                    grablinkRun = null;
                    btnLive2.Enabled = true;
                    btnHalt2.Enabled = false;
                    if (closeGrablinkWindow)
                        Close();
                }
            }
        }

        private void CloseGrablinkLive(object sender, FormClosingEventArgs args)
        {
            if (grablinkRun == null)
                return;

            args.Cancel = true;
            closeGrablinkWindow = true;
            grablinkRun.Cancel();
        }

        private void ShowGrablinkFrame(object sender, EventArgs args)
        {
            GrablinkPreviewFrame frame = Interlocked.Exchange(ref pendingGrablinkFrame, null);
            if (frame == null)
                return;

            var previous = pictureBox2.Image;
            pictureBox2.Image = frame.Image;
            displayedGrablinkPixels = frame.Pixels;
            previous?.Dispose();
            saveGrablinkBmp.Enabled = true;
            grablinkStatus.Text = $"{grablinkFormat}   Received buffers: {Interlocked.Read(ref grablinkReceived)}";
        }

        private void SaveGrablinkBmp(object sender, EventArgs args)
        {
            // The preview can keep updating while the save dialog is open.
            byte[] pixels = displayedGrablinkPixels;
            if (pixels == null)
                return;

            int width = pictureBox2.Image.Width;
            int height = pictureBox2.Image.Height;
            using (var dialog = new SaveFileDialog
            {
                Title = "Save raw Grablink Mono8 frame",
                Filter = "Bitmap (*.bmp)|*.bmp",
                DefaultExt = "bmp",
                FileName = $"Grablink_{camID0}_{width}x{height}_{DateTime.Now:yyyyMMdd_HHmmss_fff}.bmp"
            })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;

                try
                {
                    using (var raw = new Mat(height, width, MatType.CV_8UC1, pixels))
                    {
                        if (!Cv2.ImEncode(".bmp", raw, out byte[] encoded))
                            throw new IOException("Could not encode the raw Mono8 frame.");
                        File.WriteAllBytes(dialog.FileName, encoded);
                    }
                    MessageBox.Show(this, dialog.FileName, "Raw BMP saved", MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, ex.Message, "Raw BMP save failed", MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
            }
        }

        private void AcquireGrablinkLive(CancellationToken token)
        {
            if (token.IsCancellationRequested)
                return;

            int width;
            int height;
            string pixelFormat;
            string tapGeometry;
            using (Camera camera = OpenGrablinkBaslerCamera())
            {
                BaslerCam[0] = camera;
                try
                {
                    camera.Parameters[PLCamera.TriggerSelector].SetValue("AcquisitionStart");
                    camera.Parameters[PLCamera.TriggerMode].SetValue("Off");
                    camera.Parameters[PLCamera.TriggerSelector].SetValue("FrameStart");
                    camera.Parameters[PLCamera.TriggerMode].SetValue("Off");

                    ReadOrgROIFile(Path.Combine(GrablinkSettingsDirectory, "LastOrgROI" + camID0 + ".txt"), 1);
                    SetNewROIXY(0);
                    camera.Parameters[PLCamera.PixelFormat].SetValue("Mono8");
                    camera.Parameters[PLCamera.ClTapGeometry].SetValue("Geometry1X10_1Y");
                    camera.Parameters[PLCamera.ReverseY].SetValue(true);

                    // Match the reference recipe for this Grablink bench test.
                    camera.Parameters[PLCamera.GammaEnable].SetValue(true);
                    camera.Parameters[PLCamera.GammaSelector].SetValue("User");
                    SetRawGainNGamma(40, 0.95);
                    SetExposure(0, 73);

                    width = checked((int)camera.Parameters[PLCamera.Width].GetValue());
                    height = checked((int)camera.Parameters[PLCamera.Height].GetValue());
                    pixelFormat = camera.Parameters[PLCamera.PixelFormat].GetValue();
                    tapGeometry = camera.Parameters[PLCamera.ClTapGeometry].GetValue();
                    long x = camera.Parameters[PLCamera.OffsetX].GetValue();
                    long y = camera.Parameters[PLCamera.OffsetY].GetValue();
                    long gain = camera.Parameters[PLCamera.GainRaw].GetValue();
                    double gamma = camera.Parameters[PLCamera.Gamma].GetValue();
                    double exposure = camera.Parameters[PLCamera.ExposureTimeAbs].GetValue();
                    bool reverseY = camera.Parameters[PLCamera.ReverseY].GetValue();
                    if (!reverseY)
                        throw new InvalidOperationException("The Basler camera did not enable Reverse Y.");
                    grablinkFormat = FormattableString.Invariant(
                        $"{camID0}   {width} x {height} {pixelFormat}   {tapGeometry}   AOI ({x}, {y})\r\nRaw Gain {gain}   Gamma {gamma:F2}   Exposure {exposure:0.###} us   Reverse Y On");
                }
                finally
                {
                    BaslerCam[0] = null;
                }
            }

            if (pixelFormat != "Mono8" || tapGeometry != "Geometry1X10_1Y")
                throw new InvalidOperationException("Unexpected Basler output: " + grablinkFormat);
            if (token.IsCancellationRequested)
                return;

            using (var genTL = new EGenTL(CtiPath.Grablink))
            using (var grabber = new EGrabber(genTL, 0, 0))
            {
                GrablinkFrameGrabber.ConfigureStream(grabber, width, height, pixelFormat);
                if (token.IsCancellationRequested)
                    return;

                grabber.ReallocBuffers(4);
                grabber.Start(ulong.MaxValue, false);
                var previewClock = Stopwatch.StartNew();
                try
                {
                    while (!token.IsCancellationRequested)
                    {
                        using (var buffer = new ScopedBuffer(grabber, 2000))
                        {
                            bool first = Interlocked.Read(ref grablinkReceived) == 0;
                            Interlocked.Increment(ref grablinkReceived);
                            if (!first && previewClock.ElapsedMilliseconds < 66)
                                continue;

                            byte[] pixels = MyEuresys.ReadMono8Pixels(genTL, buffer, width, height, "Grablink");
                            var frame = new GrablinkPreviewFrame(CreateGrablinkBitmap(width, height, pixels), pixels);
                            Interlocked.Exchange(ref pendingGrablinkFrame, frame)?.Image.Dispose();
                            previewClock.Restart();
                        }
                    }
                }
                catch (Exception ex) when (!token.IsCancellationRequested)
                {
                    throw new InvalidOperationException($"Grablink acquisition failed ({grablinkFormat}): {ex.Message}", ex);
                }
                catch (Exception) when (token.IsCancellationRequested)
                {
                    // Halt may be requested while waiting for a frame.
                }
                finally
                {
                    grabber.Stop();
                }
            }
        }

        private Camera OpenGrablinkBaslerCamera()
        {
            string cameraIds = Path.Combine(GrablinkSettingsDirectory, "CameraID.txt");
            Exception lastError = null;
            foreach (string entry in File.ReadLines(cameraIds))
            {
                string serial = entry.Trim();
                if (serial.Length == 0)
                    continue;

                Camera camera = null;
                try
                {
                    camera = new Camera(serial);
                    camera.Open();
                    camID0 = serial;
                    return camera;
                }
                catch (Exception ex)
                {
                    camera?.Dispose();
                    lastError = ex;
                }
            }
            throw new InvalidOperationException("No Basler camera from " + cameraIds + " could be opened. "
                + lastError?.Message, lastError);
        }

        private CancellationTokenSource grablinkTriggerTest;

        internal void StartGrablinkHostInspection(int frameCount, System.Diagnostics.Stopwatch requestTime)
        {
            if (!IsHandleCreated || IsDisposed || Disposing)
            {
                ReportGrablinkTriggerFailure(true, "Open the Vision screen before starting the first trigger inspection.");
                return;
            }

            if (InvokeRequired)
            {
                BeginInvoke(new System.Action(() => StartGrablinkHostInspection(frameCount, requestTime)));
                return;
            }

            StartGrablinkTriggerTest(frameCount, fromHost: true, requestTime: requestTime);
        }

        private void ReportGrablinkTriggerFailure(bool fromHost, string message)
        {
            if (fromHost)
                m__G.fManage.ReplyGrablinkTriggerError(message);
            else if (!IsDisposed)
                tbVsnLog.AppendText("Grablink Trigger Grab: " + message + Environment.NewLine);
        }

        private async void StartGrablinkTriggerTest(int frameCount = GrablinkFrameGrabber.TriggerBurstFrameCount,
            bool fromHost = false, System.Diagnostics.Stopwatch requestTime = null)
        {
            if (grablinkTriggerTest != null || bLiveFindMark || bThreadManualFindMarks || !bFinishThreadManualFindMarks)
            {
                ReportGrablinkTriggerFailure(fromHost, "Vision is busy with another capture or mark search.");
                return;
            }
            if (!mLoaded || BaslerCam[0] == null)
            {
                ReportGrablinkTriggerFailure(fromHost, "Initialize the Basler camera before starting Trigger Grab.");
                return;
            }

            var camera = m__G.oCam[0];
            var parameters = BaslerCam[0].Parameters;
            var run = new CancellationTokenSource();
            double? previousExposure = null;
            string previousExposureMode = null;
            byte[] hostResponse = null;
            bool liveEnabled = btnLive2.Enabled;
            bool singleEnabled = button7.Enabled;
            bool findMarksEnabled = btnFindMarks.Enabled;
            string triggerButtonText = button11.Text;
            grablinkTriggerTest = run;
            button11.Text = "Arming...";
            button11.Enabled = false;
            btnLive2.Enabled = false;
            button7.Enabled = false;
            btnFindMarks.Enabled = false;
            tbGrabbedFrame.Text = "0";

            try
            {
                GrabHalt();
                m__G.mDoingStatus = "Checking Vision";
                if (parameters[PLCamera.Width].GetValue() != 1800 || parameters[PLCamera.Height].GetValue() != 342 ||
                    camera.SizeX != 1800 || camera.SizeY != 342)
                    throw new InvalidOperationException("Euresys triggered capture requires the verified 1800 x 342 camera AOI.");

                previousExposure = parameters[PLCamera.ExposureTimeAbs].GetValue();
                previousExposureMode = parameters[PLCamera.ExposureMode].GetValue();
                ConfigureGrablinkCamera();
                parameters[PLCamera.TriggerSource].SetValue("CC1");
                var activation = parameters[PLCamera.TriggerActivation];
                if (activation.IsWritable)
                    activation.SetValue("RisingEdge");
                if (previousExposureMode != "Timed")
                    parameters[PLCamera.ExposureMode].SetValue("Timed");
                parameters[PLCamera.ExposureTimeAbs].SetValue(73);
                parameters[PLCamera.TriggerMode].SetValue("On");

                if (fromHost)
                {
                    hostResponse = await Task.Run(() => m__G.fManage.RunGrablinkHostInspection(frameCount, run.Token, requestTime));
                    return;
                }

                m__G.fGraph.Drive_LEDs(mLEDcurrent[0], mLEDcurrent[1]);
                await Task.Delay(50, run.Token);
                tbVsnLog.AppendText("Grablink Trigger Grab: arming..." + Environment.NewLine);
                IProgress<string> status = new Progress<string>(message =>
                {
                    if (!IsDisposed && grablinkTriggerTest == run && !run.IsCancellationRequested)
                    {
                        button11.Text = "READY";
                        tbVsnLog.AppendText(message + Environment.NewLine);
                    }
                });

                var result = await Task.Run(() => camera.CaptureGrablinkTriggerBurst(run.Token,
                    () => status.Report("READY: send one AFG burst (1 kHz, 5 pulses) within 15 s.")));
                if (IsDisposed)
                    return;

                tbGrabbedFrame.Text = result.Received.ToString();
                if (result.LastFrame != null)
                    UpdateGrablinkVisionPreview(this, EventArgs.Empty);

                int expected = GrablinkFrameGrabber.TriggerBurstFrameCount;
                bool passed = result.Input == expected && result.Received == expected && result.Lost == 0;
                tbVsnLog.AppendText($"Grablink Trigger Grab {(passed ? "PASS" : "FAIL")} | LIN1 {result.Input} | Lost {result.Lost} | Received {result.Received}/{expected}" + Environment.NewLine);
                if (result.ReceiveError != null)
                    tbVsnLog.AppendText(result.ReceiveError + Environment.NewLine);
            }
            catch (OperationCanceledException) when (run.IsCancellationRequested)
            {
                ReportGrablinkTriggerFailure(fromHost, "Trigger Grab cancelled.");
            }
            catch (Exception ex)
            {
                ReportGrablinkTriggerFailure(fromHost, ex.Message);
            }
            finally
            {
                try
                {
                    if (previousExposure.HasValue)
                    {
                        ConfigureGrablinkCamera();
                        if (parameters[PLCamera.ExposureMode].GetValue() != previousExposureMode)
                            parameters[PLCamera.ExposureMode].SetValue(previousExposureMode);
                        parameters[PLCamera.ExposureTimeAbs].SetValue(previousExposure.Value);
                    }
                }
                catch (Exception ex)
                {
                    string message = "Could not restore Basler settings: " + ex.Message;
                    if (hostResponse != null)
                    {
                        hostResponse = null;
                        ReportGrablinkTriggerFailure(fromHost, message);
                    }
                    else if (!IsDisposed)
                        tbVsnLog.AppendText(message + Environment.NewLine);
                }
                finally
                {
                    bool cancelled = run.IsCancellationRequested;
                    grablinkTriggerTest = null;
                    run.Dispose();
                    if (!IsDisposed)
                    {
                        button11.Text = triggerButtonText;
                        button11.Enabled = true;
                        btnLive2.Enabled = liveEnabled;
                        button7.Enabled = singleEnabled;
                        btnFindMarks.Enabled = findMarksEnabled;
                        try
                        {
                            GrabHalt();
                        }
                        catch (Exception ex)
                        {
                            tbVsnLog.AppendText("Trigger Grab cleanup: " + ex.Message + Environment.NewLine);
                        }
                    }

                    if (hostResponse != null)
                    {
                        if (cancelled)
                            ReportGrablinkTriggerFailure(fromHost, "Trigger inspection cancelled.");
                        else
                            m__G.fManage.SendGrablinkHostResult(hostResponse, requestTime);
                    }
                }
            }
        }

        private System.Windows.Forms.Timer grablinkVisionPreviewTimer;
        private byte[] displayedVisionPixels;
        private Bitmap grablinkVisionBitmap;

        private void AttachGrablinkVisionPreview()
        {
            if (grablinkVisionPreviewTimer != null)
                return;

            panelCam0.EnableBufferedPainting();
            grablinkVisionPreviewTimer = new System.Windows.Forms.Timer { Interval = GrablinkFrameGrabber.PreviewIntervalMs };
            grablinkVisionPreviewTimer.Tick += UpdateGrablinkVisionPreview;
            panelCam0.Paint += PaintGrablinkVisionPreview;
            panelCam0.Resize += (sender, args) => panelCam0.Invalidate();
            panelCam0.Disposed += (sender, args) =>
            {
                grablinkVisionPreviewTimer.Dispose();
                grablinkVisionPreviewTimer = null;
                grablinkVisionBitmap?.Dispose();
                grablinkVisionBitmap = null;
                displayedVisionPixels = null;
            };
            grablinkVisionPreviewTimer.Start();
        }

        private void UpdateGrablinkVisionPreview(object sender, EventArgs e)
        {
            VisionCamera camera = m__G.oCam[0];
            byte[] pixels = camera.GrablinkPreviewPixels;
            if (ReferenceEquals(pixels, displayedVisionPixels))
                return;

            Bitmap nextBitmap = pixels == null ? null : CreateGrablinkBitmap(camera.SizeX, camera.SizeY, pixels);
            grablinkVisionBitmap?.Dispose();
            grablinkVisionBitmap = nextBitmap;
            displayedVisionPixels = pixels;
            panelCam0.Invalidate();
        }

        private void PaintGrablinkVisionPreview(object sender, PaintEventArgs e)
        {
            if (grablinkVisionBitmap == null)
                return;

            float scale = Math.Min((float)panelCam0.ClientSize.Width / grablinkVisionBitmap.Width,
                (float)panelCam0.ClientSize.Height / grablinkVisionBitmap.Height);
            float width = grablinkVisionBitmap.Width * scale;
            float height = grablinkVisionBitmap.Height * scale;
            var bounds = new RectangleF((panelCam0.ClientSize.Width - width) / 2,
                (panelCam0.ClientSize.Height - height) / 2, width, height);
            e.Graphics.DrawImage(grablinkVisionBitmap, bounds);

            foreach (var crop in m__G.oCam[0].mSrcCropRect)
            {
                if (crop.Width > 0 && crop.Height > 0)
                    e.Graphics.DrawRectangle(Pens.Lime, bounds.X + crop.X * scale, bounds.Y + crop.Y * scale,
                        crop.Width * scale, crop.Height * scale);
            }
        }

        private static Bitmap CreateGrablinkBitmap(int width, int height, byte[] pixels)
        {
            var bitmap = new Bitmap(width, height, PixelFormat.Format8bppIndexed);
            try
            {
                ColorPalette palette = bitmap.Palette;
                for (int value = 0; value < palette.Entries.Length; value++)
                    palette.Entries[value] = Color.FromArgb(value, value, value);
                bitmap.Palette = palette;

                var rectangle = new Rectangle(0, 0, width, height);
                BitmapData data = bitmap.LockBits(rectangle, ImageLockMode.WriteOnly, PixelFormat.Format8bppIndexed);
                try
                {
                    for (int row = 0; row < height; row++)
                        Marshal.Copy(pixels, row * width, IntPtr.Add(data.Scan0, row * data.Stride), width);
                }
                finally
                {
                    bitmap.UnlockBits(data);
                }
                return bitmap;
            }
            catch
            {
                bitmap.Dispose();
                throw;
            }
        }
    }
}
