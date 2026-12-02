using System;
using System.IO;
using System.Runtime.InteropServices;
using Euresys.EGrabber;

namespace S2System.Vision
{
    internal sealed class MyEuresys : IFrameGrabber
    {
        internal const int MaxReplayFrames = 100;
        private const int BufferCount = 4;
        private const int ReceiveTimeoutMs = 2000;
        private readonly int frameWidth;
        private readonly int frameHeight;
        private byte[][] frames;

        internal int ReceivedFrameCount { get; private set; }

        internal MyEuresys(int width, int height)
        {
            if (width <= 0 || height <= 0)
                throw new ArgumentException("The configured camera ROI must have a positive size.");

            frameWidth = width;
            frameHeight = height;
        }

        public void GrabSingleFrame(int frameIndex)
        {
            if (frameIndex != 0)
                throw new ArgumentOutOfRangeException(nameof(frameIndex));

            GrabFrames(1);
        }

        internal void GrabFrames(int frameCount)
        {
            if (frameCount < 1 || frameCount > MaxReplayFrames)
                throw new ArgumentOutOfRangeException(nameof(frameCount));

            frames = null;
            ReceivedFrameCount = 0;
            var captured = new byte[frameCount][];
            using (var genTL = new EGenTL(CtiPath.Playlink))
            using (var grabber = new EGrabber(genTL, 0, 0))
            {
                string producerPath = grabber.System.GetInfo<string>(TL_INFO_CMD.TL_INFO_PATHNAME);
                if (!string.Equals(Path.GetFileName(producerPath), "playlink.cti", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("The opened GenTL producer is not playlink.cti.");

                if (frameCount == 1)
                    grabber.ReallocBuffers(1);
                else
                    grabber.ReallocBuffers(BufferCount);
                grabber.Start((ulong)frameCount);
                try
                {
                    for (int index = 0; index < frameCount; index++)
                    {
                        try
                        {
                            using (var buffer = new ScopedBuffer(grabber, ReceiveTimeoutMs))
                            {
                                captured[index] = ReadPixels(genTL, buffer);
                            }
                            ReceivedFrameCount++;
                        }
                        catch (Exception ex)
                        {
                            throw new InvalidOperationException(
                                $"Playlink received {index}/{frameCount} frames. Frame {index + 1}: {ex.Message}", ex);
                        }
                    }
                }
                finally
                {
                    grabber.Stop();
                }
            }

            frames = captured;
        }

        internal ulong GetFrameFingerprint(int frameIndex)
        {
            // FNV-1a over the packed Mono8 pixels, as recorded in the converter manifest.
            ulong hash = 14695981039346656037UL;
            foreach (byte pixel in GetFrame(frameIndex))
                hash = unchecked((hash ^ pixel) * 1099511628211UL);

            return hash;
        }

        private byte[] GetFrame(int frameIndex)
        {
            if (frames == null)
                throw new InvalidOperationException("Grab Playlink frames before reading their pixels.");
            if (frameIndex < 0 || frameIndex >= frames.Length)
                throw new ArgumentOutOfRangeException(nameof(frameIndex));

            return frames[frameIndex];
        }

        private byte[] ReadPixels(EGenTL genTL, ScopedBuffer buffer)
        {
            return ReadMono8Pixels(genTL, buffer, frameWidth, frameHeight, "Playlink");
        }

        internal static byte[] ReadMono8Pixels(EGenTL genTL, ScopedBuffer buffer,
            int frameWidth, int frameHeight, string source)
        {
            ulong width = buffer.GetInfo<ulong>(BUFFER_INFO_CMD.BUFFER_INFO_WIDTH);
            ulong height = buffer.GetInfo<ulong>(BUFFER_INFO_CMD.BUFFER_INFO_DELIVERED_IMAGEHEIGHT);
            ulong pixelFormat = buffer.GetInfo<ulong>(BUFFER_INFO_CMD.BUFFER_INFO_PIXELFORMAT);
            string format = genTL.ImageGetPixelFormat(pixelFormat);
            if (width != (ulong)frameWidth || height != (ulong)frameHeight || format != "Mono8")
            {
                throw new InvalidDataException(
                    $"Received {width} x {height} {format}. Expected {frameWidth} x {frameHeight} Mono8 before crop.");
            }

            if (buffer.GetInfo<bool>(BUFFER_INFO_CMD.BUFFER_INFO_IS_INCOMPLETE))
                throw new InvalidDataException($"{source} delivered an incomplete frame.");

            int pitch = checked(frameWidth + (int)buffer.GetInfo<ulong>(BUFFER_INFO_CMD.BUFFER_INFO_XPADDING));
            int offset = checked((int)buffer.GetInfo<ulong>(BUFFER_INFO_CMD.BUFFER_INFO_IMAGEOFFSET));
            int imageEnd = checked(offset + (frameHeight - 1) * pitch + frameWidth);
            ulong dataSize = buffer.GetInfo<ulong>(BUFFER_INFO_CMD.BUFFER_INFO_DATA_SIZE);
            ulong capacity = buffer.GetInfo<ulong>(BUFFER_INFO_CMD.BUFFER_INFO_SIZE);
            IntPtr address = buffer.GetInfo<IntPtr>(BUFFER_INFO_CMD.BUFFER_INFO_BASE);
            if (address == IntPtr.Zero || (ulong)imageEnd > Math.Min(dataSize, capacity))
                throw new InvalidDataException($"{source} returned an invalid image buffer.");

            var packedPixels = new byte[checked(frameWidth * frameHeight)];
            for (int row = 0; row < frameHeight; row++)
                Marshal.Copy(IntPtr.Add(address, offset + row * pitch), packedPixels, row * frameWidth, frameWidth);

            return packedPixels;
        }

        public void CopyFrame(int frameIndex, int width, int height, byte[] destination)
        {
            byte[] pixels = GetFrame(frameIndex);
            if (width != frameWidth || height != frameHeight)
                throw new ArgumentException("The requested size does not match the Playlink frame.");
            if (destination == null)
                throw new ArgumentNullException(nameof(destination));
            if (destination.Length < pixels.Length)
                throw new ArgumentException("The destination buffer is too small.", nameof(destination));

            System.Buffer.BlockCopy(pixels, 0, destination, 0, pixels.Length);
        }
    }
}
