using System.Collections.Generic;
using NUnit.Framework;
using ScriptCube.Core;

namespace ScriptCube.Tests
{
    public class KeyboardMovesTests
    {
        static CubeMove Face(CubeFace face, int size, int digit, bool wide, bool prime)
        {
            CubeMove move;
            string problem;
            Assert.IsTrue(KeyboardMoves.TryFace(face, size, digit, wide, prime, out move, out problem), problem);
            return move;
        }

        [Test]
        public void PlainFaceKeys_AreTheOuterLayer()
        {
            Assert.AreEqual(new CubeMove(CubeAxis.X, 2, 2, +1), Face(CubeFace.R, 3, 0, false, false));
            Assert.AreEqual(new CubeMove(CubeAxis.X, 0, 0, -1), Face(CubeFace.L, 3, 0, false, false));
            Assert.AreEqual(new CubeMove(CubeAxis.Z, 0, 0, -1), Face(CubeFace.F, 3, 0, false, false));
        }

        [Test]
        public void Shift_ReversesTheTurn()
        {
            Assert.AreEqual(new CubeMove(CubeAxis.X, 2, 2, -1), Face(CubeFace.R, 3, 0, false, true));
            Assert.AreEqual(new CubeMove(CubeAxis.Y, 0, 0, +1), Face(CubeFace.D, 3, 0, false, true));
        }

        [Test]
        public void ANumber_SelectsThatLayerFromTheFace()
        {
            Assert.AreEqual(new CubeMove(CubeAxis.X, 3, 3, +1), Face(CubeFace.R, 5, 2, false, false));
            Assert.AreEqual(new CubeMove(CubeAxis.X, 2, 2, -1), Face(CubeFace.L, 5, 3, false, false));
            Assert.AreEqual(new CubeMove(CubeAxis.Y, 0, 0, -1), Face(CubeFace.D, 9, 1, false, false));
        }

        [Test]
        public void W_MakesATwoLayerWideTurn_AndANumberSetsTheWidth()
        {
            Assert.AreEqual(new CubeMove(CubeAxis.X, 2, 3, +1), Face(CubeFace.R, 4, 0, true, false));
            Assert.AreEqual(new CubeMove(CubeAxis.X, 3, 5, +1), Face(CubeFace.R, 6, 3, true, false));
            Assert.AreEqual(new CubeMove(CubeAxis.X, 3, 5, -1), Face(CubeFace.R, 6, 3, true, true));
        }

        [Test]
        public void LayersThatDoNotExist_ComeBackWithAReason()
        {
            CubeMove move;
            string problem;
            Assert.IsFalse(KeyboardMoves.TryFace(CubeFace.R, 5, 7, false, false, out move, out problem));
            StringAssert.Contains("no layer 7", problem);

            Assert.IsFalse(KeyboardMoves.TryFace(CubeFace.R, 5, 6, true, false, out move, out problem));
            StringAssert.Contains("6 layers", problem);
        }

        [Test]
        public void EveryComboMatchesTheNotationParser()
        {
            var faceLetters = new Dictionary<CubeFace, string>
            {
                { CubeFace.R, "R" }, { CubeFace.L, "L" }, { CubeFace.U, "U" },
                { CubeFace.D, "D" }, { CubeFace.F, "F" }, { CubeFace.B, "B" }
            };

            int compared = 0;
            for (int size = CubeLimits.MinSize; size <= CubeLimits.MaxSize; size++)
            foreach (var pair in faceLetters)
            for (int digit = 0; digit <= 9; digit++)
            foreach (bool wide in new[] { false, true })
            foreach (bool prime in new[] { false, true })
            {
                CubeMove move;
                string problem;
                bool ok = KeyboardMoves.TryFace(pair.Key, size, digit, wide, prime, out move, out problem);

                string notation = (digit > 0 ? digit.ToString() : "")
                    + pair.Value + (wide ? "w" : "") + (prime ? "'" : "");
                List<CubeMove> parsed;
                string error;
                bool parsedOk = MoveNotation.TryParse(notation, size, out parsed, out error);

                Assert.AreEqual(parsedOk, ok, notation + " on " + size);
                if (ok)
                {
                    Assert.AreEqual(parsed[0], move, notation + " on " + size);
                    compared++;
                }
            }

            Assert.IsTrue(compared > 500);
        }

        [Test]
        public void Slices_WorkOnOddSizesOnly()
        {
            CubeMove move;
            string problem;
            Assert.IsTrue(KeyboardMoves.TrySlice(CubeAxis.X, 3, false, out move, out problem));
            Assert.AreEqual(MoveNotation.Parse("M", 3)[0], move);

            Assert.IsTrue(KeyboardMoves.TrySlice(CubeAxis.Y, 7, true, out move, out problem));
            Assert.AreEqual(MoveNotation.Parse("E'", 7)[0], move);

            Assert.IsFalse(KeyboardMoves.TrySlice(CubeAxis.Z, 6, false, out move, out problem));
            StringAssert.Contains("odd cube size", problem);
        }

        [Test]
        public void Rotations_MatchTheNotation()
        {
            Assert.AreEqual(MoveNotation.Parse("x", 5)[0], KeyboardMoves.Rotation(CubeAxis.X, 5, false));
            Assert.AreEqual(MoveNotation.Parse("y'", 5)[0], KeyboardMoves.Rotation(CubeAxis.Y, 5, true));
            Assert.AreEqual(MoveNotation.Parse("z", 4)[0], KeyboardMoves.Rotation(CubeAxis.Z, 4, false));
        }
    }

    public class ControlsGuideTests
    {
        static bool HasKeys(List<GuideSection> sections, string keys)
        {
            foreach (GuideSection s in sections)
                foreach (GuideEntry e in s.Entries)
                    if (e.Keys == keys) return true;
            return false;
        }

        [Test]
        public void MiddleSliceHelp_IsShownOnlyWhereItWorks()
        {
            Assert.IsTrue(HasKeys(ControlsGuide.Build(3), "M E S"));
            Assert.IsTrue(HasKeys(ControlsGuide.Build(9), "M E S"));
            Assert.IsFalse(HasKeys(ControlsGuide.Build(2), "M E S"));
            Assert.IsFalse(HasKeys(ControlsGuide.Build(6), "M E S"));
        }

        [Test]
        public void UndoRedoHelp_IsShownForEverySize()
        {
            for (int size = 2; size <= 9; size++)
            {
                Assert.IsTrue(HasKeys(ControlsGuide.Build(size), "Ctrl + Z / Ctrl + Y"), "size " + size);
            }
        }

        [Test]
        public void LayerNumberRange_FollowsTheSize()
        {
            Assert.IsTrue(HasKeys(ControlsGuide.Build(6), "1-6 + face"));
            Assert.IsTrue(HasKeys(ControlsGuide.Build(9), "1-9 + face"));
            Assert.IsTrue(HasKeys(ControlsGuide.Build(2), "1-2 + face"));
        }

        [Test]
        public void WideHelp_IsHiddenOnA2x2()
        {
            Assert.IsFalse(HasKeys(ControlsGuide.Build(2), "W + face"));
            Assert.IsTrue(HasKeys(ControlsGuide.Build(3), "W + face"));
            Assert.IsTrue(HasKeys(ControlsGuide.Build(7), "1-7 + W + face"));
        }

        [Test]
        public void EverySize_HasMouseAndKeyboardHelpWithNoEmptyText()
        {
            for (int size = CubeLimits.MinSize; size <= CubeLimits.MaxSize; size++)
            {
                List<GuideSection> sections = ControlsGuide.Build(size);
                Assert.AreEqual(2, sections.Count);
                foreach (GuideSection s in sections)
                {
                    Assert.IsFalse(string.IsNullOrEmpty(s.Title));
                    Assert.IsTrue(s.Entries.Count > 0);
                    foreach (GuideEntry e in s.Entries)
                    {
                        Assert.IsFalse(string.IsNullOrEmpty(e.Keys));
                        Assert.IsFalse(string.IsNullOrEmpty(e.Description));
                    }
                }
                StringAssert.Contains(size + "x" + size + "x" + size, ControlsGuide.Title(size));
            }
        }
    }
}
