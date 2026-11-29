using System.Collections.Generic;
using NUnit.Framework;
using ScriptCube.Core;

namespace ScriptCube.Tests
{
    public class MoveNotationTests
    {
        static List<CubeMove> Parse(string text, int size)
        {
            return MoveNotation.Parse(text, size);
        }

        static void AssertMoves(string text, int size, params CubeMove[] expected)
        {
            List<CubeMove> actual = Parse(text, size);
            Assert.AreEqual(expected.Length, actual.Count, "move count for '" + text + "'");
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.AreEqual(expected[i], actual[i], "move " + i + " of '" + text + "'");
            }
        }

        static void AssertFails(string text, int size)
        {
            List<CubeMove> moves;
            string error;
            Assert.IsFalse(MoveNotation.TryParse(text, size, out moves, out error), "'" + text + "' should not parse");
            Assert.IsNotNull(error);
            Assert.AreEqual(0, moves.Count);
        }

        [Test]
        public void FaceMoves_UseStandardTurnDirections_On3x3()
        {
            // Clockwise as seen from the face: positive about +axis for R/U/B,
            // negative for L/D/F.
            AssertMoves("R", 3, new CubeMove(CubeAxis.X, 2, 2, +1));
            AssertMoves("L", 3, new CubeMove(CubeAxis.X, 0, 0, -1));
            AssertMoves("U", 3, new CubeMove(CubeAxis.Y, 2, 2, +1));
            AssertMoves("D", 3, new CubeMove(CubeAxis.Y, 0, 0, -1));
            AssertMoves("F", 3, new CubeMove(CubeAxis.Z, 0, 0, -1));
            AssertMoves("B", 3, new CubeMove(CubeAxis.Z, 2, 2, +1));
        }

        [Test]
        public void PrimeInvertsDirection()
        {
            AssertMoves("R'", 3, new CubeMove(CubeAxis.X, 2, 2, -1));
            AssertMoves("L'", 3, new CubeMove(CubeAxis.X, 0, 0, +1));
            AssertMoves("F'", 3, new CubeMove(CubeAxis.Z, 0, 0, +1));
        }

        [Test]
        public void TypographicApostrophesAreAccepted()
        {
            AssertMoves("R’ U‘", 3,
                new CubeMove(CubeAxis.X, 2, 2, -1),
                new CubeMove(CubeAxis.Y, 2, 2, -1));
        }

        [Test]
        public void HalfTurns()
        {
            AssertMoves("R2", 3, new CubeMove(CubeAxis.X, 2, 2, +2));
            AssertMoves("R2'", 3, new CubeMove(CubeAxis.X, 2, 2, -2));
            AssertMoves("R'2", 3, new CubeMove(CubeAxis.X, 2, 2, -2));
            AssertMoves("F2", 3, new CubeMove(CubeAxis.Z, 0, 0, -2));
        }

        [Test]
        public void SeparatorsAreWhitespaceAndCommas()
        {
            Assert.AreEqual(3, Parse("R, U,\n\tF", 3).Count);
            Assert.AreEqual(2, Parse("RU", 3).Count);
        }

        [Test]
        public void EmptyInputIsNotAnError()
        {
            Assert.AreEqual(0, Parse("", 3).Count);
            Assert.AreEqual(0, Parse("   ", 3).Count);
            Assert.AreEqual(0, Parse(null, 3).Count);
        }

        [Test]
        public void WideMoves_UseTheOuterTwoLayers()
        {
            AssertMoves("Rw", 4, new CubeMove(CubeAxis.X, 2, 3, +1));
            AssertMoves("r", 4, new CubeMove(CubeAxis.X, 2, 3, +1));
            AssertMoves("Lw", 5, new CubeMove(CubeAxis.X, 0, 1, -1));
            AssertMoves("Uw'", 5, new CubeMove(CubeAxis.Y, 3, 4, -1));
            AssertMoves("Fw", 3, new CubeMove(CubeAxis.Z, 0, 1, -1));
        }

        [Test]
        public void NumberedWideMoves_UseThatManyLayers()
        {
            AssertMoves("3Rw", 6, new CubeMove(CubeAxis.X, 3, 5, +1));
            AssertMoves("3Lw'", 6, new CubeMove(CubeAxis.X, 0, 2, +1));
            AssertMoves("4Bw2", 9, new CubeMove(CubeAxis.Z, 5, 8, +2));
        }

        [Test]
        public void NumberedFaceMoves_TurnOnlyThatLayer()
        {
            AssertMoves("2R", 5, new CubeMove(CubeAxis.X, 3, 3, +1));
            AssertMoves("2L", 5, new CubeMove(CubeAxis.X, 1, 1, -1));
            AssertMoves("3F", 7, new CubeMove(CubeAxis.Z, 2, 2, -1));
            AssertMoves("3U'", 7, new CubeMove(CubeAxis.Y, 4, 4, -1));
        }

        [Test]
        public void Slices_FollowTheirLowSideFaceOnOddSizes()
        {
            AssertMoves("M", 3, new CubeMove(CubeAxis.X, 1, 1, -1));
            AssertMoves("E", 3, new CubeMove(CubeAxis.Y, 1, 1, -1));
            AssertMoves("S", 3, new CubeMove(CubeAxis.Z, 1, 1, -1));
            AssertMoves("M'", 3, new CubeMove(CubeAxis.X, 1, 1, +1));
            AssertMoves("M", 5, new CubeMove(CubeAxis.X, 2, 2, -1));
        }

        [Test]
        public void WholeCubeRotations_FollowRUAndF()
        {
            AssertMoves("x", 3, new CubeMove(CubeAxis.X, 0, 2, +1));
            AssertMoves("y", 4, new CubeMove(CubeAxis.Y, 0, 3, +1));
            AssertMoves("z", 5, new CubeMove(CubeAxis.Z, 0, 4, -1));
            AssertMoves("z'", 5, new CubeMove(CubeAxis.Z, 0, 4, +1));
        }

        [Test]
        public void Groups_RepeatAndInvert()
        {
            AssertMoves("(R U)2", 3,
                new CubeMove(CubeAxis.X, 2, 2, +1), new CubeMove(CubeAxis.Y, 2, 2, +1),
                new CubeMove(CubeAxis.X, 2, 2, +1), new CubeMove(CubeAxis.Y, 2, 2, +1));

            AssertMoves("(R U)'", 3,
                new CubeMove(CubeAxis.Y, 2, 2, -1), new CubeMove(CubeAxis.X, 2, 2, -1));

            Assert.AreEqual(24, Parse("(R U R' U')6", 3).Count);
            Assert.AreEqual(12, Parse("((R)2 U)4", 3).Count); // (R R U) x 4
        }

        [Test]
        public void Parse_IsCaseSensitiveWhereNotationIs()
        {
            // Upper-case face = outer layer only, lower-case = wide.
            Assert.AreEqual(1, Parse("R", 4)[0].LayerCount);
            Assert.AreEqual(2, Parse("r", 4)[0].LayerCount);
        }

        [TestCase("R Q")]
        [TestCase("R U)")]
        [TestCase("(R U")]
        [TestCase("0R")]
        [TestCase("R3")]
        [TestCase("rw")]
        [TestCase("3x")]
        [TestCase("3M")]
        [TestCase("(R U)0")]
        [TestCase("(R U)9999")]
        [TestCase("4")]
        public void InvalidNotation_IsRejected(string text)
        {
            AssertFails(text, 3);
        }

        [Test]
        public void LayersThatDoNotExist_AreRejected()
        {
            AssertFails("4R", 3);
            AssertFails("3Rw", 2);
            AssertFails("9R", 8);
        }

        [Test]
        public void SlicesAreRejectedOnEvenSizes()
        {
            AssertFails("M", 2);
            AssertFails("E", 4);
            AssertFails("S", 6);
        }

        [Test]
        public void ErrorMessage_MentionsThePosition()
        {
            List<CubeMove> moves;
            string error;
            MoveNotation.TryParse("R U Q", 3, out moves, out error);
            StringAssert.Contains("position 5", error);
            StringAssert.Contains("'Q'", error);
        }

        [Test]
        public void UnsupportedSizes_AreRejected()
        {
            AssertFails("R", 1);
            AssertFails("R", 10);
            Assert.AreEqual(1, Parse("R", CubeLimits.MaxSize).Count);
            Assert.AreEqual(1, Parse("R", CubeLimits.MinSize).Count);
        }

        [Test]
        public void Invert_ReversesOrderAndDirection()
        {
            List<CubeMove> forward = Parse("R U2 F'", 3);
            List<CubeMove> back = MoveNotation.Invert(forward);
            List<CubeMove> expected = Parse("F U2' R'", 3);
            Assert.AreEqual(expected.Count, back.Count);
            for (int i = 0; i < back.Count; i++)
            {
                Assert.AreEqual(expected[i], back[i]);
            }
        }

        [Test]
        public void ParsedMovesAreAlwaysValidForTheirSize()
        {
            string alg = "R U' F2 Lw 2D B' M E' S2 x y z' (R U)2'";
            foreach (int size in new[] { 3, 5, 7, 9 })
            {
                foreach (CubeMove move in Parse(alg, size))
                {
                    Assert.IsTrue(move.IsValidFor(size), move + " on " + size);
                }
            }
        }
    }
}
