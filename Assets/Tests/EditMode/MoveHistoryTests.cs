using NUnit.Framework;
using ScriptCube.Core;

namespace ScriptCube.Tests
{
    public class MoveHistoryTests
    {
        static CubeMove Move(string notation)
        {
            return MoveNotation.Parse(notation, 3)[0];
        }

        [Test]
        public void Undo_ReturnsTheInverseOfTheLatestMove()
        {
            var history = new MoveHistory();
            history.Record(Move("R"));
            history.Record(Move("U"));

            Assert.IsTrue(history.TryUndo(out CubeMove first));
            Assert.AreEqual(Move("U'"), first);
            Assert.IsTrue(history.TryUndo(out CubeMove second));
            Assert.AreEqual(Move("R'"), second);
            Assert.IsFalse(history.TryUndo(out CubeMove ignored1));
        }

        [Test]
        public void Redo_ReturnsTheOriginalMoves_InOrder()
        {
            var history = new MoveHistory();
            history.Record(Move("R"));
            history.Record(Move("U"));
            history.TryUndo(out CubeMove ignored2);
            history.TryUndo(out CubeMove ignored3);

            Assert.AreEqual(2, history.RedoCount);
            Assert.IsTrue(history.TryRedo(out CubeMove first));
            Assert.AreEqual(Move("R"), first);
            Assert.IsTrue(history.TryRedo(out CubeMove second));
            Assert.AreEqual(Move("U"), second);
            Assert.IsFalse(history.TryRedo(out CubeMove ignored4));
            Assert.AreEqual(2, history.UndoCount);
        }

        [Test]
        public void RecordingAfterUndo_ClearsRedo()
        {
            var history = new MoveHistory();
            history.Record(Move("R"));
            history.TryUndo(out CubeMove ignored5);
            Assert.IsTrue(history.CanRedo);

            history.Record(Move("F"));
            Assert.IsFalse(history.CanRedo);
            Assert.AreEqual(1, history.UndoCount);
        }

        [Test]
        public void Capacity_DropsTheOldestEntry()
        {
            var history = new MoveHistory(3);
            history.Record(Move("R"));
            history.Record(Move("U"));
            history.Record(Move("F"));
            history.Record(Move("L"));

            Assert.AreEqual(3, history.UndoCount);
            history.TryUndo(out CubeMove ignored6);
            history.TryUndo(out CubeMove ignored7);
            history.TryUndo(out CubeMove oldest);
            Assert.AreEqual(Move("U'"), oldest);
            Assert.IsFalse(history.CanUndo);
        }

        [Test]
        public void EmptyHistory_ReturnsFalseAndLeavesOutputDefault()
        {
            var history = new MoveHistory();
            Assert.IsFalse(history.CanUndo);
            Assert.IsFalse(history.CanRedo);
            Assert.IsFalse(history.TryUndo(out CubeMove undo));
            Assert.IsFalse(history.TryRedo(out CubeMove redo));
            Assert.AreEqual(default(CubeMove), undo);
            Assert.AreEqual(default(CubeMove), redo);
        }

        [Test]
        public void Clear_EmptiesBothStacks()
        {
            var history = new MoveHistory();
            history.Record(Move("R"));
            history.Record(Move("U"));
            history.TryUndo(out CubeMove ignored8);

            history.Clear();
            Assert.AreEqual(0, history.UndoCount);
            Assert.AreEqual(0, history.RedoCount);
        }
    }
}
