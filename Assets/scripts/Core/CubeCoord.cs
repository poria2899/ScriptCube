using System;

namespace ScriptCube.Core
{
    /// <summary>
    /// Integer position of a cubelet. Each component is a layer index in
    /// 0..size-1 (see CubeLayout). Kept engine-free so the core logic can be
    /// unit tested without Unity types.
    /// </summary>
    public readonly struct CubeCoord : IEquatable<CubeCoord>
    {
        public int X { get; }
        public int Y { get; }
        public int Z { get; }

        public CubeCoord(int x, int y, int z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public int Get(CubeAxis axis)
        {
            switch (axis)
            {
                case CubeAxis.X: return X;
                case CubeAxis.Y: return Y;
                default: return Z;
            }
        }

        public bool Equals(CubeCoord other)
        {
            return X == other.X && Y == other.Y && Z == other.Z;
        }

        public override bool Equals(object obj)
        {
            return obj is CubeCoord other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (X * 397 ^ Y) * 397 ^ Z;
            }
        }

        public override string ToString()
        {
            return "(" + X + ", " + Y + ", " + Z + ")";
        }
    }
}
