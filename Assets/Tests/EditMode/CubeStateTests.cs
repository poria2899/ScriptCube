using System;
using System.Collections.Generic;
using NUnit.Framework;
using ScriptCube.Core;

namespace ScriptCube.Tests
{
    public class CubeStateTests
    {
        static readonly CubeFace[] AllFaces =
        {
            CubeFace.U, CubeFace.D, CubeFace.F, CubeFace.B, CubeFace.R, CubeFace.L
        };

        static CubeState Solved(int size)
        {
            return new CubeState(size);
        }

        static CubeState After(int size, string notation)
        {
            var state = new CubeState(size);
            state.Apply(MoveNotation.Parse(notation, size));
            return state;
        }

        static List<CubeMove> RandomMoves(int size, int count, int seed)
        {
            var random = new Random(seed);
            var moves = new List<CubeMove>();
            for (int i = 0; i < count; i++)
            {
                var axis = (CubeAxis)random.Next(3);
                int first = random.Next(size);
                int last = random.Next(first, size);
                int quarters = random.Next(2) == 0 ? 1 : -1;
                if (random.Next(4) == 0) quarters *= 2;
                moves.Add(new CubeMove(axis, first, last, quarters));
            }
            return moves;
        }

        [Test]
        public void NewCube_IsSolved_AndEachStickerMatchesItsFace()
        {
            for (int size = 2; size <= 9; size++)
            {
                CubeState state = Solved(size);
                Assert.IsTrue(state.IsSolved, "size " + size);
                foreach (CubeFace face in AllFaces)
                for (int row = 0; row < size; row++)
                for (int col = 0; col < size; col++)
                {
                    Assert.AreEqual(face, state.StickerAt(face, row, col), "size " + size);
                }
            }
        }

        [Test]
        public void InvalidSize_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new CubeState(1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CubeState(10));
        }

        [Test]
        public void ClockwiseR_On3x3_BringsDownColourToFrontRightColumn()
        {
            CubeState state = After(3, "R");
            for (int row = 0; row < 3; row++)
            {
                Assert.AreEqual(CubeFace.D, state.StickerAt(CubeFace.F, row, 2), "F right column row " + row);
                Assert.AreEqual(CubeFace.F, state.StickerAt(CubeFace.F, row, 0), "F left column row " + row);
                Assert.AreEqual(CubeFace.F, state.StickerAt(CubeFace.U, row, 2), "U right column row " + row);
            }
        }

        [Test]
        public void AMoveFollowedByItsInverse_RestoresTheCube()
        {
            string[] faces = { "R", "L", "U", "D", "F", "B" };
            for (int size = 2; size <= 9; size++)
            {
                foreach (string face in faces)
                {
                    CubeState state = After(size, face + " " + face + "'");
                    Assert.IsTrue(state.IsSolved, face + " on size " + size);
                    Assert.AreEqual(Solved(size), state, face + " on size " + size);
                }
            }
        }

        [Test]
        public void SexyMoveRepeatedSixTimes_Restores3x3()
        {
            Assert.IsFalse(After(3, "R U R' U'").IsSolved);
            Assert.IsTrue(After(3, "R U R' U' R U R' U' R U R' U' R U R' U' R U R' U' R U R' U'").IsSolved);
        }

        [Test]
        public void QuarterTurnRepeated_FourTimes_Restores()
        {
            Assert.IsFalse(After(5, "2R").IsSolved);
            Assert.IsTrue(After(5, "2R 2R 2R 2R").IsSolved);
        }

        [Test]
        public void OppositeFaces_Commute()
        {
            Assert.AreEqual(After(3, "R L"), After(3, "L R"));
        }

        [Test]
        public void WholeCubeRotation_KeepsASolvedCubeSolved_ButMovesTheColours()
        {
            for (int size = 2; size <= 9; size++)
            {
                CubeState state = After(size, "x");
                Assert.IsTrue(state.IsSolved, "size " + size);
                Assert.AreEqual(CubeFace.F, state.StickerAt(CubeFace.U, 0, 0), "size " + size);
            }
        }

        [Test]
        public void EveryColourKeepsNSquareStickers_AfterRandomMoves()
        {
            for (int size = 2; size <= 9; size++)
            {
                var state = new CubeState(size);
                state.Apply(RandomMoves(size, 200, 1));

                var counts = new Dictionary<CubeFace, int>();
                foreach (CubeFace face in AllFaces)
                for (int row = 0; row < size; row++)
                for (int col = 0; col < size; col++)
                {
                    CubeFace colour = state.StickerAt(face, row, col);
                    counts[colour] = counts.ContainsKey(colour) ? counts[colour] + 1 : 1;
                }

                foreach (CubeFace colour in AllFaces)
                {
                    Assert.AreEqual(size * size, counts[colour], "size " + size + " colour " + colour);
                }
            }
        }

        [Test]
        public void RandomSequenceThenReversedInverses_IsSolved()
        {
            for (int size = 2; size <= 9; size++)
            {
                List<CubeMove> moves = RandomMoves(size, 200, 1);
                var state = new CubeState(size);
                state.Apply(moves);
                state.Apply(MoveNotation.Invert(moves));
                Assert.IsTrue(state.IsSolved, "size " + size);
            }
        }

        [Test]
        public void InvalidMove_Throws()
        {
            var state = new CubeState(3);
            Assert.Throws<ArgumentException>(() => state.Apply(new CubeMove(CubeAxis.X, 0, 3, 1)));
        }

        [Test]
        public void Clone_IsIndependent_AndEqual()
        {
            CubeState original = After(3, "R U");
            CubeState copy = original.Clone();
            Assert.AreEqual(original, copy);

            copy.Apply(MoveNotation.Parse("F", 3));
            Assert.AreNotEqual(original, copy);
            Assert.AreEqual(After(3, "R U"), original);
        }

        [Test]
        public void Reset_RestoresSolved()
        {
            CubeState state = After(4, "R U F");
            Assert.IsFalse(state.IsSolved);
            state.Reset();
            Assert.IsTrue(state.IsSolved);
        }
    }
}
