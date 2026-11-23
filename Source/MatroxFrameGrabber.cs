using Matrox.MatroxImagingLibrary;

namespace S2System.Vision
{
    internal sealed class MatroxFrameGrabber : IFrameGrabber
    {
        private readonly MIL_ID[] frameBuffers;

        internal MatroxFrameGrabber(MIL_ID[] frameBuffers)
        {
            this.frameBuffers = frameBuffers;
        }

        public void CopyFrame(int frameIndex, int width, int height, byte[] destination)
        {
            MIL.MbufGet2d(frameBuffers[frameIndex], 0, 0, width, height, destination);
        }
    }
}
