using System;
using ScriptCube.Core;
using UnityEngine;

/// <summary>
/// Builds the cube: size x size x size cubelets centred on the Rubik root.
/// The size can be changed at runtime with Rebuild.
/// </summary>
public class CubeSpawner : MonoBehaviour
{
    public GameObject cubeletPrefab; // assign Prefabs/Cubelet.prefab
    public Transform rubikParent; // create an empty GameObject named "Rubik" and link it
    public float spacing = 1.02f; // small gap to avoid z-fighting

    [Tooltip("Cube size, 2..9. Used for the first build; call Rebuild to change it at runtime.")]
    [SerializeField, Range(CubeLimits.MinSize, CubeLimits.MaxSize)]
    int size = 3;

    // Owns the logical "who is where" state for the spawned cube. The same
    // instance lives for the whole session (it is cleared on Rebuild), so
    // other components can cache it.
    public CubeStateModel StateModel { get; } = new CubeStateModel();

    public int Size => size;

    /// <summary>Raised after the cube has been (re)built, with the new size.</summary>
    public event Action<int> CubeBuilt;

    void Start()
    {
        if (cubeletPrefab == null)
        {
            Debug.LogError("CubeSpawner: cubeletPrefab not assigned.");
            return;
        }

        if (rubikParent == null)
        {
            GameObject rp = new GameObject("Rubik");
            rubikParent = rp.transform;
        }

        size = Mathf.Clamp(size, CubeLimits.MinSize, CubeLimits.MaxSize);
        Build();
    }

    /// <summary>
    /// Replaces the current cube with a new one. Call CubeManager.Rebuild
    /// instead when a turn may be in progress, so it can be cancelled safely.
    /// </summary>
    public bool Rebuild(int newSize)
    {
        if (!CubeLimits.IsValidSize(newSize))
        {
            Debug.LogWarning("CubeSpawner: size must be " + CubeLimits.MinSize + ".." + CubeLimits.MaxSize + ", got " + newSize + ".");
            return false;
        }

        if (cubeletPrefab == null || rubikParent == null)
        {
            Debug.LogError("CubeSpawner: cannot rebuild before the prefab and parent are set up.");
            return false;
        }

        size = newSize;
        Build();
        return true;
    }

    void Build()
    {
        Clear();

        for (int x = 0; x < size; x++)
        {
            for (int y = 0; y < size; y++)
            {
                for (int z = 0; z < size; z++)
                {
                    Vector3 pos = new Vector3(
                        CubeLayout.Offset(x, size, spacing),
                        CubeLayout.Offset(y, size, spacing),
                        CubeLayout.Offset(z, size, spacing));

                    GameObject go = Instantiate(cubeletPrefab, rubikParent);
                    go.transform.localPosition = pos;
                    go.transform.localRotation = Quaternion.identity;
                    go.name = $"Cubelet_{x}_{y}_{z}";

                    Cubelet cubelet = go.GetComponent<Cubelet>();
                    if (cubelet != null)
                    {
                        cubelet.Init(new Vector3Int(x, y, z), size);
                        StateModel.Register(cubelet);
                    }
                }
            }
        }

        CubeBuilt?.Invoke(size);
    }

    void Clear()
    {
        StateModel.Clear();

        // Destroy is deferred to the end of the frame, so detach first or the
        // old cubelets would still be children while the new ones spawn.
        for (int i = rubikParent.childCount - 1; i >= 0; i--)
        {
            Transform child = rubikParent.GetChild(i);
            child.SetParent(null);
            Destroy(child.gameObject);
        }
    }
}
