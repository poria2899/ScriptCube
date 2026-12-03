using System;
using ScriptCube.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// Keyboard controls (new Input System). Keys build CubeMoves through
/// Core.KeyboardMoves and queue them on the CubeManager.
///
///   R L U D F B        turn that face (outer layer)
///   Shift + key        reverse direction (prime)
///   1..9 + face        turn only that layer, counted from the face
///   W + face           wide turn (two layers); 1..9 + W + face for that many
///   M E S              middle slice (odd cube sizes only)
///   X Y Z              rotate the whole cube
///
/// The rules match the move notation, so 3 + R is 3R and 3 + W + R is 3Rw.
/// Shortcuts are ignored while Ctrl/Alt/Cmd is held, and while a text field
/// has focus (so typing a cube size cannot turn the cube).
/// </summary>
public class InputHandler : MonoBehaviour
{
    public CubeManager cubeManager;

    /// <summary>Raised with a plain-language reason when a key combination cannot be played.</summary>
    public event Action<string> MoveRejected;

    static readonly Key[] FaceKeys = { Key.R, Key.L, Key.U, Key.D, Key.F, Key.B };

    static readonly CubeFace[] Faces =
    {
        CubeFace.R, CubeFace.L, CubeFace.U, CubeFace.D, CubeFace.F, CubeFace.B
    };

    static readonly Key[] DigitKeys =
    {
        Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5,
        Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9
    };

    static readonly Key[] NumpadKeys =
    {
        Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4, Key.Numpad5,
        Key.Numpad6, Key.Numpad7, Key.Numpad8, Key.Numpad9
    };

    void Update()
    {
        if (!cubeManager) return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;
        if (IsTypingInUI()) return;

        // Undo/redo is the only Ctrl/Cmd shortcut; everything else with a
        // modifier held is left alone so it never turns the cube by accident.
        if (HandleUndoRedo(keyboard)) return;
        if (ShortcutModifierHeld(keyboard)) return;

        ReadInput(keyboard);
    }

    /// <summary>
    /// Ctrl/Cmd+Z undoes, Ctrl/Cmd+Shift+Z and Ctrl/Cmd+Y redo. Returns true
    /// when the key press was an undo/redo shortcut, whether or not there was
    /// anything to undo (a refused undo is silent).
    /// </summary>
    bool HandleUndoRedo(Keyboard keyboard)
    {
        bool commandHeld = keyboard[Key.LeftCtrl].isPressed || keyboard[Key.RightCtrl].isPressed
                        || keyboard[Key.LeftMeta].isPressed || keyboard[Key.RightMeta].isPressed;
        bool altHeld = keyboard[Key.LeftAlt].isPressed || keyboard[Key.RightAlt].isPressed;
        if (!commandHeld || altHeld) return false;

        bool shift = keyboard[Key.LeftShift].isPressed || keyboard[Key.RightShift].isPressed;

        if (keyboard[Key.Y].wasPressedThisFrame || (shift && keyboard[Key.Z].wasPressedThisFrame))
        {
            cubeManager.Redo();
            return true;
        }

        if (keyboard[Key.Z].wasPressedThisFrame)
        {
            cubeManager.Undo();
            return true;
        }

        return false;
    }

    void ReadInput(Keyboard keyboard)
    {
        bool prime = keyboard[Key.LeftShift].isPressed || keyboard[Key.RightShift].isPressed;
        bool wide = keyboard[Key.W].isPressed;
        int digit = HeldDigit(keyboard);
        int size = cubeManager.Size;

        // ---------- FACES ----------
        for (int i = 0; i < FaceKeys.Length; i++)
        {
            if (!keyboard[FaceKeys[i]].wasPressedThisFrame) continue;

            CubeMove move;
            string problem;
            if (KeyboardMoves.TryFace(Faces[i], size, digit, wide, prime, out move, out problem))
            {
                cubeManager.Enqueue(move);
            }
            else
            {
                Reject(problem);
            }
        }

        // ---------- WHOLE CUBE ----------
        if (keyboard[Key.X].wasPressedThisFrame) cubeManager.Enqueue(KeyboardMoves.Rotation(CubeAxis.X, size, prime));
        if (keyboard[Key.Y].wasPressedThisFrame) cubeManager.Enqueue(KeyboardMoves.Rotation(CubeAxis.Y, size, prime));
        if (keyboard[Key.Z].wasPressedThisFrame) cubeManager.Enqueue(KeyboardMoves.Rotation(CubeAxis.Z, size, prime));

        // ---------- MIDDLE SLICES ----------
        if (keyboard[Key.M].wasPressedThisFrame) TrySlice(CubeAxis.X, size, prime);
        if (keyboard[Key.E].wasPressedThisFrame) TrySlice(CubeAxis.Y, size, prime);
        if (keyboard[Key.S].wasPressedThisFrame) TrySlice(CubeAxis.Z, size, prime);
    }

    void TrySlice(CubeAxis axis, int size, bool prime)
    {
        CubeMove move;
        string problem;
        if (KeyboardMoves.TrySlice(axis, size, prime, out move, out problem))
        {
            cubeManager.Enqueue(move);
        }
        else
        {
            Reject(problem);
        }
    }

    void Reject(string problem)
    {
        MoveRejected?.Invoke(problem);
    }

    /// <summary>The held layer number 1..9 (top row or numpad), or 0 if none.</summary>
    static int HeldDigit(Keyboard keyboard)
    {
        for (int i = 0; i < DigitKeys.Length; i++)
        {
            if (keyboard[DigitKeys[i]].isPressed || keyboard[NumpadKeys[i]].isPressed) return i + 1;
        }
        return 0;
    }

    static bool ShortcutModifierHeld(Keyboard keyboard)
    {
        return keyboard[Key.LeftCtrl].isPressed || keyboard[Key.RightCtrl].isPressed
            || keyboard[Key.LeftAlt].isPressed || keyboard[Key.RightAlt].isPressed
            || keyboard[Key.LeftMeta].isPressed || keyboard[Key.RightMeta].isPressed;
    }

    /// <summary>True while a text field has focus, so typing is not read as shortcuts.</summary>
    public static bool IsTypingInUI()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null) return false;

        GameObject selected = eventSystem.currentSelectedGameObject;
        return selected != null && selected.GetComponent<TMP_InputField>() != null;
    }
}
