using System;
using System.IO;
using System.Runtime.InteropServices;
using Euresys.EGrabber;

namespace S2System.Vision
{
    internal sealed class MyEuresys : IFrameGrabber
    {
        private readonly int frameWidth;
        private readonly int frameHeight;
        private byte[] pixels;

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

            pixels = null;

            byte[] captured;
            using (var genTL = new EGenTL(CtiPath.Playlink))
            using (var grabber = new EGrabber(genTL, 0, 0))
            {
                string producerPath = grabber.System.GetInfo<string>(TL_INFO_CMD.TL_INFO_PATHNAME);
                if (!string.Equals(Path.GetFileName(producerPath), "playlink.cti", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("The opened GenTL producer is not playlink.cti.");

                grabber.ReallocBuffers(1);
                grabber.Start(1);
                try
                {
                    using (var buffer = new ScopedBuffer(grabber, 2000))
                    {
                        captured = ReadPixels(genTL, buffer);
                    }
                }
                finally
                {
                    grabber.Stop();
                }
            }

            pixels = captured;
        }

        private byte[] ReadPixels(EGenTL genTL, ScopedBuffer buffer)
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
                throw new InvalidDataException("Playlink delivered an incomplete frame.");

            int pitch = checked(frameWidth + (int)buffer.GetInfo<ulong>(BUFFER_INFO_CMD.BUFFER_INFO_XPADDING));
            int offset = checked((int)buffer.GetInfo<ulong>(BUFFER_INFO_CMD.BUFFER_INFO_IMAGEOFFSET));
            int imageEnd = checked(offset + (frameHeight - 1) * pitch + frameWidth);
            ulong dataSize = buffer.GetInfo<ulong>(BUFFER_INFO_CMD.BUFFER_INFO_DATA_SIZE);
            ulong capacity = buffer.GetInfo<ulong>(BUFFER_INFO_CMD.BUFFER_INFO_SIZE);
            IntPtr address = buffer.GetInfo<IntPtr>(BUFFER_INFO_CMD.BUFFER_INFO_BASE);
            if (address == IntPtr.Zero || (ulong)imageEnd > Math.Min(dataSize, capacity))
                throw new InvalidDataException("Playlink returned an invalid image buffer.");

            var packedPixels = new byte[checked(frameWidth * frameHeight)];
            for (int row = 0; row < frameHeight; row++)
                Marshal.Copy(IntPtr.Add(address, offset + row * pitch), packedPixels, row * frameWidth, frameWidth);

            return packedPixels;
        }

        public void CopyFrame(int frameIndex, int width, int height, byte[] destination)
        {
            if (frameIndex != 0)
                throw new ArgumentOutOfRangeException(nameof(frameIndex));
            if (pixels == null)
                throw new InvalidOperationException("Grab a Playlink frame before reading its pixels.");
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
