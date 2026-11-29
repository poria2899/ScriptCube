using System.Collections.Generic;
using ScriptCube.Core;
using UnityEngine;

/// <summary>
/// Plays cubing notation on the cube. Moves go straight into the
/// CubeManager's queue, which runs them in order; the player never has to
/// wait for a move to finish, so a rejected or cancelled move cannot hang it.
/// </summary>
public class AlgorithmPlayer : MonoBehaviour
{
    public CubeManager cubeManager;

    readonly List<CubeMove> cachedMoves = new List<CubeMove>();
    int currentIndex = 0;

    /// <summary>Why the last algorithm was rejected, or null if it parsed.</summary>
    public string LastError { get; private set; }

    public bool IsPlaying => cubeManager != null && cubeManager.IsBusy;

    // =========================
    // LOAD + PLAY ALL
    // =========================
    public void Play(string algorithm)
    {
        if (string.IsNullOrWhiteSpace(algorithm)) return;

        Stop();
        if (!Load(algorithm)) return;

        // The step cursor (PlayNext) is left at the start, as before.
        foreach (CubeMove move in cachedMoves)
        {
            cubeManager.Enqueue(move);
        }
    }

    // =========================
    // PLAY NEXT (STEP MODE)
    // =========================
    public void PlayNext()
    {
        if (cubeManager == null || cubeManager.IsBusy) return;
        if (currentIndex >= cachedMoves.Count) return;

        cubeManager.Enqueue(cachedMoves[currentIndex]);
        currentIndex++;
    }

    // =========================
    // STOP
    // =========================
    /// <summary>
    /// Drops moves that have not started. The turn in progress finishes so
    /// the cube is never left half-turned.
    /// </summary>
    public void Stop()
    {
        if (cubeManager != null) cubeManager.ClearPending();
    }

    // =========================
    // PARSING
    // =========================
    bool Load(string algorithm)
    {
        cachedMoves.Clear();
        currentIndex = 0;
        LastError = null;

        if (cubeManager == null)
        {
            LastError = "AlgorithmPlayer: cubeManager is not assigned.";
            Debug.LogError(LastError);
            return false;
        }

        List<CubeMove> parsed;
        string error;
        if (!MoveNotation.TryParse(algorithm, cubeManager.Size, out parsed, out error))
        {
            LastError = error;
            Debug.LogWarning("AlgorithmPlayer: could not read \"" + algorithm + "\": " + error);
            return false;
        }

        cachedMoves.AddRange(parsed);
        return true;
    }
}
