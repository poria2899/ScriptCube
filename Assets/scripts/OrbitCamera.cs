using UnityEngine;

/// <summary>
/// Orbit camera rig. It only knows how to move; CubePointerController
/// decides when a drag or scroll should orbit or zoom it.
/// </summary>
public class OrbitCamera : MonoBehaviour
{
    public Transform target;
    public float distance = 5f;

    [Tooltip("Distance change per scroll-wheel notch is 0.1 x this.")]
    public float zoomSpeed = 2f;

    [Tooltip("Degrees of orbit per pixel of drag.")]
    public float orbitDegreesPerPixel = 0.5f;

    [Tooltip("Distance change per pixel of pinch.")]
    public float pinchUnitsPerPixel = 0.01f;

    public float minDistance = 3f;
    public float maxDistance = 10f;

    [Header("Cube size fitting")]
    [Tooltip("Optional. If empty, the first CubeSpawner in the scene is used so the camera backs off for bigger cubes.")]
    public CubeSpawner cubeSpawner;

    // The distances set in the Inspector are for a 3x3 and are scaled for
    // other sizes.
    private const int ReferenceSize = 3;
    private float baseDistance;
    private float baseMinDistance;
    private float baseMaxDistance;

    private float xRotation = 0f;
    private float yRotation = 0f;

    void Awake()
    {
        baseDistance = distance;
        baseMinDistance = minDistance;
        baseMaxDistance = maxDistance;
    }

    void OnEnable()
    {
        if (cubeSpawner == null) cubeSpawner = FindFirstObjectByType<CubeSpawner>();
        if (cubeSpawner != null) cubeSpawner.CubeBuilt += FitToCubeSize;
    }

    void OnDisable()
    {
        if (cubeSpawner != null) cubeSpawner.CubeBuilt -= FitToCubeSize;
    }

    void Start()
    {
        Vector3 angles = transform.eulerAngles;
        xRotation = angles.y;
        yRotation = angles.x;

        if (target == null)
            Debug.LogError("OrbitCamera: Target not assigned!");

        // The cube may already have been built before we subscribed.
        if (cubeSpawner != null) FitToCubeSize(cubeSpawner.Size);
    }

    /// <summary>Scales the zoom range so the whole cube stays in view.</summary>
    public void FitToCubeSize(int size)
    {
        float scale = Mathf.Max(1, size) / (float)ReferenceSize;
        minDistance = baseMinDistance * scale;
        maxDistance = baseMaxDistance * scale;
        distance = Mathf.Clamp(baseDistance * scale, minDistance, maxDistance);
    }

    /// <summary>Orbits by a pointer movement in pixels (right = turn right, up = look down).</summary>
    public void Orbit(float deltaXPixels, float deltaYPixels)
    {
        xRotation += deltaXPixels * orbitDegreesPerPixel;
        yRotation -= deltaYPixels * orbitDegreesPerPixel;
        yRotation = Mathf.Clamp(yRotation, -80f, 80f);
    }

    /// <summary>Zooms by scroll-wheel notches; positive moves closer.</summary>
    public void Zoom(float notches)
    {
        ChangeDistance(-notches * 0.1f * zoomSpeed);
    }

    /// <summary>Zooms by a pinch; positive (fingers spreading) moves closer.</summary>
    public void ZoomByPixels(float pinchDeltaPixels)
    {
        ChangeDistance(-pinchDeltaPixels * pinchUnitsPerPixel);
    }

    void ChangeDistance(float amount)
    {
        // Scaled with the cube so big cubes zoom at a comparable pace.
        float scale = maxDistance / Mathf.Max(0.01f, baseMaxDistance);
        distance = Mathf.Clamp(distance + amount * scale, minDistance, maxDistance);
    }

    void LateUpdate()
    {
        if (target == null) return;

        // Apply rotation and position
        Quaternion rotation =
            Quaternion.Euler(yRotation, xRotation, 0);

        Vector3 position =
            rotation * new Vector3(0, 0, -distance)
            + target.position;

        transform.rotation = rotation;
        transform.position = position;
    }
}
