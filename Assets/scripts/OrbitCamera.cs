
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

    private float xRotation = 0f;
    private float yRotation = 0f;

    void Start()
    {
        Vector3 angles = transform.eulerAngles;
        xRotation = angles.y;
        yRotation = angles.x;

        if (target == null)
            Debug.LogError("OrbitCamera: Target not assigned!");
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

            // Scroll zoom
            float scroll =
                Input.GetAxis("Mouse ScrollWheel") * zoomSpeed;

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
