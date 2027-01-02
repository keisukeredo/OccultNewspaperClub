using OccultNews.Application;

namespace OccultNews.Adapters
{
    /// <summary>Maps drag and swipe distances to the same thresholds the notebook already uses.</summary>
    public sealed class PointerLookInput : ILookInput
    {
        public float LookX { get; private set; }
        public float LookY { get; private set; }

        public void Reset(float lookX, float lookY)
        {
            LookX = lookX;
            LookY = lookY;
        }

        public void Drag(float deltaX, float deltaY)
        {
            LookX = Clamp(LookX - deltaX / 220f, -1f, 1f);
            LookY = Clamp(LookY + deltaY / 240f, 0f, 1f);
        }

        public bool SwipedDown(float deltaX, float deltaY) =>
            deltaY < -110f && Abs(deltaY) > Abs(deltaX);

        public bool SwipedPage(float deltaX, float deltaY, out int direction)
        {
            direction = 0;
            if (Abs(deltaX) < 56f || Abs(deltaX) < Abs(deltaY)) return false;
            direction = deltaX > 0 ? -1 : 1;
            return true;
        }

        static float Abs(float v) => v < 0 ? -v : v;

        static float Clamp(float v, float min, float max) => v < min ? min : v > max ? max : v;
    }
}
