using NUnit.Framework;
using ScriptCube.Core;

namespace ScriptCube.Tests
{
    public class DragTurnResolverTests
    {
        // A camera in front of the cube: +X is right, +Y is up, and the depth
        // axis +Z points mostly away from the viewer.
        static readonly ScreenVector FrontX = new ScreenVector(1f, 0f);
        static readonly ScreenVector FrontY = new ScreenVector(0f, 1f);
        static readonly ScreenVector FrontZ = new ScreenVector(0.1f, 0.1f);

        static bool Resolve(int size, CubeCoord picked, CubeAxis normalAxis, int normalSign,
            float dragX, float dragY, out CubeMove move)
        {
            return DragTurnResolver.TryResolve(size, picked, normalAxis, normalSign,
                FrontX, FrontY, FrontZ, new ScreenVector(dragX, dragY), out move);
        }

        static void AssertResolves(CubeMove expected, int size, CubeCoord picked,
            CubeAxis normalAxis, int normalSign, float dragX, float dragY)
        {
            CubeMove move;
            Assert.IsTrue(Resolve(size, picked, normalAxis, normalSign, dragX, dragY, out move));
            Assert.AreEqual(expected, move);
        }

        // On the front face (normal -Z) of a 3x3: x 0=L..2=R, y 0=D..2=U.

        [Test]
        public void Front_DragRightOnTopRow_IsUPrime()
        {
            // U moves the front toward the left, so U' moves it right.
            AssertResolves(new CubeMove(CubeAxis.Y, 2, 2, -1), 3, new CubeCoord(1, 2, 0), CubeAxis.Z, -1, 20f, 0f);
        }

        [Test]
        public void Front_DragLeftOnBottomRow_IsDPrime()
        {
            // D moves the front toward the right, so D' moves it left.
            AssertResolves(new CubeMove(CubeAxis.Y, 0, 0, +1), 3, new CubeCoord(1, 0, 0), CubeAxis.Z, -1, -20f, 0f);
        }

        [Test]
        public void Front_DragUpOnRightColumn_IsR()
        {
            AssertResolves(new CubeMove(CubeAxis.X, 2, 2, +1), 3, new CubeCoord(2, 1, 0), CubeAxis.Z, -1, 0f, 20f);
        }

        [Test]
        public void Front_DragDownOnLeftColumn_IsL()
        {
            // L moves the front downward.
            AssertResolves(new CubeMove(CubeAxis.X, 0, 0, -1), 3, new CubeCoord(0, 1, 0), CubeAxis.Z, -1, 0f, -20f);
        }

        [Test]
        public void Front_DragRightOnMiddleRow_IsTheESlice()
        {
            AssertResolves(new CubeMove(CubeAxis.Y, 1, 1, -1), 3, new CubeCoord(1, 1, 0), CubeAxis.Z, -1, 20f, 0f);
        }

        [Test]
        public void InnerLayerOfALargeCube_IsPickedByPosition()
        {
            // Third row from the top of a 9x9 front face.
            AssertResolves(new CubeMove(CubeAxis.Y, 6, 6, -1), 9, new CubeCoord(4, 6, 0), CubeAxis.Z, -1, 20f, 0f);
        }

        [Test]
        public void ShortOrZeroDrags_AreNotResolved()
        {
            CubeMove move;
            Assert.IsFalse(Resolve(3, new CubeCoord(1, 2, 0), CubeAxis.Z, -1, 0f, 0f, out move));
        }

        [Test]
        public void DiagonalDrags_WaitUntilTheyLeanOneWay()
        {
            CubeMove move;
            Assert.IsFalse(Resolve(3, new CubeCoord(1, 2, 0), CubeAxis.Z, -1, 20f, 20f, out move));
            Assert.IsTrue(Resolve(3, new CubeCoord(1, 2, 0), CubeAxis.Z, -1, 30f, 20f, out move));
            Assert.AreEqual(CubeAxis.Y, move.Axis);
        }

        [Test]
        public void ADragAlongTheViewDirection_IsNotResolved()
        {
            // Both tangent axes point at the camera, so no drag can follow them.
            CubeMove move;
            bool ok = DragTurnResolver.TryResolve(3, new CubeCoord(1, 2, 0), CubeAxis.Z, -1,
                new ScreenVector(0f, 0f), new ScreenVector(0f, 0f), FrontZ, new ScreenVector(20f, 0f), out move);
            Assert.IsFalse(ok);
        }

        [Test]
        public void InvalidInput_IsRejected()
        {
            CubeMove move;
            Assert.IsFalse(DragTurnResolver.TryResolve(1, new CubeCoord(0, 0, 0), CubeAxis.Z, -1,
                FrontX, FrontY, FrontZ, new ScreenVector(20f, 0f), out move));
            Assert.IsFalse(DragTurnResolver.TryResolve(3, new CubeCoord(1, 2, 0), CubeAxis.Z, 0,
                FrontX, FrontY, FrontZ, new ScreenVector(20f, 0f), out move));
        }

        [Test]
        public void ARotatedView_PicksTheAxisThatFollowsTheDrag()
        {
            // The cube seen turned 90 degrees: +X now points up the screen and
            // +Y points left. Dragging up on the front face follows +X, so the
            // grabbed piece moves toward +X, which is a Y-axis turn.
            CubeMove move;
            bool ok = DragTurnResolver.TryResolve(3, new CubeCoord(1, 2, 0), CubeAxis.Z, -1,
                new ScreenVector(0f, 1f), new ScreenVector(-1f, 0f), FrontZ, new ScreenVector(0f, 20f), out move);
            Assert.IsTrue(ok);
            Assert.AreEqual(new CubeMove(CubeAxis.Y, 2, 2, -1), move);
        }

        // ---------------------------------------------------------------
        // The grabbed sticker must move TOWARD the pointer on every face,
        // layer and size. Positions are compared in doubled centred coords.
        // ---------------------------------------------------------------

        static CubeCoord FromDoubled(int x, int y, int z, int size)
        {
            return new CubeCoord((x + size - 1) / 2, (y + size - 1) / 2, (z + size - 1) / 2);
        }

        static void ScreenAxesFor(CubeAxis normal, out ScreenVector x, out ScreenVector y, out ScreenVector z,
            out CubeAxis horizontal, out CubeAxis vertical)
        {
            // Lay the two tangent axes along the screen's x and y; the normal
            // points (almost) at the camera.
            ScreenVector right = new ScreenVector(1f, 0f);
            ScreenVector up = new ScreenVector(0f, 1f);
            ScreenVector depth = new ScreenVector(0.05f, 0.05f);

            switch (normal)
            {
                case CubeAxis.X:
                    horizontal = CubeAxis.Z; vertical = CubeAxis.Y;
                    x = depth; y = up; z = right;
                    break;
                case CubeAxis.Y:
                    horizontal = CubeAxis.X; vertical = CubeAxis.Z;
                    x = right; y = depth; z = up;
                    break;
                default:
                    horizontal = CubeAxis.X; vertical = CubeAxis.Y;
                    x = right; y = up; z = depth;
                    break;
            }
        }

        static void Unit(CubeAxis axis, int sign, out int x, out int y, out int z)
        {
            x = axis == CubeAxis.X ? sign : 0;
            y = axis == CubeAxis.Y ? sign : 0;
            z = axis == CubeAxis.Z ? sign : 0;
        }

        [Test]
        public void TheGrabbedStickerAlwaysMovesTowardThePointer()
        {
            int checkedCases = 0;

            for (int size = CubeLimits.MinSize; size <= CubeLimits.MaxSize; size++)
            {
                foreach (CubeAxis normalAxis in new[] { CubeAxis.X, CubeAxis.Y, CubeAxis.Z })
                {
                    foreach (int normalSign in new[] { -1, 1 })
                    {
                        ScreenVector sx, sy, sz;
                        CubeAxis horizontal, vertical;
                        ScreenAxesFor(normalAxis, out sx, out sy, out sz, out horizontal, out vertical);

                        for (int a = 0; a < size; a++)
                        for (int b = 0; b < size; b++)
                        {
                            // Build a cubelet on the face: fixed layer on the normal axis.
                            int fixedLayer = normalSign > 0 ? size - 1 : 0;
                            int[] c = new int[3];
                            c[(int)normalAxis] = fixedLayer;
                            c[(int)horizontal] = a;
                            c[(int)vertical] = b;
                            var picked = new CubeCoord(c[0], c[1], c[2]);

                            foreach (int dragAxisIsHorizontal in new[] { 0, 1 })
                            foreach (int dragSign in new[] { -1, 1 })
                            {
                                float dragX = dragAxisIsHorizontal == 1 ? dragSign * 30f : 0f;
                                float dragY = dragAxisIsHorizontal == 0 ? dragSign * 30f : 0f;
                                CubeAxis dragAxis = dragAxisIsHorizontal == 1 ? horizontal : vertical;

                                CubeMove move;
                                Assert.IsTrue(DragTurnResolver.TryResolve(size, picked, normalAxis, normalSign,
                                    sx, sy, sz, new ScreenVector(dragX, dragY), out move));

                                // The turn must contain the grabbed cubelet and be a quarter turn.
                                Assert.IsTrue(move.Contains(picked.Get(move.Axis)));
                                Assert.AreEqual(1, move.LayerCount);
                                Assert.AreEqual(1, System.Math.Abs(move.Quarters));
                                Assert.AreNotEqual(normalAxis, move.Axis);
                                Assert.AreNotEqual(dragAxis, move.Axis);

                                CubeCoord after = CubeRotation.Apply(move, picked, size);

                                int dx, dy, dz;
                                Unit(dragAxis, dragSign, out dx, out dy, out dz);
                                int disp = (2 * after.X - 2 * picked.X) * dx
                                         + (2 * after.Y - 2 * picked.Y) * dy
                                         + (2 * after.Z - 2 * picked.Z) * dz;

                                // Never moves against the drag. (Corner-most pieces slide
                                // straight inwards, which is exactly zero along the drag.)
                                Assert.IsTrue(disp >= 0,
                                    "size " + size + " " + normalAxis + normalSign + " picked " + picked
                                    + " drag " + dragAxis + dragSign + " -> " + move + " moved " + disp);
                                checkedCases++;
                            }
                        }
                    }
                }
            }

            Assert.IsTrue(checkedCases > 1000);
        }
    }
}
