using System;
using Matrox.MatroxImagingLibrary;

namespace S2System.Vision
{
    internal sealed class MatroxFrameGrabber : IFrameGrabber
    {
        private readonly Func<MIL_ID> getDigitizer;
        private readonly MIL_ID[] frameBuffers;

        internal MatroxFrameGrabber(Func<MIL_ID> getDigitizer, MIL_ID[] frameBuffers)
        {
            this.getDigitizer = getDigitizer;
            this.frameBuffers = frameBuffers;
        }

        public void GrabSingleFrame(int frameIndex)
        {
            // Changing the camera data format can replace the digitizer.
            MIL_ID digitizer = getDigitizer();
            MIL.MdigGrab(digitizer, frameBuffers[frameIndex]);
            MIL.MdigGrabWait(digitizer, MIL.M_GRAB_FRAME_END);
        }

        public void CopyFrame(int frameIndex, int width, int height, byte[] destination)
        {
            MIL.MbufGet2d(frameBuffers[frameIndex], 0, 0, width, height, destination);
        }
    }
}
