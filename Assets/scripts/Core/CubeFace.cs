namespace ScriptCube.Core
{
    /// <summary>
    /// The six faces. In the scene the viewer starts in front of F, looking
    /// toward +Z, with U up and R to the right.
    /// </summary>
    public enum CubeFace
    {
        R,
        L,
        U,
        D,
        F,
        B
    }

    public static class CubeFaces
    {
        public static CubeAxis AxisOf(CubeFace face)
        {
            switch (face)
            {
                case CubeFace.R:
                case CubeFace.L:
                    return CubeAxis.X;
                case CubeFace.U:
                case CubeFace.D:
                    return CubeAxis.Y;
                default:
                    return CubeAxis.Z;
            }
        }

        /// <summary>True for R, U and B: the faces at the high end of their axis.</summary>
        public static bool IsHighSide(CubeFace face)
        {
            return face == CubeFace.R || face == CubeFace.U || face == CubeFace.B;
        }

        /// <summary>
        /// A clockwise turn as seen when looking at the face is a positive
        /// rotation about +axis for R/U/B and a negative one for L/D/F.
        /// </summary>
        public static int TurnSign(CubeFace face)
        {
            return IsHighSide(face) ? 1 : -1;
        }
    }
}
