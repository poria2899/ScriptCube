using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// One small cube. Holds its logical coordinate (layer indices 0..size-1 on
/// each axis) and paints the stickers that sit on the outside of the cube.
/// </summary>
public class Cubelet : MonoBehaviour
{
    // Layer indices, not world positions. See ScriptCube.Core.CubeLayout.
    public Vector3Int coord;

    // Order: +X, -X, +Y, -Y, +Z, -Z
    public Transform[] faceStickers = new Transform[6];

    [Header("Materials")]
    public Material stickerMaterial;
    public Material baseMaterial;

    [Header("Sticker Settings")]
    [Range(0.7f, 0.98f)]
    public float stickerSize = 0.9f;

    [Range(0.45f, 0.6f)]
    public float stickerOffset = 0.51f;

    private Vector3 initialPosition;
    private Quaternion initialRotation;
    private Vector3Int initialCoord;

    // Standard colour scheme: white up, green front, red right. The front
    // face (F) is the -Z side and the back (B) is +Z, so green is -Z. Getting
    // this wrong produces a mirror-image cube that can never be solved.
    private static readonly Color White = Color.white;
    private static readonly Color Yellow = Color.yellow;
    private static readonly Color Red = new Color(0.9f, 0.1f, 0.1f);
    private static readonly Color Orange = new Color(1f, 0.5f, 0f);
    private static readonly Color Green = new Color(0f, 0.8f, 0.1f);
    private static readonly Color Blue = new Color(0f, 0.3f, 1f);

    // One shared material per colour instead of one instance per sticker. A
    // 9x9x9 cube would otherwise create thousands of materials, break
    // batching, and leak them when the cube is rebuilt.
    private static readonly Dictionary<Material, Dictionary<Color, Material>> stickerMaterials =
        new Dictionary<Material, Dictionary<Color, Material>>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStaticCache()
    {
        stickerMaterials.Clear();
    }

    // =====================================================
    // INIT - CALLED ONLY ON SPAWN
    // =====================================================
    public void Init(Vector3Int cubeCoord, int cubeSize)
    {
        coord = cubeCoord;
        initialCoord = cubeCoord;
        initialPosition = transform.localPosition;
        initialRotation = transform.localRotation;

        AssignBaseMaterial();
        FixStickerOrientation();
        AssignStickers(cubeSize);
    }

    // =====================================================
    // BASE PLASTIC MATERIAL
    // =====================================================
    void AssignBaseMaterial()
    {
        if (!baseMaterial) return;

        var r = GetComponent<MeshRenderer>();
        if (r) r.sharedMaterial = baseMaterial;
    }

    // =====================================================
    // FORCE STICKERS TO FACE OUTWARD
    // =====================================================
    void FixStickerOrientation()
    {
        SetSticker(0, Vector3.right * stickerOffset, Quaternion.Euler(0, -90, 0)); // +X
        SetSticker(1, Vector3.left * stickerOffset, Quaternion.Euler(0, 90, 0));  // -X
        SetSticker(2, Vector3.up * stickerOffset, Quaternion.Euler(90, 0, 0));    // +Y
        SetSticker(3, Vector3.down * stickerOffset, Quaternion.Euler(-90, 0, 0)); // -Y
        SetSticker(4, Vector3.forward * stickerOffset, Quaternion.Euler(0, 180, 0)); // +Z
        SetSticker(5, Vector3.back * stickerOffset, Quaternion.identity);         // -Z
    }

    void SetSticker(int index, Vector3 pos, Quaternion rot)
    {
        if (faceStickers[index] == null) return;

        faceStickers[index].localPosition = pos;
        faceStickers[index].localRotation = rot;
        faceStickers[index].localScale = Vector3.one * stickerSize;
    }

    // =====================================================
    // SOLVED COLOURS (ONCE). Stickers facing the inside of the cube are
    // switched off: they can never be seen and cost a renderer each.
    // =====================================================
    void AssignStickers(int size)
    {
        if (stickerMaterial == null)
        {
            Debug.LogError("Sticker material NOT assigned!");
            return;
        }

        int max = size - 1;
        SetFace(0, coord.x == max, Red);     // +X = R
        SetFace(1, coord.x == 0, Orange);    // -X = L
        SetFace(2, coord.y == max, White);   // +Y = U
        SetFace(3, coord.y == 0, Yellow);    // -Y = D
        SetFace(4, coord.z == max, Blue);    // +Z = B
        SetFace(5, coord.z == 0, Green);     // -Z = F
    }

    void SetFace(int index, bool exposed, Color color)
    {
        Transform sticker = faceStickers[index];
        if (sticker == null) return;

        sticker.gameObject.SetActive(exposed);
        if (!exposed) return;

        var r = sticker.GetComponent<MeshRenderer>();
        if (r) r.sharedMaterial = GetStickerMaterial(color);
    }

    Material GetStickerMaterial(Color color)
    {
        if (!stickerMaterials.TryGetValue(stickerMaterial, out Dictionary<Color, Material> byColor))
        {
            byColor = new Dictionary<Color, Material>();
            stickerMaterials[stickerMaterial] = byColor;
        }

        // A destroyed material compares equal to null in Unity.
        if (!byColor.TryGetValue(color, out Material material) || material == null)
        {
            material = new Material(stickerMaterial) { color = color };
            byColor[color] = material;
        }
        return material;
    }

    // =====================================================
    // LOGICAL COORD UPDATE (NO COLOR CHANGES)
    // =====================================================
    public void SetCoord(Vector3Int newCoord)
    {
        coord = newCoord;
    }

    public void ResetToInitial()
    {
        transform.localPosition = initialPosition;
        transform.localRotation = initialRotation;
        coord = initialCoord;
    }
}
