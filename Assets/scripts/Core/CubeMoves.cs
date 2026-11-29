using System;

namespace ScriptCube.Core
{
    /// <summary>
    /// Builds CubeMoves from cubing concepts (face, depth, width) so that
    /// keyboard input, mouse gestures and the notation parser all share the
    /// one definition of "which layers turn which way".
    ///
    /// The "turns" argument uses standard notation direction: +1 is the plain
    /// move (R), -1 is the prime move (R'), +-2 is a half turn.
    /// </summary>
    public static class CubeMoves
    {
        public static bool SupportsSlices(int size)
        {
            return size >= 3 && size % 2 == 1;
        }

        /// <summary>
        /// A turn of one or more layers counted from a face.
        /// depth is the first layer to turn (1 = the face itself) and width is
        /// how many layers turn together: R = depth 1/width 1, Rw = depth 1/
        /// width 2, 2R = depth 2/width 1, 3Rw = depth 1/width 3.
        /// </summary>
        public static CubeMove Face(CubeFace face, int size, int depth, int width, int turns)
        {
            RequireSize(size);
            RequireTurns(turns);
            if (depth < 1 || width < 1 || depth + width - 1 > size)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(depth), "Layers " + depth + ".." + (depth + width - 1) + " do not exist on a " + size + "x" + size + " cube.");
            }

            bool high = CubeFaces.IsHighSide(face);
            int first = high ? size - depth - width + 1 : depth - 1;
            int last = high ? size - depth : depth + width - 2;
            return new CubeMove(CubeFaces.AxisOf(face), first, last, turns * CubeFaces.TurnSign(face));
        }

        /// <summary>
        /// The middle slice around an axis: M (X), E (Y) or S (Z). Only odd
        /// sizes have one middle layer. All three follow their low-side face
        /// (M like L, E like D, S like F), as in standard notation.
        /// </summary>
        public static CubeMove Slice(CubeAxis axis, int size, int turns)
        {
            RequireSize(size);
            RequireTurns(turns);
            if (!SupportsSlices(size))
            {
                throw new ArgumentException("Middle slices need an odd cube size, got " + size + ".", nameof(size));
            }

            int middle = (size - 1) / 2;
            return new CubeMove(axis, middle, middle, -turns);
        }

        /// <summary>
        /// Whole-cube rotation x, y or z. x follows R, y follows U and z
        /// follows F.
        /// </summary>
        public static CubeMove Rotation(CubeAxis axis, int size, int turns)
        {
            RequireSize(size);
            RequireTurns(turns);
            int sign = axis == CubeAxis.Z ? -1 : 1;
            return new CubeMove(axis, 0, size - 1, turns * sign);
        }

        static void RequireSize(int size)
        {
            if (!CubeLimits.IsValidSize(size))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(size), "Cube size must be " + CubeLimits.MinSize + ".." + CubeLimits.MaxSize + ", got " + size + ".");
            }
        }

        static void RequireTurns(int turns)
        {
            if (turns == 0 || Math.Abs(turns) > 2)
            {
                throw new ArgumentOutOfRangeException(nameof(turns), "Turns must be +-1 or +-2, got " + turns + ".");
            }
        }
    }
}
