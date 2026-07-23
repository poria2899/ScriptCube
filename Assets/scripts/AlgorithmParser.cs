using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>
/// Lightweight parser for standard cubing notation:
/// Supports: R L U D F B  (with ' and 2)
///          lowercase r u l d f b => wide moves
///          M E S (slices)
///          x y z (whole cube)
/// Returns a list of ParsedMove objects.
/// </summary>
public static class AlgorithmParser
{
    public enum MoveType { Face, Wide, Slice, Whole }

    public struct ParsedMove
    {
        public MoveType type;
        public Vector3 axis;   // Vector3.right/up/forward
        public int layer;      // -1, 0, +1 (for faces/slices)
        public int dir;        // +1 clockwise (from +axis), -1 counter
        public int count;      // 1 or 2 (F2)
        public override string ToString()
        {
            return $"[{type}] axis={axis} layer={layer} dir={dir} count={count}";
        }
    }

    // Token regex: letter optionally followed by ' or 2
    static readonly Regex tokenRx = new Regex(@"([RUFLBDSMExyzruw])('?|2)?", RegexOptions.IgnoreCase);

    public static List<ParsedMove> Parse(string algo)
    {
        var outList = new List<ParsedMove>();
        if (string.IsNullOrWhiteSpace(algo)) return outList;

        // normalize
        algo = algo.Replace(",", " ").Trim();

        var matches = tokenRx.Matches(algo);
        foreach (Match m in matches)
        {
            if (!m.Success) continue;
            string letter = m.Groups[1].Value;      // e.g. "R" or "r"
            string suffix = m.Groups[2].Value;      // "'" or "2" or ""

            bool isPrime = suffix == "'";
            int count = (suffix == "2") ? 2 : 1;
            int dir = isPrime ? -1 : +1;

            char c = letter[0];

            ParsedMove pm = new ParsedMove { axis = Vector3.zero, layer = 0, dir = dir, count = count, type = MoveType.Face };

            switch (char.ToUpper(c))
            {
                case 'R':
                    pm.axis = Vector3.right;
                    pm.layer = +1;
                    pm.type = char.IsLower(c) ? MoveType.Wide : MoveType.Face;
                    break;
                case 'L':
                    pm.axis = Vector3.right;
                    pm.layer = -1;
                    pm.type = char.IsLower(c) ? MoveType.Wide : MoveType.Face;
                    break;
                case 'U':
                    pm.axis = Vector3.up;
                    pm.layer = +1;
                    pm.type = char.IsLower(c) ? MoveType.Wide : MoveType.Face;
                    break;
                case 'D':
                    pm.axis = Vector3.up;
                    pm.layer = -1;
                    pm.type = char.IsLower(c) ? MoveType.Wide : MoveType.Face;
                    break;
                case 'F':
                    pm.axis = Vector3.forward;
                    pm.layer = -1;
                    pm.type = char.IsLower(c) ? MoveType.Wide : MoveType.Face;
                    break;
                case 'B':
                    pm.axis = Vector3.forward;
                    pm.layer = +1;
                    pm.type = char.IsLower(c) ? MoveType.Wide : MoveType.Face;
                    break;

                case 'M':
                    pm.type = MoveType.Slice;
                    pm.axis = Vector3.right;
                    pm.layer = 0;
                    break;
                case 'E':
                    pm.type = MoveType.Slice;
                    pm.axis = Vector3.up;
                    pm.layer = 0;
                    break;
                case 'S':
                    pm.type = MoveType.Slice;
                    pm.axis = Vector3.forward;
                    pm.layer = 0;
                    break;

                case 'X':
                case 'x':
                    pm.type = MoveType.Whole; pm.axis = Vector3.right; pm.layer = 0; break;
                case 'Y':
                case 'y':
                    pm.type = MoveType.Whole; pm.axis = Vector3.up; pm.layer = 0; break;
                case 'Z':
                case 'z':
                    pm.type = MoveType.Whole; pm.axis = Vector3.forward; pm.layer = 0; break;

                default:
                    continue;
            }
            // Fix notation vs Unity handedness
            if (char.ToUpper(c) == 'F' || char.ToUpper(c) == 'D')
            {
                pm.dir = -pm.dir;
            }


            // add once; count will be expanded by the player
            outList.Add(pm);
        }

        return outList;
    }
}
