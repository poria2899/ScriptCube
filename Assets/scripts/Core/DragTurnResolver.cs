using System;

namespace ScriptCube.Core
{
    /// <summary>
    /// Turns "I grabbed this sticker and dragged that way" into a CubeMove.
    ///
    /// The grabbed face has a normal n. Dragging along one of the face's two
    /// tangent axes (direction d) turns the layer that contains the grabbed
    /// cubelet, around the axis perpendicular to both n and d. In Unity's
    /// maths a positive rotation about axis a moves a point p in the
    /// direction a x p, so choosing a = n x d makes the grabbed sticker move
    /// toward the pointer.
    ///
    /// The camera can look at the cube from any angle, so the caller supplies
    /// where each cube axis points on the screen; the tangent axis best lined
    /// up with the drag wins.
    /// </summary>
    public static class DragTurnResolver
    {
        /// <summary>How closely the drag must follow a tangent axis (cosine of the angle).</summary>
        public const float MinAlignment = 0.5f;

        /// <summary>
        /// How much better the winning axis must align than the runner-up.
        /// A near-diagonal drag is not decided until it leans one way.
        /// </summary>
        public const float MinMargin = 0.05f;

        /// <param name="size">Cube size.</param>
        /// <param name="picked">Coordinate of the grabbed cubelet.</param>
        /// <param name="normalAxis">Axis of the grabbed face's normal.</param>
        /// <param name="normalSign">+1 if the face points along +axis, -1 if along -axis.</param>
        /// <param name="screenX">Where +X points on screen at the grabbed point.</param>
        /// <param name="screenY">Where +Y points on screen at the grabbed point.</param>
        /// <param name="screenZ">Where +Z points on screen at the grabbed point.</param>
        /// <param name="drag">Pointer movement since the press.</param>
        /// <returns>
        /// False while the drag is too short, too diagonal or the face is seen
        /// edge-on; the caller should keep waiting for more movement.
        /// </returns>
        public static bool TryResolve(
            int size,
            CubeCoord picked,
            CubeAxis normalAxis,
            int normalSign,
            ScreenVector screenX,
            ScreenVector screenY,
            ScreenVector screenZ,
            ScreenVector drag,
            out CubeMove move)
        {
            move = default(CubeMove);

            if (!CubeLimits.IsValidSize(size)) return false;
            if (normalSign != 1 && normalSign != -1) return false;

            float dragLength = drag.Length;
            if (dragLength < 1e-4f) return false;

            CubeAxis first, second;
            TangentAxes(normalAxis, out first, out second);

            float cosFirst = SignedCosine(drag, dragLength, ScreenOf(first, screenX, screenY, screenZ));
            float cosSecond = SignedCosine(drag, dragLength, ScreenOf(second, screenX, screenY, screenZ));

            float absFirst = Math.Abs(cosFirst);
            float absSecond = Math.Abs(cosSecond);
            float best = Math.Max(absFirst, absSecond);
            float runnerUp = Math.Min(absFirst, absSecond);
            if (best < MinAlignment || best - runnerUp < MinMargin) return false;

            bool firstWins = absFirst >= absSecond;
            CubeAxis dragAxis = firstWins ? first : second;
            int dragSign = (firstWins ? cosFirst : cosSecond) >= 0f ? 1 : -1;

            int nx, ny, nz, dx, dy, dz;
            UnitVector(normalAxis, normalSign, out nx, out ny, out nz);
            UnitVector(dragAxis, dragSign, out dx, out dy, out dz);

            // a = n x d
            int ax = ny * dz - nz * dy;
            int ay = nz * dx - nx * dz;
            int az = nx * dy - ny * dx;

            CubeAxis turnAxis;
            int quarters;
            if (ax != 0) { turnAxis = CubeAxis.X; quarters = ax; }
            else if (ay != 0) { turnAxis = CubeAxis.Y; quarters = ay; }
            else { turnAxis = CubeAxis.Z; quarters = az; }

            int layer = picked.Get(turnAxis);
            CubeMove candidate = new CubeMove(turnAxis, layer, layer, quarters);
            if (!candidate.IsValidFor(size)) return false;

            move = candidate;
            return true;
        }

        static float SignedCosine(ScreenVector drag, float dragLength, ScreenVector axisOnScreen)
        {
            float axisLength = axisOnScreen.Length;
            if (axisLength < 1e-4f) return 0f; // axis points at the camera
            return drag.Dot(axisOnScreen) / (dragLength * axisLength);
        }

        static ScreenVector ScreenOf(CubeAxis axis, ScreenVector x, ScreenVector y, ScreenVector z)
        {
            switch (axis)
            {
                case CubeAxis.X: return x;
                case CubeAxis.Y: return y;
                default: return z;
            }
        }

        static void TangentAxes(CubeAxis normal, out CubeAxis first, out CubeAxis second)
        {
            switch (normal)
            {
                case CubeAxis.X:
                    first = CubeAxis.Y; second = CubeAxis.Z;
                    break;
                case CubeAxis.Y:
                    first = CubeAxis.X; second = CubeAxis.Z;
                    break;
                default:
                    first = CubeAxis.X; second = CubeAxis.Y;
                    break;
            }
        }

        static void UnitVector(CubeAxis axis, int sign, out int x, out int y, out int z)
        {
            x = axis == CubeAxis.X ? sign : 0;
            y = axis == CubeAxis.Y ? sign : 0;
            z = axis == CubeAxis.Z ? sign : 0;
        }
    }
}
