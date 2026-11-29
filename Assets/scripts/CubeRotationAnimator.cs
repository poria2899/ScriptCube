using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Visual side of a turn: parents the turning pieces under a temporary pivot
/// at the cube centre, spins it, and hands the pieces back. It knows nothing
/// about coordinates or cubelets; CubeManager decides which pieces turn and
/// fixes up their exact final pose afterwards.
///
/// This is a plain class, not a component. CubeManager runs Animate as a
/// coroutine and calls Abort if that coroutine is ever stopped early, which
/// is what prevents an orphaned pivot from swallowing the cubelets.
/// </summary>
public sealed class CubeRotationAnimator
{
    private readonly Transform root;
    private GameObject pivot;

    public CubeRotationAnimator(Transform rubikRoot)
    {
        root = rubikRoot;
    }

    public bool IsAnimating => pivot != null;

    public IEnumerator Animate(IList<Transform> pieces, Vector3 axis, float degrees, float degreesPerSecond)
    {
        Begin(pieces);

        float remaining = Mathf.Abs(degrees);
        float sign = Mathf.Sign(degrees);

        while (remaining > 0.001f)
        {
            float step = Mathf.Min(degreesPerSecond * Time.deltaTime, remaining);
            pivot.transform.Rotate(axis, step * sign, Space.Self);
            remaining -= step;
            yield return null;
        }

        Release();
    }

    /// <summary>
    /// Gives any pieces still under the pivot back to the root and removes
    /// the pivot, leaving them wherever the animation had got to. Safe to
    /// call at any time, including when nothing is animating.
    /// </summary>
    public void Abort()
    {
        Release();
    }

    void Begin(IList<Transform> pieces)
    {
        // Belt and braces: never stack pivots.
        Release();

        pivot = new GameObject("Pivot");
        // At the cube centre, so the axis passes through the middle for any
        // layer or block of layers, odd or even size.
        pivot.transform.SetParent(root, false);
        pivot.transform.localPosition = Vector3.zero;
        pivot.transform.localRotation = Quaternion.identity;

        for (int i = 0; i < pieces.Count; i++)
        {
            pieces[i].SetParent(pivot.transform, true);
        }
    }

    void Release()
    {
        if (pivot == null) return;

        for (int i = pivot.transform.childCount - 1; i >= 0; i--)
        {
            pivot.transform.GetChild(i).SetParent(root, true);
        }

        // Destroy is deferred to the end of the frame. Detach now so the
        // empty pivot is not seen as a child of the root in the meantime.
        pivot.transform.SetParent(null, false);
        Object.Destroy(pivot);
        pivot = null;
    }

    /// <summary>
    /// Rounds a rotation to the nearest of the 24 axis-aligned orientations.
    /// Cubelets only ever turn in quarter steps, so after a turn they should
    /// sit exactly on one of these; this removes float drift.
    /// </summary>
    public static Quaternion SnapToAxisAligned(Quaternion q)
    {
        Vector3 forward = NearestAxis(q * Vector3.forward);
        Vector3 up = NearestAxis(q * Vector3.up);
        return Quaternion.LookRotation(forward, up);
    }

    static Vector3 NearestAxis(Vector3 v)
    {
        float ax = Mathf.Abs(v.x);
        float ay = Mathf.Abs(v.y);
        float az = Mathf.Abs(v.z);

        if (ax >= ay && ax >= az) return new Vector3(Mathf.Sign(v.x), 0f, 0f);
        if (ay >= az) return new Vector3(0f, Mathf.Sign(v.y), 0f);
        return new Vector3(0f, 0f, Mathf.Sign(v.z));
    }
}
