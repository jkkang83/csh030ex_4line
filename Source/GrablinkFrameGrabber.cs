using System;
using System.Diagnostics;
using System.Collections.Concurrent;
using System.Threading;
using Euresys.EGrabber;

namespace S2System.Vision
{
    internal sealed class GrablinkFrameGrabber : IFrameGrabber
    {
        private readonly int width;
        private readonly int height;
        private readonly ConcurrentDictionary<int, byte[]> frames = new ConcurrentDictionary<int, byte[]>();

        internal GrablinkFrameGrabber(int width, int height)
        {
            this.width = width;
            this.height = height;
        }

        public void GrabSingleFrame(int frameIndex)
        {
            ReceiveFrames(CancellationToken.None, pixels => StoreFrame(frameIndex, pixels), singleFrame: true);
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

        internal static void ConfigureStream(EGrabber grabber, int width, int height, string pixelFormat)
        {
            grabber.Device.Set<string>("CameraControlMethod", "NC");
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

        internal void ReceiveFrames(CancellationToken cancellation, Action<byte[]> receive, bool singleFrame = false)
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
                            if (previewClock.IsRunning && previewClock.ElapsedMilliseconds < 66)
                                continue;
                            receive(MyEuresys.ReadMono8Pixels(genTL, buffer, width, height, "Grablink"));
                            if (singleFrame)
                                break;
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
