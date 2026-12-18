using System;
using System.Diagnostics;
using System.Collections.Concurrent;
using System.Threading;
using Euresys.EGrabber;

namespace S2System.Vision
{
    internal sealed class GrablinkFrameGrabber : IFrameGrabber
    {
        internal const int PreviewIntervalMs = 33;

        private readonly int width;
        private readonly int height;
        private readonly ConcurrentDictionary<int, byte[]> frames = new ConcurrentDictionary<int, byte[]>();
        private EGenTL singleFrameGenTL;
        private EGrabber singleFrameGrabber;

        internal GrablinkFrameGrabber(int width, int height)
        {
            this.width = width;
            this.height = height;
        }

        public void GrabSingleFrame(int frameIndex)
        {
#if DEBUG
            var timing = Stopwatch.StartNew();
            bool reused = singleFrameGrabber != null;
#endif
            try
            {
                OpenSingleFrameSession();
#if DEBUG
                double opened = timing.Elapsed.TotalMilliseconds;
#endif

                byte[] pixels;
                // Fill exactly one buffer so the next request cannot consume a queued frame from this one.
                singleFrameGrabber.Start(1UL, false);
#if DEBUG
                double started = timing.Elapsed.TotalMilliseconds;
                double received;
                double copied;
#endif
                try
                {
                    using (var buffer = new ScopedBuffer(singleFrameGrabber, 2000))
                    {
#if DEBUG
                        received = timing.Elapsed.TotalMilliseconds;
#endif
                        pixels = MyEuresys.ReadMono8Pixels(singleFrameGenTL, buffer, width, height, "Grablink");
                    }
#if DEBUG
                    copied = timing.Elapsed.TotalMilliseconds;
#endif
                }
                finally
                {
                    singleFrameGrabber.Stop();
                }

                StoreFrame(frameIndex, pixels);
#if DEBUG
                Debug.WriteLine($"[SingleGrab Euresys SDK] {(reused ? "reuse" : "first")} | setup {opened:F2} ms | start {started - opened:F2} ms | wait {received - started:F2} ms | copy {copied - received:F2} ms | stop/store {timing.Elapsed.TotalMilliseconds - copied:F2} ms");
#endif
            }
            catch
            {
                CloseSingleFrameSession();
                throw;
            }
        }

        private void OpenSingleFrameSession()
        {
            if (singleFrameGrabber != null)
                return;

            singleFrameGenTL = new EGenTL(CtiPath.Grablink);
            singleFrameGrabber = new EGrabber(singleFrameGenTL, 0, 0);
            ConfigureStream(singleFrameGrabber, width, height, "Mono8");
            singleFrameGrabber.ReallocBuffers(4);
        }

        internal void CloseSingleFrameSession()
        {
            EGrabber grabber = singleFrameGrabber;
            EGenTL genTL = singleFrameGenTL;
            singleFrameGrabber = null;
            singleFrameGenTL = null;

            try
            {
                grabber?.Dispose();
            }
            finally
            {
                genTL?.Dispose();
            }
        }

        internal void StoreFrame(int frameIndex, byte[] pixels)
        {
            frames[frameIndex] = pixels;
        }

        internal byte[] GetFrame(int frameIndex)
        {
            if (!frames.TryGetValue(frameIndex, out byte[] pixels))
                throw new InvalidOperationException("Grab a frame before reading its image.");
            return pixels;
        }

        public void CopyFrame(int frameIndex, int width, int height, byte[] destination)
        {
            if (width != this.width || height != this.height)
                throw new ArgumentException("The requested dimensions do not match the Grablink frame.");
            System.Buffer.BlockCopy(GetFrame(frameIndex), 0, destination, 0, checked(width * height));
        }

        internal static void ConfigureStream(EGrabber grabber, int width, int height, string pixelFormat,
            string cameraControlMethod = "NC")
        {
            grabber.Device.Set<string>("CameraControlMethod", cameraControlMethod);
            grabber.Stream.Set<string>("ImageFormatSource", "DataStream");
            grabber.Stream.Set<long>("RemoteWidth", width);
            grabber.Stream.Set<long>("RemoteHeight", height);
            grabber.Stream.Set<string>("RemotePixelFormat", pixelFormat);
            grabber.Stream.Set<string>("DeviceTapGeometrySource", "DataStream");
            grabber.Stream.Set<string>("RemoteDeviceTapGeometry", "Geometry_1X10_1Y");

            string status = grabber.Stream.Get<string>("StreamConfigurationStatus");
            if (status != "OK")
                throw new InvalidOperationException("Grablink stream configuration: " + status);
        }

        internal const int TriggerBurstFrameCount = 5;
        internal const int TriggerBurstWaitSeconds = 15;

        internal sealed class TriggerBurstResult
        {
            internal int Received { get; set; }
            internal uint Input { get; set; }
            internal uint Lost { get; set; }
            internal byte[] LastFrame { get; set; }
            internal string ReceiveError { get; set; }
        }

        internal void ClearStoredFrames()
        {
            frames.Clear();
        }

        internal TriggerBurstResult ReceiveTriggerBurst(CancellationToken cancellation, System.Action armed,
            int frameCount, Action<int, byte[], ulong> storeCapturedFrame)
        {
            using (var genTL = new EGenTL(CtiPath.Grablink))
            using (var grabber = new EGrabber(genTL, 0, 0))
            {
                grabber.Interface.Set<string>("LineSelector", "TTLIO11");
                grabber.Interface.Set<string>("LineMode", "Input");
                grabber.Interface.Set<bool>("LineInverter", false);
                grabber.Interface.Set<string>("LineInputToolSelector", "LIN1");
                grabber.Interface.Set<string>("LineInputToolSource", "TTLIO11");
                grabber.Interface.Set<string>("LineInputToolActivation", "RisingEdge");
                grabber.Interface.Set<string>("EventSelector", "LIN1");

                ConfigureStream(grabber, width, height, "Mono8", "RC");
                grabber.Device.Set<string>("CycleTriggerSource", "LIN1");
                grabber.Device.Set<string>("CameraControlLineSelector", "CC1");
                grabber.Device.Set<string>("CameraControlLineSource", "CameraTrigger");
                grabber.Device.Set<bool>("ExposureReadoutOverlap", true);
                grabber.Device.Set<double>("CycleMinimumPeriod", 990.0);
                grabber.Device.Set<long>("CycleMaxPendingTriggerCount", 0);

                grabber.ReallocBuffers(64);
                cancellation.ThrowIfCancellationRequested();

                var result = new TriggerBurstResult();
                grabber.Start((ulong)frameCount, false);
                try
                {
                    long initialInput = grabber.Interface.Get<long>("EventCount");
                    long initialLost = grabber.Device.Get<long>("CycleLostTriggerCount");
                    var wait = Stopwatch.StartNew();
                    armed();

                    // Poll the input so Halt does not wait for a long buffer receive when no pulse arrives.
                    while (grabber.Interface.Get<long>("EventCount") == initialInput &&
                        wait.Elapsed < TimeSpan.FromSeconds(TriggerBurstWaitSeconds))
                    {
                        if (cancellation.WaitHandle.WaitOne(10))
                            cancellation.ThrowIfCancellationRequested();
                    }

                    cancellation.ThrowIfCancellationRequested();
                    if (grabber.Interface.Get<long>("EventCount") != initialInput)
                    {
                        while (result.Received < frameCount)
                        {
                            cancellation.ThrowIfCancellationRequested();
                            try
                            {
                                using (var buffer = new ScopedBuffer(grabber, 500))
                                {
                                    result.LastFrame = MyEuresys.ReadMono8Pixels(genTL, buffer, width, height, "Grablink");
                                    if (storeCapturedFrame != null)
                                    {
                                        ulong timestamp = buffer.GetInfo<ulong>(BUFFER_INFO_CMD.BUFFER_INFO_TIMESTAMP);
                                        storeCapturedFrame(result.Received, result.LastFrame, timestamp);
                                    }
                                }
                                result.Received++;
                            }
                            catch (Exception ex)
                            {
                                cancellation.ThrowIfCancellationRequested();
                                result.ReceiveError = ex.Message;
                                break;
                            }
                        }
                    }

                    result.Input = unchecked((uint)(grabber.Interface.Get<long>("EventCount") - initialInput));
                    result.Lost = unchecked((uint)(grabber.Device.Get<long>("CycleLostTriggerCount") - initialLost));
                    return result;
                }
                finally
                {
                    grabber.Stop();
                }
            }
        }

        internal void ReceiveFrames(CancellationToken cancellation, Action<byte[]> receive)
        {
            using (var genTL = new EGenTL(CtiPath.Grablink))
            using (var grabber = new EGrabber(genTL, 0, 0))
            {
                ConfigureStream(grabber, width, height, "Mono8");
                grabber.ReallocBuffers(4);
                grabber.Start(ulong.MaxValue, false);
                try
                {
                    var previewClock = new Stopwatch();
                    while (!cancellation.IsCancellationRequested)
                    {
                        using (var buffer = new ScopedBuffer(grabber, 2000))
                        {
                            if (cancellation.IsCancellationRequested)
                                break;
                            if (previewClock.IsRunning && previewClock.ElapsedMilliseconds < PreviewIntervalMs)
                                continue;
                            receive(MyEuresys.ReadMono8Pixels(genTL, buffer, width, height, "Grablink"));
                            previewClock.Restart();
                        }
                    }
                }
                catch (Exception) when (cancellation.IsCancellationRequested)
                {
                    // Halt can be requested while a receive is pending.
                }
                finally
                {
                    grabber.Stop();
                }
            }
        }
    }
}
