using ScriptCube.Core;
using UnityEngine;

/// <summary>
/// Keyboard controls. Keys build CubeMoves and queue them on the CubeManager,
/// which runs them in order.
///
///   R L U D F B   turn that face (outer layer)
///   Shift + face  wide turn (outer two layers)
///   CapsLock      prime (counter-clockwise) while held
///   M E S         middle slice (odd cube sizes only)
///   X Y Z         rotate the whole cube
///
/// Layer-by-number keys for large cubes and mouse dragging come next; this
/// keeps the existing scheme working on any cube size.
/// </summary>
public class InputHandler : MonoBehaviour
{
    public CubeManager cubeManager;

    static readonly KeyCode[] FaceKeys =
    {
        KeyCode.R, KeyCode.L, KeyCode.U, KeyCode.D, KeyCode.F, KeyCode.B
    };

    static readonly CubeFace[] Faces =
    {
        CubeFace.R, CubeFace.L, CubeFace.U, CubeFace.D, CubeFace.F, CubeFace.B
    };

    void Update()
    {
        if (!cubeManager) return;
        ReadInput();
    }

    void ReadInput()
    {
        bool wide = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        bool prime = Input.GetKey(KeyCode.CapsLock);
        int turns = prime ? -1 : +1;
        int size = cubeManager.Size;

        // ---------- WHOLE CUBE ----------
        if (Input.GetKeyDown(KeyCode.X)) cubeManager.Enqueue(CubeMoves.Rotation(CubeAxis.X, size, turns));
        if (Input.GetKeyDown(KeyCode.Y)) cubeManager.Enqueue(CubeMoves.Rotation(CubeAxis.Y, size, turns));
        if (Input.GetKeyDown(KeyCode.Z)) cubeManager.Enqueue(CubeMoves.Rotation(CubeAxis.Z, size, turns));

        // ---------- FACES ----------
        for (int i = 0; i < FaceKeys.Length; i++)
        {
            if (!Input.GetKeyDown(FaceKeys[i])) continue;
            cubeManager.Enqueue(CubeMoves.Face(Faces[i], size, 1, wide ? 2 : 1, turns));
        }

        // ---------- MIDDLE SLICES ----------
        if (CubeMoves.SupportsSlices(size))
        {
            if (Input.GetKeyDown(KeyCode.M)) cubeManager.Enqueue(CubeMoves.Slice(CubeAxis.X, size, turns));
            if (Input.GetKeyDown(KeyCode.E)) cubeManager.Enqueue(CubeMoves.Slice(CubeAxis.Y, size, turns));
            if (Input.GetKeyDown(KeyCode.S)) cubeManager.Enqueue(CubeMoves.Slice(CubeAxis.Z, size, turns));
        }
    }
}
