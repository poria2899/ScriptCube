using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CubeManager : MonoBehaviour
{
    [Header("Rubik Root (Parent of All Cubelets)")]
    public Transform rubikRoot;

    [Header("Rotation Settings")]
    public float rotationSpeed = 180f;

    [Header("State")]
    [Tooltip("Source of the CubeStateModel. CubeManager reads its StateModel once at Start.")]
    public CubeSpawner cubeSpawner;

    private CubeStateModel stateModel;
    private bool isRotating = false;

    void Start()
    {
        if (cubeSpawner != null)
        {
            stateModel = cubeSpawner.StateModel;
        }

        if (stateModel == null)
        {
            Debug.LogWarning("CubeManager: no CubeStateModel available (cubeSpawner not assigned?). " +
                              "Layer selection and coordinate bookkeeping will fall back to Transform-only tracking.");
        }
    }

    // ================= PUBLIC API =================

    public void RotateFace(Vector3 axis, int layerCoord, int direction, Action onComplete)
    {
        if (isRotating) return;
        StartCoroutine(RotateFaceCoroutine(axis, layerCoord, direction, onComplete));
    }

    public void RotateDoubleLayer(Vector3 axis, int outerLayerCoord, int direction, Action onComplete)
    {
        if (isRotating) return;
        StartCoroutine(RotateDoubleLayerCoroutine(axis, outerLayerCoord, direction, onComplete));
    }

    public void RotateWholeCube(Vector3 axis, int direction, Action onComplete)
    {
        if (isRotating) return;
        StartCoroutine(RotateWholeCubeCoroutine(axis, direction, onComplete));
    }

    // ================= SINGLE LAYER =================

    IEnumerator RotateFaceCoroutine(Vector3 axis, int layerCoord, int direction, Action onComplete)
    {
        isRotating = true;

        List<Transform> pieces = CollectLayerPieces(axis, layerCoord, includeCenter: false);
        if (pieces.Count == 0)
        {
            isRotating = false;
            onComplete?.Invoke();
            yield break;
        }

        GameObject pivot = CreatePivotFor(pieces);
        yield return RotatePivot(pivot, axis, direction);

        UnparentToRootAndDestroy(pivot);
        SnapPositionsAndUpdateCoords();

        isRotating = false;
        onComplete?.Invoke();
    }

    // ================= DOUBLE LAYER =================

    IEnumerator RotateDoubleLayerCoroutine(Vector3 axis, int outerLayerCoord, int direction, Action onComplete)
    {
        isRotating = true;

        // Wide moves affect the outer layer AND the center layer (coord 0
        // along the rotation axis).
        List<Transform> pieces = CollectLayerPieces(axis, outerLayerCoord, includeCenter: true);

        if (pieces.Count == 0)
        {
            isRotating = false;
            onComplete?.Invoke();
            yield break;
        }

        GameObject pivot = CreatePivotFor(pieces);
        yield return RotatePivot(pivot, axis, direction);

        UnparentToRootAndDestroy(pivot);
        SnapPositionsAndUpdateCoords();

        isRotating = false;
        onComplete?.Invoke();
    }

    // ================= WHOLE CUBE =================

    IEnumerator RotateWholeCubeCoroutine(Vector3 axis, int direction, Action onComplete)
    {
        isRotating = true;

        GameObject pivot = new GameObject("WholeCubePivot");
        pivot.transform.SetParent(rubikRoot, false);
        pivot.transform.localPosition = Vector3.zero;

        List<Transform> all = new List<Transform>();
        foreach (Transform t in rubikRoot) all.Add(t);
        foreach (Transform t in all) t.SetParent(pivot.transform, true);

        yield return RotatePivot(pivot, axis, direction);

        foreach (Transform t in all) t.SetParent(rubikRoot, true);
        Destroy(pivot);

        // 🔥 CRITICAL FIX — DO NOT SNAP WORLD POSITIONS
        UpdateCoordsAfterWholeRotation(axis, direction);

        isRotating = false;
        onComplete?.Invoke();
    }

    // ================= HELPERS =================

    IEnumerator RotatePivot(GameObject pivot, Vector3 axis, int direction)
    {
        float target = 90f * direction;
        float rotated = 0f;

        while (Mathf.Abs(rotated) < Mathf.Abs(target) - 0.01f)
        {
            float step = rotationSpeed * Time.deltaTime * Mathf.Sign(target);
            if (Mathf.Abs(rotated + step) > Mathf.Abs(target))
                step = target - rotated;

            pivot.transform.Rotate(axis, step, Space.Self);
            rotated += step;
            yield return null;
        }
    }

    /// <summary>
    /// Selects the transforms belonging to a layer along <paramref name="axis"/>.
    /// Uses exact integer coordinates from CubeStateModel when available (no
    /// epsilon, no float drift risk). Falls back to the old float-position
    /// epsilon scan only if no CubeStateModel was wired up, so the app still
    /// functions (with the original fragility) rather than silently rotating
    /// nothing.
    /// </summary>
    /// <param name="includeCenter">
    /// True for wide/double-layer moves, which also carry the center slice
    /// (coord 0 along the axis) along with the outer layer.
    /// </param>
    List<Transform> CollectLayerPieces(Vector3 axis, int layerCoord, bool includeCenter)
    {
        List<Transform> list = new List<Transform>();

        if (stateModel != null)
        {
            foreach (Cubelet c in stateModel.GetAllCubelets())
            {
                Vector3Int? coordNullable = stateModel.GetCoordOf(c);
                if (!coordNullable.HasValue) continue;

                Vector3Int coord = coordNullable.Value;
                int axisValue = AxisComponent(coord, axis);

                bool matches = axisValue == layerCoord || (includeCenter && axisValue == 0);
                if (matches) list.Add(c.transform);
            }
            return list;
        }

        // ----- Fallback: legacy float-position epsilon scan -----
        float eps = 0.2f;
        foreach (Transform t in rubikRoot)
        {
            Vector3 lp = t.localPosition;
            float axisPos = AxisComponent(lp, axis);

            bool matches = Mathf.Abs(axisPos - layerCoord) < eps
                           || (includeCenter && Mathf.Abs(axisPos) < eps);

            if (matches) list.Add(t);
        }
        return list;
    }

    static int AxisComponent(Vector3Int coord, Vector3 axis)
    {
        if (axis == Vector3.right) return coord.x;
        if (axis == Vector3.up) return coord.y;
        if (axis == Vector3.forward) return coord.z;
        return 0;
    }

    static float AxisComponent(Vector3 position, Vector3 axis)
    {
        if (axis == Vector3.right) return position.x;
        if (axis == Vector3.up) return position.y;
        if (axis == Vector3.forward) return position.z;
        return 0f;
    }

    GameObject CreatePivotFor(List<Transform> pieces)
    {
        GameObject pivot = new GameObject("Pivot");
        pivot.transform.SetParent(rubikRoot, false);

        Vector3 avg = Vector3.zero;
        foreach (var t in pieces) avg += t.localPosition;
        pivot.transform.localPosition = avg / pieces.Count;

        foreach (var t in pieces) t.SetParent(pivot.transform, true);
        return pivot;
    }

    void UnparentToRootAndDestroy(GameObject pivot)
    {
        List<Transform> children = new List<Transform>();
        foreach (Transform c in pivot.transform) children.Add(c);
        foreach (Transform c in children) c.SetParent(rubikRoot, true);
        Destroy(pivot);
    }

    // ================= SNAP (ONLY FOR LAYERS) =================
    // Pushes the new coord into CubeStateModel, if available.

    void SnapPositionsAndUpdateCoords()
    {
        float spacing = 1.02f;

        foreach (Transform t in rubikRoot)
        {
            Vector3 lp = t.localPosition;
            int x = Mathf.RoundToInt(lp.x / spacing);
            int y = Mathf.RoundToInt(lp.y / spacing);
            int z = Mathf.RoundToInt(lp.z / spacing);

            t.localPosition = new Vector3(x * spacing, y * spacing, z * spacing);

            Vector3 e = t.localEulerAngles;
            e.x = Mathf.Round(e.x / 90f) * 90f;
            e.y = Mathf.Round(e.y / 90f) * 90f;
            e.z = Mathf.Round(e.z / 90f) * 90f;
            t.localEulerAngles = e;

            Cubelet c = t.GetComponent<Cubelet>();
            if (c)
            {
                Vector3Int newCoord = new Vector3Int(x, y, z);
                c.SetCoord(newCoord);
                stateModel?.UpdateCoord(c, newCoord);
            }
        }
    }

    // ================= LOGICAL ROTATION (WHOLE CUBE) =================
    // Pushes the new coord into CubeStateModel, if available.

    void UpdateCoordsAfterWholeRotation(Vector3 axis, int dir)
    {
        foreach (Transform t in rubikRoot)
        {
            Cubelet c = t.GetComponent<Cubelet>();
            if (!c) continue;

            Vector3Int v = c.coord;
            Vector3Int n = v;

            if (axis == Vector3.right)
                n = dir > 0 ? new Vector3Int(v.x, -v.z, v.y)
                            : new Vector3Int(v.x, v.z, -v.y);

            else if (axis == Vector3.up)
                n = dir > 0 ? new Vector3Int(v.z, v.y, -v.x)
                            : new Vector3Int(-v.z, v.y, v.x);

            else if (axis == Vector3.forward)
                n = dir > 0 ? new Vector3Int(-v.y, v.x, v.z)
                            : new Vector3Int(v.y, -v.x, v.z);

            c.SetCoord(n);
            stateModel?.UpdateCoord(c, n);
        }
    }

    // ================= RESET =================
    // Pushes the restored coord into CubeStateModel, if available.

    public void ResetCube()
    {
        StopAllCoroutines();
        isRotating = false;

        foreach (Transform t in rubikRoot)
        {
            Cubelet c = t.GetComponent<Cubelet>();
            if (!c) continue;

            c.ResetToInitial();

            // restore logical coord from position
            Vector3 lp = t.localPosition;
            float spacing = 1.02f;

            int x = Mathf.RoundToInt(lp.x / spacing);
            int y = Mathf.RoundToInt(lp.y / spacing);
            int z = Mathf.RoundToInt(lp.z / spacing);

            Vector3Int coord = new Vector3Int(x, y, z);
            c.SetCoord(coord);
            stateModel?.UpdateCoord(c, coord);
        }
    }

}
