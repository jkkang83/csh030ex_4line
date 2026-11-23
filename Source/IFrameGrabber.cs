namespace S2System.Vision
{
    internal interface IFrameGrabber
    {
        // Copies a captured Mono8 frame by index into the caller's buffer.
        // Rows are packed consecutively. The buffer holds at least width * height bytes.
        void CopyFrame(int frameIndex, int width, int height, byte[] destination);
    }
}
