using System;

namespace ScriptCube.Core
{
    /// <summary>
    /// Maps layer indices (0..size-1) to local-space offsets and back.
    /// The cube is centred on its root, so odd sizes have a layer at offset 0
    /// and even sizes do not - that is why indices, not -1/0/+1, are the
    /// logical coordinates.
    /// </summary>
    public static class CubeLayout
    {
        public static float Offset(int index, int size, float spacing)
        {
            return (index - (size - 1) * 0.5f) * spacing;
        }

        /// <summary>
        /// Rounds a local offset to the nearest layer index. The result is not
        /// clamped; callers that can receive garbage should validate it.
        /// </summary>
        public static int IndexFromOffset(float offset, int size, float spacing)
        {
            double index = offset / spacing + (size - 1) * 0.5;
            return (int)Math.Round(index);
        }
    }
}
