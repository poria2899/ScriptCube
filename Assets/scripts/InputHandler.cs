using System.Collections.Generic;
using UnityEngine;

public class InputHandler : MonoBehaviour
{
    public CubeManager cubeManager;

    struct Move
    {
        public System.Action action;
        public Move(System.Action a) { action = a; }
    }

    Queue<Move> queue = new Queue<Move>();
    bool executing = false;

    void Update()
    {
        if (!cubeManager) return;

        ReadInput();
        TryExecuteNext();
    }

    void ReadInput()
    {
        bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        bool caps = Input.GetKey(KeyCode.CapsLock);

        int dir = caps ? -1 : +1;

        // ---------- WHOLE CUBE (ELSE IF) ----------
        if (Input.GetKeyDown(KeyCode.X))
            Enqueue(() => cubeManager.RotateWholeCube(Vector3.right, dir, OnMoveDone));
        else if (Input.GetKeyDown(KeyCode.Y))
            Enqueue(() => cubeManager.RotateWholeCube(Vector3.up, dir, OnMoveDone));
        else if (Input.GetKeyDown(KeyCode.Z))
            Enqueue(() => cubeManager.RotateWholeCube(Vector3.forward, dir, OnMoveDone));

        // ---------- FACES ----------
        else if (Input.GetKeyDown(KeyCode.R))
            Face(Vector3.right, +1, dir, shift);
        else if (Input.GetKeyDown(KeyCode.L))
            Face(Vector3.right, -1, -dir, shift);
        else if (Input.GetKeyDown(KeyCode.U))
            Face(Vector3.up, +1, dir, shift);
        else if (Input.GetKeyDown(KeyCode.D))
            Face(Vector3.up, -1, -dir, shift);
        else if (Input.GetKeyDown(KeyCode.F))
            Face(Vector3.forward, -1, -dir, shift);
        else if (Input.GetKeyDown(KeyCode.B))
            Face(Vector3.forward, +1, dir, shift);

        // ---------- MIDDLE ----------
        else if (Input.GetKeyDown(KeyCode.M))
            Enqueue(() => cubeManager.RotateFace(Vector3.right, 0, -dir, OnMoveDone));
        else if (Input.GetKeyDown(KeyCode.E))
            Enqueue(() => cubeManager.RotateFace(Vector3.up, 0, -dir, OnMoveDone));
        else if (Input.GetKeyDown(KeyCode.S))
            Enqueue(() => cubeManager.RotateFace(Vector3.forward, 0, dir, OnMoveDone));
    }

    void Face(Vector3 axis, int layer, int dir, bool wide)
    {
        if (wide)
            Enqueue(() => cubeManager.RotateDoubleLayer(axis, layer, dir, OnMoveDone));
        else
            Enqueue(() => cubeManager.RotateFace(axis, layer, dir, OnMoveDone));
    }

    void Enqueue(System.Action a)
    {
        queue.Enqueue(new Move(a));
    }

    void TryExecuteNext()
    {
        if (executing || queue.Count == 0) return;
        executing = true;
        queue.Dequeue().action.Invoke();
    }

    void OnMoveDone()
    {
        executing = false;
    }
}
