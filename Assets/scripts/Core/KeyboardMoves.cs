namespace ScriptCube.Core
{
    /// <summary>
    /// Turns held keys into a CubeMove. The same rules as the notation, so
    /// "3 + R" is 3R, "W + R" is Rw and "3 + W + R" is 3Rw:
    ///
    ///   face key          turn that face's outer layer
    ///   Shift             reverse direction (prime)
    ///   number 1..9       with a face: turn only that layer, counted from the face
    ///   W                 wide: two layers, or the held number of layers
    ///
    /// Returns a plain-language reason when a combination cannot be played,
    /// so the UI can tell the player instead of silently doing nothing.
    /// </summary>
    public static class KeyboardMoves
    {
        public static bool TryFace(
            CubeFace face, int size, int digit, bool wide, bool prime,
            out CubeMove move, out string problem)
        {
            move = default(CubeMove);
            problem = null;

            if (!CubeLimits.IsValidSize(size))
            {
                problem = "Unsupported cube size " + size + ".";
                return false;
            }

            int depth = 1;
            int width = 1;
            if (wide)
            {
                width = digit > 0 ? digit : 2;
            }
            else if (digit > 0)
            {
                depth = digit;
            }

            if (depth + width - 1 > size)
            {
                problem = wide
                    ? "Cannot turn " + width + " layers on a " + Describe(size) + " cube."
                    : "A " + Describe(size) + " cube has no layer " + depth + ".";
                return false;
            }

            move = CubeMoves.Face(face, size, depth, width, prime ? -1 : 1);
            return true;
        }

        public static bool TrySlice(
            CubeAxis axis, int size, bool prime,
            out CubeMove move, out string problem)
        {
            move = default(CubeMove);
            problem = null;

            if (!CubeLimits.IsValidSize(size))
            {
                problem = "Unsupported cube size " + size + ".";
                return false;
            }

            if (!CubeMoves.SupportsSlices(size))
            {
                problem = "Middle slices (M, E, S) need an odd cube size. On a "
                    + Describe(size) + " cube hold a number and press a face, such as 2 + R.";
                return false;
            }

            move = CubeMoves.Slice(axis, size, prime ? -1 : 1);
            return true;
        }

        public static CubeMove Rotation(CubeAxis axis, int size, bool prime)
        {
            return CubeMoves.Rotation(axis, size, prime ? -1 : 1);
        }

        static string Describe(int size)
        {
            return size + "x" + size + "x" + size;
        }
    }
}
