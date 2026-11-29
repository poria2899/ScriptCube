using System;
using System.Collections.Generic;

namespace ScriptCube.Core
{
    /// <summary>
    /// Parses standard cubing notation into CubeMoves for a given cube size.
    ///
    ///   R L U D F B       outer layer of a face (' = prime, 2 = half turn)
    ///   Rw  or  r         the outer two layers (wide)
    ///   3Rw               the outer three layers
    ///   2R                only the second layer from R
    ///   M E S             middle slice (odd sizes only)
    ///   x y z             whole-cube rotation
    ///   ( ... )n  ( ... )'   repeat / invert a group
    ///
    /// Whitespace and commas separate moves. Anything unrecognised is an
    /// error rather than being silently skipped, so a typo in a lesson never
    /// plays a different algorithm from the one that was written.
    /// </summary>
    public static class MoveNotation
    {
        public const int MaxMoves = 5000;

        public static bool TryParse(string text, int size, out List<CubeMove> moves, out string error)
        {
            moves = new List<CubeMove>();
            error = null;

            if (!CubeLimits.IsValidSize(size))
            {
                error = "Unsupported cube size " + size + " (use " + CubeLimits.MinSize + ".." + CubeLimits.MaxSize + ").";
                return false;
            }

            if (string.IsNullOrWhiteSpace(text)) return true;

            var parser = new Parser(text, size);
            if (!parser.ParseAll(moves))
            {
                error = parser.Error;
                moves.Clear();
                return false;
            }

            return true;
        }

        /// <summary>Throws FormatException on bad input.</summary>
        public static List<CubeMove> Parse(string text, int size)
        {
            List<CubeMove> moves;
            string error;
            if (!TryParse(text, size, out moves, out error))
            {
                throw new FormatException(error);
            }
            return moves;
        }

        /// <summary>The sequence that undoes <paramref name="moves"/>.</summary>
        public static List<CubeMove> Invert(IList<CubeMove> moves)
        {
            var result = new List<CubeMove>(moves.Count);
            for (int i = moves.Count - 1; i >= 0; i--)
            {
                result.Add(moves[i].Inverse());
            }
            return result;
        }

        static bool IsPrime(char c)
        {
            return c == '\'' || c == '’' || c == '‘' || c == '′';
        }

        sealed class Parser
        {
            readonly string s;
            readonly int size;
            int pos;

            public string Error { get; private set; }

            public Parser(string text, int cubeSize)
            {
                s = text;
                size = cubeSize;
            }

            public bool ParseAll(List<CubeMove> output)
            {
                return ParseSequence(output, false);
            }

            bool Fail(string message)
            {
                Error = message;
                return false;
            }

            bool FailAt(int index, string message)
            {
                Error = message + " (at position " + (index + 1) + ")";
                return false;
            }

            bool ParseSequence(List<CubeMove> output, bool inGroup)
            {
                while (true)
                {
                    SkipSeparators();

                    if (pos >= s.Length)
                    {
                        return inGroup ? Fail("Missing closing ')'") : true;
                    }

                    char c = s[pos];
                    if (c == ')')
                    {
                        return inGroup ? true : FailAt(pos, "Unexpected ')'");
                    }

                    bool ok = c == '(' ? ParseGroup(output) : ParseMove(output);
                    if (!ok) return false;
                }
            }

            void SkipSeparators()
            {
                while (pos < s.Length && (char.IsWhiteSpace(s[pos]) || s[pos] == ','))
                {
                    pos++;
                }
            }

            bool ParseGroup(List<CubeMove> output)
            {
                int open = pos;
                pos++; // '('

                var inner = new List<CubeMove>();
                if (!ParseSequence(inner, true)) return false;
                pos++; // ')'

                int repeat = 1;
                if (pos < s.Length && char.IsDigit(s[pos]))
                {
                    if (!ReadNumber(out repeat)) return false;
                    if (repeat < 1) return FailAt(open, "A group must repeat at least once");
                }

                bool invert = false;
                if (pos < s.Length && IsPrime(s[pos]))
                {
                    invert = true;
                    pos++;
                }

                List<CubeMove> block = invert ? Invert(inner) : inner;
                if ((long)block.Count * repeat + output.Count > MaxMoves)
                {
                    return FailAt(open, "Algorithm is too long (limit " + MaxMoves + " moves)");
                }

                for (int i = 0; i < repeat; i++)
                {
                    output.AddRange(block);
                }
                return true;
            }

            bool ReadNumber(out int value)
            {
                value = 0;
                int start = pos;
                while (pos < s.Length && char.IsDigit(s[pos]))
                {
                    value = value * 10 + (s[pos] - '0');
                    pos++;
                    if (pos - start > 4)
                    {
                        return FailAt(start, "Number is too large");
                    }
                }
                return true;
            }

            bool ParseMove(List<CubeMove> output)
            {
                int start = pos;
                int prefix = 0;
                bool hasPrefix = false;

                if (char.IsDigit(s[pos]))
                {
                    if (!ReadNumber(out prefix)) return false;
                    hasPrefix = true;
                    if (prefix < 1) return FailAt(start, "Layer numbers start at 1");
                    if (pos >= s.Length) return FailAt(start, "Expected a move after the number");
                }

                char letter = s[pos];
                int letterPos = pos;
                pos++;

                bool upperFace = "RLUDFB".IndexOf(letter) >= 0;
                bool lowerFace = "rludfb".IndexOf(letter) >= 0;
                bool slice = "MES".IndexOf(letter) >= 0;
                bool rotation = "xyzXYZ".IndexOf(letter) >= 0;

                if (!upperFace && !lowerFace && !slice && !rotation)
                {
                    return FailAt(letterPos, "Unexpected character '" + letter + "'");
                }

                if (hasPrefix && (slice || rotation))
                {
                    return FailAt(start, "A layer number can only be used with face moves");
                }

                bool wide = lowerFace;
                if (upperFace && pos < s.Length && s[pos] == 'w')
                {
                    wide = true;
                    pos++;
                }

                int magnitude = 1;
                bool prime = false;
                bool sawTwo = false;
                while (pos < s.Length)
                {
                    if (s[pos] == '2' && !sawTwo)
                    {
                        sawTwo = true;
                        magnitude = 2;
                        pos++;
                    }
                    else if (IsPrime(s[pos]) && !prime)
                    {
                        prime = true;
                        pos++;
                    }
                    else
                    {
                        break;
                    }
                }

                int turns = prime ? -magnitude : magnitude;

                CubeMove move;
                if (slice)
                {
                    if (!CubeMoves.SupportsSlices(size))
                    {
                        return FailAt(letterPos, "Slice moves M, E and S need an odd cube size; on a "
                            + size + "x" + size + " cube use inner layers such as 2R");
                    }
                    CubeAxis axis = letter == 'M' ? CubeAxis.X : letter == 'E' ? CubeAxis.Y : CubeAxis.Z;
                    move = CubeMoves.Slice(axis, size, turns);
                }
                else if (rotation)
                {
                    CubeAxis axis = char.ToLowerInvariant(letter) == 'x' ? CubeAxis.X
                        : char.ToLowerInvariant(letter) == 'y' ? CubeAxis.Y : CubeAxis.Z;
                    move = CubeMoves.Rotation(axis, size, turns);
                }
                else
                {
                    CubeFace face = ToFace(char.ToUpperInvariant(letter));
                    int depth = 1;
                    int width = 1;

                    if (wide)
                    {
                        width = hasPrefix ? prefix : 2;
                    }
                    else if (hasPrefix)
                    {
                        depth = prefix;
                    }

                    if (depth + width - 1 > size)
                    {
                        return FailAt(start, "Layer " + (depth + width - 1) + " does not exist on a "
                            + size + "x" + size + " cube");
                    }

                    move = CubeMoves.Face(face, size, depth, width, turns);
                }

                if (output.Count >= MaxMoves)
                {
                    return FailAt(start, "Algorithm is too long (limit " + MaxMoves + " moves)");
                }

                output.Add(move);
                return true;
            }

            static CubeFace ToFace(char upper)
            {
                switch (upper)
                {
                    case 'R': return CubeFace.R;
                    case 'L': return CubeFace.L;
                    case 'U': return CubeFace.U;
                    case 'D': return CubeFace.D;
                    case 'F': return CubeFace.F;
                    default: return CubeFace.B;
                }
            }
        }
    }
}
