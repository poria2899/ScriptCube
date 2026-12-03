using System;
using System.Collections.Generic;

namespace ScriptCube.Core
{
    /// <summary>
    /// Engine-free undo/redo stacks. Recording a new move clears redo, as in
    /// any editor; the oldest entry is dropped once capacity is reached so a
    /// very long session cannot grow without bound.
    /// </summary>
    public sealed class MoveHistory
    {
        readonly List<CubeMove> undo = new List<CubeMove>();
        readonly List<CubeMove> redo = new List<CubeMove>();
        readonly int capacity;

        public MoveHistory(int capacity = 5000)
        {
            if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
            this.capacity = capacity;
        }

        public int UndoCount => undo.Count;
        public int RedoCount => redo.Count;
        public bool CanUndo => undo.Count > 0;
        public bool CanRedo => redo.Count > 0;

        public void Record(CubeMove move)
        {
            redo.Clear();
            undo.Add(move);
            if (undo.Count > capacity) undo.RemoveAt(0);
        }

        /// <summary>Gives the move that reverses the latest one; that entry becomes redoable.</summary>
        public bool TryUndo(out CubeMove inverse)
        {
            if (undo.Count == 0)
            {
                inverse = default(CubeMove);
                return false;
            }

            CubeMove last = undo[undo.Count - 1];
            undo.RemoveAt(undo.Count - 1);
            redo.Add(last);
            inverse = last.Inverse();
            return true;
        }

        /// <summary>Gives the move that was undone; the entry goes back onto the undo stack.</summary>
        public bool TryRedo(out CubeMove move)
        {
            if (redo.Count == 0)
            {
                move = default(CubeMove);
                return false;
            }

            move = redo[redo.Count - 1];
            redo.RemoveAt(redo.Count - 1);
            undo.Add(move);
            return true;
        }

        public void Clear()
        {
            undo.Clear();
            redo.Clear();
        }
    }
}
