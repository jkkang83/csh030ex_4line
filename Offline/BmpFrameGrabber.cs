using System;
using System.IO;
using OpenCvSharp;

namespace S2System.Vision
{
    internal sealed class BmpFrameGrabber : IFrameGrabber
    {
        private readonly byte[] pixels;
        private readonly int frameWidth;
        private readonly int frameHeight;
        private bool hasCapturedFrame;

        internal BmpFrameGrabber(string path, int width, int height)
        {
            using (Mat image = Cv2.ImDecode(File.ReadAllBytes(path), ImreadModes.Unchanged))
            {
                if (image.Empty() || image.Type() != MatType.CV_8UC1 ||
                    image.Width != width || image.Height != height)
                {
                    throw new InvalidDataException(
                        $"Select a raw grayscale Mono8 BMP of size {width} x {height} before ROI crop.");
                }

                if (!image.GetArray(out byte[] framePixels) || framePixels.Length != checked(width * height))
                    throw new InvalidDataException("Could not read the raw BMP pixels.");

                pixels = framePixels;
                frameWidth = width;
                frameHeight = height;
            }
        }

        public void GrabSingleFrame(int frameIndex)
        {
            if (frameIndex != 0)
                throw new ArgumentOutOfRangeException(nameof(frameIndex));

            hasCapturedFrame = true;
        }

        public void CopyFrame(int frameIndex, int width, int height, byte[] destination)
        {
            if (frameIndex != 0)
                throw new ArgumentOutOfRangeException(nameof(frameIndex));
            if (!hasCapturedFrame)
                throw new InvalidOperationException("Replay a frame before reading its pixels.");
            if (width != frameWidth || height != frameHeight)
                throw new ArgumentException("Requested size does not match the raw BMP.");
            if (destination == null)
                throw new ArgumentNullException(nameof(destination));
            if (destination.Length < pixels.Length)
                throw new ArgumentException("The frame buffer is too small.", nameof(destination));

            Buffer.BlockCopy(pixels, 0, destination, 0, pixels.Length);
        }
    }
}
