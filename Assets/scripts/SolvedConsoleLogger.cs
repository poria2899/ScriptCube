#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;

/// <summary>
/// Developer aid: prints "Cube solved" to the Console whenever the cube goes
/// from unsolved to solved. It installs itself when the scene loads, so no
/// scene object is needed, and it is compiled out of release builds.
/// </summary>
public static class SolvedConsoleLogger
{
    static CubeManager watched;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        // Unsubscribe first so a repeated install (scene reload, or Enter
        // Play Mode without a domain reload) never logs twice.
        if (watched != null) watched.Solved -= OnSolved;

        watched = Object.FindFirstObjectByType<CubeManager>();
        if (watched != null) watched.Solved += OnSolved;
    }

    static void OnSolved()
    {
        Debug.Log("Cube solved");
    }
}
#endif
