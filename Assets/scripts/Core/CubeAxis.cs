namespace ScriptCube.Core
{
    /// <summary>
    /// The three axes of the cube, in Unity's left-handed coordinate system.
    /// X points right (R side), Y points up (U side), Z points away from the
    /// default viewer (B side; the F face sits at the low end of Z).
    /// </summary>
    public enum CubeAxis
    {
        X = 0,
        Y = 1,
        Z = 2
    }
}
