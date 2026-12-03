using System;
using System.Collections.Generic;

namespace ScriptCube.Core
{
    /// <summary>
    /// The colour of every sticker on a cube of size N (6 * N * N stickers),
    /// updated with the same integer rotation maths as <see cref="CubeRotation"/>
    /// so it can never disagree with the cubelet model or the visible cube.
    ///
    /// A colour is named after the face it starts on (CubeFace.U is the colour
    /// that starts on the U face). A face is solved when all of its stickers
    /// share one colour, so whole-cube rotations keep a solved cube solved.
    ///
    /// Sticker grid: row 0 is the top row and column 0 the left column of the
    /// face as drawn in a standard cross-shaped net.
    /// </summary>
    public sealed class CubeState : IEquatable<CubeState>
    {
        // Outward normals, indexed by normal id.
        static readonly int[][] Normals =
        {
            new[] {  1, 0, 0 }, new[] { -1, 0, 0 },
            new[] { 0,  1, 0 }, new[] { 0, -1, 0 },
            new[] { 0, 0,  1 }, new[] { 0, 0, -1 }
        };

        const int NormalPosX = 0, NormalNegX = 1, NormalPosY = 2, NormalNegY = 3, NormalPosZ = 4, NormalNegZ = 5;

        /// <summary>Slot layout for one cube size, built once and shared.</summary>
        sealed class Layout
        {
            public readonly int Size;
            public readonly int[] CellX, CellY, CellZ, NormalId;
            readonly int[] slotLookup;

            public Layout(int size)
            {
                Size = size;
                int count = 6 * size * size;
                CellX = new int[count];
                CellY = new int[count];
                CellZ = new int[count];
                NormalId = new int[count];
                slotLookup = new int[size * size * size * 6];
                for (int i = 0; i < slotLookup.Length; i++) slotLookup[i] = -1;

                int n = size - 1;
                foreach (CubeFace face in Enum.GetValues(typeof(CubeFace)))
                for (int row = 0; row < size; row++)
                for (int col = 0; col < size; col++)
                {
                    int slot = SlotIndex(size, face, row, col);
                    int x, y, z, normal;
                    switch (face)
                    {
                        case CubeFace.U: x = col;     y = n;       z = n - row; normal = NormalPosY; break;
                        case CubeFace.D: x = col;     y = 0;       z = row;     normal = NormalNegY; break;
                        case CubeFace.F: x = col;     y = n - row; z = 0;       normal = NormalNegZ; break;
                        case CubeFace.B: x = n - col; y = n - row; z = n;       normal = NormalPosZ; break;
                        case CubeFace.R: x = n;       y = n - row; z = col;     normal = NormalPosX; break;
                        default:         x = 0;       y = n - row; z = n - col; normal = NormalNegX; break;
                    }
                    CellX[slot] = x; CellY[slot] = y; CellZ[slot] = z; NormalId[slot] = normal;
                    slotLookup[LookupIndex(x, y, z, normal)] = slot;
                }
            }

            int LookupIndex(int x, int y, int z, int normal)
            {
                return ((x * Size + y) * Size + z) * 6 + normal;
            }

            public int SlotAt(int x, int y, int z, int normal)
            {
                return slotLookup[LookupIndex(x, y, z, normal)];
            }
        }

        static readonly Layout[] Layouts = new Layout[CubeLimits.MaxSize + 1];
        static readonly object LayoutLock = new object();

        static Layout LayoutFor(int size)
        {
            lock (LayoutLock)
            {
                return Layouts[size] ?? (Layouts[size] = new Layout(size));
            }
        }

        static int SlotIndex(int size, CubeFace face, int row, int col)
        {
            return (int)face * size * size + row * size + col;
        }

        static int NormalIdOf(int x, int y, int z)
        {
            for (int i = 0; i < Normals.Length; i++)
            {
                if (Normals[i][0] == x && Normals[i][1] == y && Normals[i][2] == z) return i;
            }
            throw new InvalidOperationException("Rotated normal is not an axis direction.");
        }

        readonly Layout layout;
        CubeFace[] stickers;
        CubeFace[] scratch;

        public CubeState(int size)
        {
            if (!CubeLimits.IsValidSize(size))
            {
                throw new ArgumentOutOfRangeException(nameof(size), size,
                    "Cube size must be " + CubeLimits.MinSize + ".." + CubeLimits.MaxSize + ".");
            }
            layout = LayoutFor(size);
            stickers = new CubeFace[6 * size * size];
            scratch = new CubeFace[stickers.Length];
            Reset();
        }

        public int Size => layout.Size;

        public CubeFace StickerAt(CubeFace face, int row, int col)
        {
            if (row < 0 || row >= Size) throw new ArgumentOutOfRangeException(nameof(row));
            if (col < 0 || col >= Size) throw new ArgumentOutOfRangeException(nameof(col));
            return stickers[SlotIndex(Size, face, row, col)];
        }

        public void Apply(CubeMove move)
        {
            if (!move.IsValidFor(Size))
            {
                throw new ArgumentException("Move is not valid for a " + Size + "x" + Size + " cube.", nameof(move));
            }

            int size = Size;
            int[] cellAlongAxis = move.Axis == CubeAxis.X ? layout.CellX
                                : move.Axis == CubeAxis.Y ? layout.CellY
                                : layout.CellZ;

            for (int slot = 0; slot < stickers.Length; slot++)
            {
                if (!move.Contains(cellAlongAxis[slot]))
                {
                    scratch[slot] = stickers[slot];
                    continue;
                }

                // Doubled centred coordinates keep even sizes on integers.
                int x = 2 * layout.CellX[slot] - (size - 1);
                int y = 2 * layout.CellY[slot] - (size - 1);
                int z = 2 * layout.CellZ[slot] - (size - 1);
                int[] normal = Normals[layout.NormalId[slot]];
                int nx = normal[0], ny = normal[1], nz = normal[2];

                CubeRotation.RotateVector(ref x, ref y, ref z, move.Axis, move.Quarters);
                CubeRotation.RotateVector(ref nx, ref ny, ref nz, move.Axis, move.Quarters);

                int destination = layout.SlotAt(
                    (x + size - 1) / 2, (y + size - 1) / 2, (z + size - 1) / 2, NormalIdOf(nx, ny, nz));
                scratch[destination] = stickers[slot];
            }

            CubeFace[] swap = stickers;
            stickers = scratch;
            scratch = swap;
        }

        public void Apply(IEnumerable<CubeMove> moves)
        {
            foreach (CubeMove move in moves) Apply(move);
        }

        public bool IsSolved
        {
            get
            {
                int perFace = Size * Size;
                for (int face = 0; face < 6; face++)
                {
                    int start = face * perFace;
                    CubeFace colour = stickers[start];
                    for (int i = 1; i < perFace; i++)
                    {
                        if (stickers[start + i] != colour) return false;
                    }
                }
                return true;
            }
        }

        public CubeState Clone()
        {
            var copy = new CubeState(Size);
            Array.Copy(stickers, copy.stickers, stickers.Length);
            return copy;
        }

        public void Reset()
        {
            int perFace = Size * Size;
            for (int face = 0; face < 6; face++)
            {
                for (int i = 0; i < perFace; i++) stickers[face * perFace + i] = (CubeFace)face;
            }
        }

        public bool Equals(CubeState other)
        {
            if (ReferenceEquals(other, null) || other.Size != Size) return false;
            for (int i = 0; i < stickers.Length; i++)
            {
                if (stickers[i] != other.stickers[i]) return false;
            }
            return true;
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as CubeState);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = Size;
                for (int i = 0; i < stickers.Length; i++) hash = hash * 31 + (int)stickers[i];
                return hash;
            }
        }
    }
}
