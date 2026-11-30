using System;

namespace ScriptCube.Core
{
    /// <summary>
    /// A 2D direction or offset on the screen (x right, y up, in pixels).
    /// Engine-free so the drag logic can be unit tested without Unity.
    /// </summary>
    public readonly struct ScreenVector
    {
        public float X { get; }
        public float Y { get; }

        public ScreenVector(float x, float y)
        {
            X = x;
            Y = y;
        }

        public float Length
        {
            get { return (float)Math.Sqrt(X * X + Y * Y); }
        }

        public float Dot(ScreenVector other)
        {
            return X * other.X + Y * other.Y;
        }

        public override string ToString()
        {
            return "(" + X + ", " + Y + ")";
        }
    }
}
