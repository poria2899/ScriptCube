using ScriptCube.Core;
using UnityEngine;

/// <summary>
/// Bridges the engine-free Core types and Unity's types.
/// </summary>
public static class CubeCoordExtensions
{
    public static CubeCoord ToCubeCoord(this Vector3Int v)
    {
        return new CubeCoord(v.x, v.y, v.z);
    }

    public static Vector3Int ToVector3Int(this CubeCoord c)
    {
        return new Vector3Int(c.X, c.Y, c.Z);
    }

    public static Vector3 ToUnityAxis(this CubeAxis axis)
    {
        switch (axis)
        {
            case CubeAxis.X: return Vector3.right;
            case CubeAxis.Y: return Vector3.up;
            default: return Vector3.forward;
        }
    }
}
