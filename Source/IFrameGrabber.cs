namespace S2System.Vision
{
    internal interface IFrameGrabber
    {
        // Acquires one frame into the specified slot and waits until it can be read.
        void GrabSingleFrame(int frameIndex);

        // Copies a captured Mono8 frame by index into the caller's buffer.
        // Rows are packed consecutively. The buffer holds at least width * height bytes.
        void CopyFrame(int frameIndex, int width, int height, byte[] destination);
    }
}
