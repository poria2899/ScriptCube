using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Owns the logical layout of the cube: which Cubelet currently sits at which
/// coordinate. This is intentionally a plain C# class (not a MonoBehaviour) so
/// it has no dependency on the Transform hierarchy, coroutines, or scene
/// lifecycle — it can be constructed, populated, and queried in a unit test
/// with zero Play Mode involvement.
///
/// This class is the single source of truth for "who is where." Animation
/// code (CubeManager) should ask this class for state instead of re-deriving
/// it by walking Transforms and calling GetComponent every move.
/// </summary>
public class CubeStateModel
{
    private readonly Dictionary<Vector3Int, Cubelet> coordToCubelet = new Dictionary<Vector3Int, Cubelet>();
    private readonly Dictionary<Cubelet, Vector3Int> cubeletToCoord = new Dictionary<Cubelet, Vector3Int>();

    /// <summary>
    /// Registers a cubelet at its current Cubelet.coord. Call this once per
    /// cubelet after spawning/initialization. If the cubelet was already
    /// registered, its entry is simply moved to the new coordinate.
    /// </summary>
    public void Register(Cubelet cubelet)
    {
        if (cubelet == null) return;

        // If this cubelet is already tracked, remove its old coordinate entry
        // first so we never leave a stale coord -> cubelet mapping behind.
        if (cubeletToCoord.TryGetValue(cubelet, out Vector3Int existingCoord))
        {
            coordToCubelet.Remove(existingCoord);
        }

        coordToCubelet[cubelet.coord] = cubelet;
        cubeletToCoord[cubelet] = cubelet.coord;
    }

    /// <summary>
    /// Updates the tracked coordinate for a cubelet that has already moved
    /// (its Cubelet.coord should be set by the caller before or after this
    /// call — this method keeps the model's lookup tables consistent with it).
    /// </summary>
    public void UpdateCoord(Cubelet cubelet, Vector3Int newCoord)
    {
        if (cubelet == null) return;

        if (cubeletToCoord.TryGetValue(cubelet, out Vector3Int oldCoord))
        {
            coordToCubelet.Remove(oldCoord);
        }

        coordToCubelet[newCoord] = cubelet;
        cubeletToCoord[cubelet] = newCoord;
    }

    /// <summary>
    /// Returns the cubelet currently at the given coordinate, or null if
    /// nothing is registered there.
    /// </summary>
    public Cubelet GetCubeletAt(Vector3Int coord)
    {
        return coordToCubelet.TryGetValue(coord, out Cubelet cubelet) ? cubelet : null;
    }

    /// <summary>
    /// Returns the last-known coordinate for a cubelet, or null if it isn't
    /// registered.
    /// </summary>
    public Vector3Int? GetCoordOf(Cubelet cubelet)
    {
        if (cubelet != null && cubeletToCoord.TryGetValue(cubelet, out Vector3Int coord))
        {
            return coord;
        }
        return null;
    }

    /// <summary>
    /// All currently registered cubelets. Order is not guaranteed.
    /// </summary>
    public IEnumerable<Cubelet> GetAllCubelets()
    {
        return cubeletToCoord.Keys;
    }

    public int Count => cubeletToCoord.Count;

    /// <summary>
    /// Removes all tracked entries. Not used by normal gameplay yet — kept
    /// available for tests and for future features (e.g. respawning at a
    /// different cube size) that need to start from a clean model.
    /// </summary>
    public void Clear()
    {
        coordToCubelet.Clear();
        cubeletToCoord.Clear();
    }
}