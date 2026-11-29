namespace ScriptCube.Core
{
    /// <summary>
    /// Supported cube sizes. Kept in one place so the UI, the spawner and the
    /// notation parser can never disagree about what "valid" means.
    /// </summary>
    public static class CubeLimits
    {
        public const int MinSize = 2;
        public const int MaxSize = 9;

        public static bool IsValidSize(int size)
        {
            return size >= MinSize && size <= MaxSize;
        }
    }
}
