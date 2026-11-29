using System;

namespace ScriptCube.Core
{
    /// <summary>
    /// One turn of a contiguous block of layers around a single axis.
    ///
    /// Layers are indexed 0..size-1 along the POSITIVE direction of the axis,
    /// so index 0 is the L/D/F side and index size-1 is the R/U/B side. A move
    /// stores indices rather than face names so the same type describes R on a
    /// 3x3, 3Rw on a 6x6, a middle slice, or a whole-cube rotation.
    ///
    /// Quarters is the rotation in quarter turns about the +axis using
    /// Unity's sign convention: positive is clockwise when looking at the cube
    /// from the +axis side. Magnitude is 1 (quarter turn) or 2 (half turn).
    /// </summary>
    public readonly struct CubeMove : IEquatable<CubeMove>
    {
        public CubeAxis Axis { get; }
        public int FirstLayer { get; }
        public int LastLayer { get; }
        public int Quarters { get; }

        public CubeMove(CubeAxis axis, int firstLayer, int lastLayer, int quarters)
        {
            Axis = axis;
            FirstLayer = firstLayer;
            LastLayer = lastLayer;
            Quarters = quarters;
        }

        public int LayerCount => LastLayer - FirstLayer + 1;

        public float Degrees => 90f * Quarters;

        public bool Contains(int layerIndex)
        {
            return layerIndex >= FirstLayer && layerIndex <= LastLayer;
        }

        public bool IsValidFor(int size)
        {
            return CubeLimits.IsValidSize(size)
                && FirstLayer >= 0
                && LastLayer < size
                && FirstLayer <= LastLayer
                && Quarters != 0
                && Math.Abs(Quarters) <= 2;
        }

        public CubeMove Inverse()
        {
            return new CubeMove(Axis, FirstLayer, LastLayer, -Quarters);
        }

        public bool Equals(CubeMove other)
        {
            return Axis == other.Axis
                && FirstLayer == other.FirstLayer
                && LastLayer == other.LastLayer
                && Quarters == other.Quarters;
        }

        public override bool Equals(object obj)
        {
            return obj is CubeMove other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = (int)Axis;
                hash = hash * 31 + FirstLayer;
                hash = hash * 31 + LastLayer;
                hash = hash * 31 + Quarters;
                return hash;
            }
        }

        public override string ToString()
        {
            return Axis + "[" + FirstLayer + ".." + LastLayer + "] x" + Quarters;
        }
    }
}
