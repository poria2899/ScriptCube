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

    private bool isRotating = false;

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

        List<Transform> pieces = CollectLayerPieces(axis, layerCoord);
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

        List<Transform> pieces = new List<Transform>();
        float eps = 0.2f;

        foreach (Transform t in rubikRoot)
        {
            Vector3 lp = t.localPosition;

            if (axis == Vector3.right && (Mathf.Abs(lp.x - outerLayerCoord) < eps || Mathf.Abs(lp.x) < eps))
                pieces.Add(t);
            else if (axis == Vector3.up && (Mathf.Abs(lp.y - outerLayerCoord) < eps || Mathf.Abs(lp.y) < eps))
                pieces.Add(t);
            else if (axis == Vector3.forward && (Mathf.Abs(lp.z - outerLayerCoord) < eps || Mathf.Abs(lp.z) < eps))
                pieces.Add(t);
        }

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

    // ================= WHOLE CUBE (FIXED) =================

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

    List<Transform> CollectLayerPieces(Vector3 axis, int layerCoord)
    {
        List<Transform> list = new List<Transform>();
        float eps = 0.2f;

        foreach (Transform t in rubikRoot)
        {
            Vector3 lp = t.localPosition;
            if (axis == Vector3.right && Mathf.Abs(lp.x - layerCoord) < eps) list.Add(t);
            else if (axis == Vector3.up && Mathf.Abs(lp.y - layerCoord) < eps) list.Add(t);
            else if (axis == Vector3.forward && Mathf.Abs(lp.z - layerCoord) < eps) list.Add(t);
        }
        return list;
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
            if (c) c.SetCoord(new Vector3Int(x, y, z));
        }
    }

    // ================= LOGICAL ROTATION (WHOLE CUBE) =================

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
        }
    }

    // ================= RESET =================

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

            c.SetCoord(new Vector3Int(x, y, z));
        }
    }

}
