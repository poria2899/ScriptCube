using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Owns the logical layout of the cube: which Cubelet currently sits at which
/// coordinate (layer indices 0..size-1 on each axis). This is intentionally a
/// plain C# class (not a MonoBehaviour) so it has no dependency on the
/// Transform hierarchy, coroutines, or scene lifecycle.
///
/// This class is the single source of truth for "who is where." Animation
/// code (CubeManager) asks this class for state instead of re-deriving it by
/// walking Transforms and calling GetComponent every move.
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
        UpdateCoord(cubelet, cubelet.coord);
    }

    /// <summary>
    /// Moves a cubelet's entry to a new coordinate, keeping both lookup
    /// tables consistent.
    ///
    /// A layer turn updates several cubelets one after another, so the slot
    /// this cubelet is leaving may already belong to a neighbour that moved
    /// in first. We only clear the old slot if it still points at THIS
    /// cubelet; otherwise we would erase the neighbour's fresh entry.
    /// </summary>
    public void UpdateCoord(Cubelet cubelet, Vector3Int newCoord)
    {
        if (cubelet == null) return;

        if (cubeletToCoord.TryGetValue(cubelet, out Vector3Int oldCoord)
            && coordToCubelet.TryGetValue(oldCoord, out Cubelet occupant)
            && occupant == cubelet)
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
    /// All currently registered cubelets. Order is not guaranteed. Do not
    /// call UpdateCoord while enumerating this; copy to a list first.
    /// </summary>
    public IEnumerable<Cubelet> GetAllCubelets()
    {
        return cubeletToCoord.Keys;
    }

    public int Count => cubeletToCoord.Count;

    /// <summary>
    /// Removes all tracked entries. Used when the cube is rebuilt at a
    /// different size.
    /// </summary>
    public void Clear()
    {
        coordToCubelet.Clear();
        cubeletToCoord.Clear();
    }
}
