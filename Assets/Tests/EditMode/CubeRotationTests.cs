using System.Collections.Generic;
using NUnit.Framework;
using ScriptCube.Core;

namespace ScriptCube.Tests
{
    public class CubeRotationTests
    {
        static CubeCoord Turn(string notation, int size, CubeCoord start)
        {
            CubeCoord c = start;
            foreach (CubeMove m in MoveNotation.Parse(notation, size))
            {
                c = CubeRotation.Apply(m, c, size);
            }
            return c;
        }

        // On a 3x3, index coords are x: 0=L..2=R, y: 0=D..2=U, z: 0=F..2=B.

        [Test]
        public void R_CarriesTheFrontRightEdgeUp()
        {
            Assert.AreEqual(new CubeCoord(2, 2, 1), Turn("R", 3, new CubeCoord(2, 1, 0)));
        }

        [Test]
        public void U_CarriesTheFrontTopEdgeToTheLeft()
        {
            Assert.AreEqual(new CubeCoord(0, 2, 1), Turn("U", 3, new CubeCoord(1, 2, 0)));
        }

        [Test]
        public void F_CarriesTheTopFrontEdgeToTheRight()
        {
            Assert.AreEqual(new CubeCoord(2, 1, 0), Turn("F", 3, new CubeCoord(1, 2, 0)));
        }

        [Test]
        public void L_CarriesTheTopLeftEdgeToTheFront()
        {
            Assert.AreEqual(new CubeCoord(0, 1, 0), Turn("L", 3, new CubeCoord(0, 2, 1)));
        }

        [Test]
        public void D_CarriesTheFrontBottomEdgeToTheRight()
        {
            Assert.AreEqual(new CubeCoord(2, 0, 1), Turn("D", 3, new CubeCoord(1, 0, 0)));
        }

        [Test]
        public void B_CarriesTheTopBackEdgeToTheLeft()
        {
            Assert.AreEqual(new CubeCoord(0, 1, 2), Turn("B", 3, new CubeCoord(1, 2, 2)));
        }

        [Test]
        public void Slices_FollowTheirFaces()
        {
            // M follows L: the top-middle piece goes to the front.
            Assert.AreEqual(new CubeCoord(1, 1, 0), Turn("M", 3, new CubeCoord(1, 2, 1)));
            // E follows D: the front-middle piece goes to the right.
            Assert.AreEqual(new CubeCoord(2, 1, 1), Turn("E", 3, new CubeCoord(1, 1, 0)));
            // S follows F: the top-middle piece goes to the right.
            Assert.AreEqual(new CubeCoord(2, 1, 1), Turn("S", 3, new CubeCoord(1, 2, 1)));
        }

        [Test]
        public void WholeCubeRotations_MatchTheirFaces()
        {
            // x like R, y like U, z like F.
            Assert.AreEqual(Turn("R", 3, new CubeCoord(2, 1, 0)), Turn("x", 3, new CubeCoord(2, 1, 0)));
            Assert.AreEqual(Turn("U", 3, new CubeCoord(1, 2, 0)), Turn("y", 3, new CubeCoord(1, 2, 0)));
            Assert.AreEqual(Turn("F", 3, new CubeCoord(1, 2, 0)), Turn("z", 3, new CubeCoord(1, 2, 0)));
        }

        [Test]
        public void EvenSizes_StayOnIntegerLayers()
        {
            // 4x4, R carries front-right-middle-ish piece (3,1,0) up to (3,3,1).
            Assert.AreEqual(new CubeCoord(3, 3, 1), Turn("R", 4, new CubeCoord(3, 1, 0)));
        }

        [Test]
        public void FourQuarterTurnsAreTheIdentity_AndInverseUndoes()
        {
            foreach (int size in new[] { 2, 3, 4, 5, 8, 9 })
            {
                foreach (CubeAxis axis in new[] { CubeAxis.X, CubeAxis.Y, CubeAxis.Z })
                {
                    for (int x = 0; x < size; x++)
                    for (int y = 0; y < size; y++)
                    for (int z = 0; z < size; z++)
                    {
                        var start = new CubeCoord(x, y, z);
                        CubeCoord c = start;
                        for (int i = 0; i < 4; i++) c = CubeRotation.Rotate(c, axis, 1, size);
                        Assert.AreEqual(start, c);

                        CubeCoord there = CubeRotation.Rotate(start, axis, 1, size);
                        Assert.AreEqual(start, CubeRotation.Rotate(there, axis, -1, size));

                        Assert.AreEqual(
                            CubeRotation.Rotate(CubeRotation.Rotate(start, axis, 1, size), axis, 1, size),
                            CubeRotation.Rotate(start, axis, 2, size));
                    }
                }
            }
        }

        [Test]
        public void ATurnIsAPermutationOfEveryPosition_AndKeepsItsAxisLayer()
        {
            foreach (int size in new[] { 2, 3, 6, 9 })
            {
                CubeMove move = MoveNotation.Parse("Rw", size)[0];
                var seen = new HashSet<CubeCoord>();
                for (int x = 0; x < size; x++)
                for (int y = 0; y < size; y++)
                for (int z = 0; z < size; z++)
                {
                    var from = new CubeCoord(x, y, z);
                    CubeCoord to = CubeRotation.Apply(move, from, size);
                    Assert.IsTrue(seen.Add(to), "two pieces landed on " + to);
                    Assert.AreEqual(from.Get(move.Axis), to.Get(move.Axis));
                    Assert.IsTrue(to.X >= 0 && to.X < size && to.Y >= 0 && to.Y < size && to.Z >= 0 && to.Z < size);
                }
                Assert.AreEqual(size * size * size, seen.Count);
            }
        }

        [Test]
        public void PiecesOutsideTheTurningLayersDoNotMove()
        {
            CubeMove move = MoveNotation.Parse("R", 5)[0];
            var still = new CubeCoord(1, 3, 2);
            Assert.AreEqual(still, CubeRotation.Apply(move, still, 5));
        }

        [Test]
        public void SexyMove_HasOrderSix()
        {
            foreach (int size in new[] { 3, 4, 7 })
            {
                List<CubeMove> alg = MoveNotation.Parse("R U R' U'", size);
                bool allHome = true;
                bool movedAfterOne = false;

                for (int x = 0; x < size; x++)
                for (int y = 0; y < size; y++)
                for (int z = 0; z < size; z++)
                {
                    var start = new CubeCoord(x, y, z);
                    CubeCoord c = start;
                    for (int rep = 1; rep <= 6; rep++)
                    {
                        foreach (CubeMove m in alg) c = CubeRotation.Apply(m, c, size);
                        if (rep == 1 && !c.Equals(start)) movedAfterOne = true;
                    }
                    if (!c.Equals(start)) allHome = false;
                }

                Assert.IsTrue(allHome, "size " + size);
                Assert.IsTrue(movedAfterOne, "size " + size);
            }
        }

        [Test]
        public void MovesFollowedByTheirInverseRestoreEveryPiece()
        {
            string alg = "R U' F2 Lw 2D B' x y z' E";
            foreach (int size in new[] { 3, 5, 9 })
            {
                List<CubeMove> forward = MoveNotation.Parse(alg, size);
                List<CubeMove> back = MoveNotation.Invert(forward);

                for (int x = 0; x < size; x++)
                for (int y = 0; y < size; y++)
                for (int z = 0; z < size; z++)
                {
                    var start = new CubeCoord(x, y, z);
                    CubeCoord c = start;
                    foreach (CubeMove m in forward) c = CubeRotation.Apply(m, c, size);
                    foreach (CubeMove m in back) c = CubeRotation.Apply(m, c, size);
                    Assert.AreEqual(start, c);
                }
            }
        }

        [Test]
        public void RotateVector_QuarterAboutX_MovesFrontToUp()
        {
            int x = 0, y = 0, z = -1;
            CubeRotation.RotateVector(ref x, ref y, ref z, CubeAxis.X, 1);
            Assert.AreEqual(0, x);
            Assert.AreEqual(1, y);
            Assert.AreEqual(0, z);
        }

        [Test]
        public void RotateVector_MatchesRotate_ForEverySizeCoordAxisAndTurn()
        {
            CubeAxis[] axes = { CubeAxis.X, CubeAxis.Y, CubeAxis.Z };
            for (int size = 2; size <= 9; size++)
            {
                for (int cx = 0; cx < size; cx++)
                for (int cy = 0; cy < size; cy++)
                for (int cz = 0; cz < size; cz++)
                foreach (CubeAxis axis in axes)
                for (int quarters = -2; quarters <= 2; quarters++)
                {
                    int x = 2 * cx - (size - 1);
                    int y = 2 * cy - (size - 1);
                    int z = 2 * cz - (size - 1);
                    CubeRotation.RotateVector(ref x, ref y, ref z, axis, quarters);
                    var viaVector = new CubeCoord((x + size - 1) / 2, (y + size - 1) / 2, (z + size - 1) / 2);
                    var viaRotate = CubeRotation.Rotate(new CubeCoord(cx, cy, cz), axis, quarters, size);
                    Assert.AreEqual(viaRotate, viaVector, "size " + size + " axis " + axis + " quarters " + quarters);
                }
            }
        }
    }
}
