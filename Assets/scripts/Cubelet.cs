using UnityEngine;

public class Cubelet : MonoBehaviour
{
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

    // Rubik’s Cube colors
    private static readonly Color White = Color.white;
    private static readonly Color Yellow = Color.yellow;
    private static readonly Color Red = new Color(0.9f, 0.1f, 0.1f);
    private static readonly Color Orange = new Color(1f, 0.5f, 0f);
    private static readonly Color Green = new Color(0f, 0.8f, 0.1f);
    private static readonly Color Blue = new Color(0f, 0.3f, 1f);
    private static readonly Color Base = new Color(0.05f, 0.05f, 0.05f);

    // =====================================================
    // INIT — CALLED ONLY ON SPAWN
    // =====================================================
    public void Init(Vector3Int cubeCoord)
    {
        coord = cubeCoord;
        initialPosition = transform.localPosition;
        initialRotation = transform.localRotation;

        AssignBaseMaterial();
        FixStickerOrientation();
        AssignStickerMaterials();
        AssignInitialColors();   // ONLY ONCE
    }

    // =====================================================
    // BASE PLASTIC MATERIAL
    // =====================================================
    void AssignBaseMaterial()
    {
        if (!baseMaterial) return;

        var r = GetComponent<MeshRenderer>();
        if (r) r.material = baseMaterial;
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
    // EACH STICKER GETS ITS OWN MATERIAL INSTANCE
    // =====================================================
    void AssignStickerMaterials()
    {
        if (stickerMaterial == null)
        {
            Debug.LogError("Sticker material NOT assigned!");
            return;
        }

        for (int i = 0; i < 6; i++)
        {
            if (faceStickers[i] == null) continue;

            var r = faceStickers[i].GetComponent<MeshRenderer>();
            r.material = new Material(stickerMaterial);
        }
    }

    // =====================================================
    // ASSIGN SOLVED COLORS (ONCE)
    // =====================================================
    void AssignInitialColors()
    {
        SetFaceColor(0, coord.x == 1 ? Red : Base);
        SetFaceColor(1, coord.x == -1 ? Orange : Base);
        SetFaceColor(2, coord.y == 1 ? White : Base);
        SetFaceColor(3, coord.y == -1 ? Yellow : Base);
        SetFaceColor(4, coord.z == 1 ? Green : Base);
        SetFaceColor(5, coord.z == -1 ? Blue : Base);
    }

    void SetFaceColor(int index, Color c)
    {
        if (faceStickers[index] == null) return;

        faceStickers[index]
            .GetComponent<MeshRenderer>()
            .material.color = c;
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
    }
}
