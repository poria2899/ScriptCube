namespace ScriptCube.Core
{
    /// <summary>
    /// Exact integer math for where a cubelet ends up after a turn. The
    /// visual rotation is only an animation; this is the source of truth, so
    /// nothing ever has to be inferred from float positions.
    /// </summary>
    public static class CubeRotation
    {
        /// <summary>
        /// Rotates a coordinate by <paramref name="quarters"/> quarter turns
        /// about the given axis (positive = Unity's positive rotation about
        /// +axis, the same sign as CubeMove.Quarters).
        ///
        /// Works in "doubled centred" coordinates (2*i - (size-1)) so that
        /// even sizes, which have no centre layer, stay on integers.
        /// </summary>
        public static CubeCoord Rotate(CubeCoord coord, CubeAxis axis, int quarters, int size)
        {
            int x = 2 * coord.X - (size - 1);
            int y = 2 * coord.Y - (size - 1);
            int z = 2 * coord.Z - (size - 1);

            RotateVector(ref x, ref y, ref z, axis, quarters);

            return new CubeCoord(
                (x + size - 1) / 2,
                (y + size - 1) / 2,
                (z + size - 1) / 2);
        }

        /// <summary>
        /// Rotates an integer vector about the origin by quarter turns, with
        /// the same sign convention as CubeMove.Quarters. Shared so that a
        /// cubelet position and a sticker's outward normal are turned by the
        /// exact same code and can never disagree.
        /// </summary>
        public static void RotateVector(ref int x, ref int y, ref int z, CubeAxis axis, int quarters)
        {
            int turns = ((quarters % 4) + 4) % 4;
            for (int i = 0; i < turns; i++)
            {
                int nx, ny, nz;
                switch (axis)
                {
                    case CubeAxis.X:
                        nx = x; ny = -z; nz = y;
                        break;
                    case CubeAxis.Y:
                        nx = z; ny = y; nz = -x;
                        break;
                    default:
                        nx = -y; ny = x; nz = z;
                        break;
                }
                x = nx; y = ny; z = nz;
            }
        }

        public static CubeCoord Apply(CubeMove move, CubeCoord coord, int size)
        {
            return move.Contains(coord.Get(move.Axis))
                ? Rotate(coord, move.Axis, move.Quarters, size)
                : coord;
        }
    }
}
