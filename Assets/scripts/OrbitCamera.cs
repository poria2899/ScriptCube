using UnityEngine;
using UnityEngine.EventSystems;

public class OrbitCamera : MonoBehaviour
{
    public Transform target;
    public float distance = 5f;
    public float zoomSpeed = 2f;
    public float rotationSpeed = 120f;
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

    void LateUpdate()
    {
        if (target == null) return;

        // Ignore mouse input when interacting with UI
        bool pointerOverUI =
            EventSystem.current != null &&
            EventSystem.current.IsPointerOverGameObject();

        if (!pointerOverUI)
        {
            // Mouse drag rotation
            if (Input.GetMouseButton(0))
            {
                xRotation += Input.GetAxis("Mouse X")
                    * rotationSpeed * Time.deltaTime;

                yRotation -= Input.GetAxis("Mouse Y")
                    * rotationSpeed * Time.deltaTime;

                yRotation = Mathf.Clamp(yRotation, -80, 80);
            }

            // Scroll zoom, scaled with the cube so big cubes zoom at a
            // comparable pace.
            float scroll =
                Input.GetAxis("Mouse ScrollWheel") * zoomSpeed
                * (maxDistance / Mathf.Max(0.01f, baseMaxDistance));

            distance -= scroll;
            distance = Mathf.Clamp(
                distance, minDistance, maxDistance);
        }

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
