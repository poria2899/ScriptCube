using ScriptCube.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

/// <summary>
/// Mouse and touch control. One component decides what a drag means:
///
///   press on the cube, then drag   turn the layer under the pointer
///   press on empty space, drag     orbit the camera
///   right mouse button, drag       orbit the camera
///   scroll wheel / two-finger pinch   zoom
///
/// Presses that start on UI are ignored. A press on the cube while a turn is
/// still animating is ignored too, because the cube is not in a clean,
/// axis-aligned state to pick from.
///
/// Which layer turns which way is decided by Core.DragTurnResolver; this
/// class only turns pointer events into its inputs.
/// </summary>
[DisallowMultipleComponent]
public class CubePointerController : MonoBehaviour
{
    [Header("References (found automatically if left empty)")]
    public Camera cam;
    public CubeManager cubeManager;
    public OrbitCamera orbitCamera;

    [Header("Behaviour")]
    [Tooltip("When off, dragging the cube orbits the camera instead of turning layers.")]
    public bool turnsEnabled = true;

    [Tooltip("How far a drag must travel before it turns a layer, as a fraction of the shorter screen side.")]
    [Range(0.005f, 0.1f)]
    public float dragThresholdFraction = 0.02f;

    [Tooltip("Lower bound for the drag distance in pixels, so tiny screens still need a deliberate drag.")]
    public float minDragPixels = 14f;

    public float maxPickDistance = 100f;

    private enum Gesture
    {
        None,        // nothing pressed
        Blocked,     // pressed on UI, mid-turn, or part of a pinch: ignore until release
        Orbit,       // dragging empty space
        PendingTurn, // grabbed the cube, waiting for a clear direction
        TurnIssued   // turn queued; ignore the rest of this drag
    }

    private struct PointerFrame
    {
        public bool pressed;
        public bool began;
        public Vector2 position;
        public Vector2 delta;
        public bool isTouch;
        public int touchId;
    }

    private struct Pick
    {
        public CubeCoord coord;
        public CubeAxis normalAxis;
        public int normalSign;
        public ScreenVector screenX;
        public ScreenVector screenY;
        public ScreenVector screenZ;
    }

    private Gesture gesture = Gesture.None;
    private Pick pick;
    private Vector2 pressPosition;

    private bool pinching;
    private float lastPinchDistance;
    private bool rightOrbitAllowed;

    void Awake()
    {
        if (cam == null) cam = GetComponent<Camera>();
        if (cam == null) cam = Camera.main;
        if (orbitCamera == null) orbitCamera = GetComponent<OrbitCamera>();
        if (cubeManager == null) cubeManager = FindFirstObjectByType<CubeManager>();
    }

    void OnDisable()
    {
        gesture = Gesture.None;
        pinching = false;
    }

    void Update()
    {
        HandleScroll();
        if (HandlePinch()) return;
        HandleRightButtonOrbit();
        HandlePrimaryPointer();
    }

    // ================= CAMERA-ONLY INPUT =================

    void HandleScroll()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null || orbitCamera == null) return;

        float scroll = mouse.scroll.ReadValue().y;
        if (Mathf.Approximately(scroll, 0f)) return;
        if (IsPointerOverUI(false, 0)) return;

        // Platforms report a notch as 1 or as 120; treat both as one notch.
        if (Mathf.Abs(scroll) > 10f) scroll /= 120f;
        orbitCamera.Zoom(scroll);
    }

    void HandleRightButtonOrbit()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null || orbitCamera == null) return;

        if (mouse.rightButton.wasPressedThisFrame)
        {
            rightOrbitAllowed = !IsPointerOverUI(false, 0);
        }

        if (mouse.rightButton.isPressed && rightOrbitAllowed)
        {
            Vector2 delta = mouse.delta.ReadValue();
            orbitCamera.Orbit(delta.x, delta.y);
        }
    }

    /// <summary>Two-finger pinch zoom. Returns true while a pinch is in progress.</summary>
    bool HandlePinch()
    {
        Touchscreen screen = Touchscreen.current;
        if (screen == null)
        {
            pinching = false;
            return false;
        }

        int active = 0;
        Vector2 first = default;
        Vector2 second = default;
        foreach (TouchControl touch in screen.touches)
        {
            if (!touch.isInProgress) continue;
            if (active == 0) first = touch.position.ReadValue();
            else if (active == 1) second = touch.position.ReadValue();
            active++;
        }

        if (active >= 2)
        {
            float distance = Vector2.Distance(first, second);
            if (pinching && orbitCamera != null)
            {
                orbitCamera.ZoomByPixels(distance - lastPinchDistance);
            }
            lastPinchDistance = distance;
            pinching = true;
            gesture = Gesture.Blocked; // lifting one finger must not start an orbit or turn
            return true;
        }

        pinching = false;
        return false;
    }

    // ================= PRIMARY POINTER (LEFT MOUSE / ONE FINGER) =================

    void HandlePrimaryPointer()
    {
        PointerFrame frame;
        if (!TryReadPrimaryPointer(out frame)) return;

        if (frame.began) BeginGesture(frame);

        if (frame.pressed && !frame.began)
        {
            switch (gesture)
            {
                case Gesture.Orbit:
                    if (orbitCamera != null) orbitCamera.Orbit(frame.delta.x, frame.delta.y);
                    break;
                case Gesture.PendingTurn:
                    UpdatePendingTurn(frame.position);
                    break;
            }
        }

        if (!frame.pressed) gesture = Gesture.None;
    }

    static bool TryReadPrimaryPointer(out PointerFrame frame)
    {
        frame = default;

        Touchscreen screen = Touchscreen.current;
        if (screen != null)
        {
            TouchControl touch = screen.primaryTouch;
            bool pressed = touch.press.isPressed;
            if (pressed || touch.press.wasReleasedThisFrame)
            {
                frame.pressed = pressed;
                frame.began = touch.press.wasPressedThisFrame;
                frame.position = touch.position.ReadValue();
                frame.delta = touch.delta.ReadValue();
                frame.isTouch = true;
                frame.touchId = touch.touchId.ReadValue();
                return true;
            }
        }

        Mouse mouse = Mouse.current;
        if (mouse != null)
        {
            frame.pressed = mouse.leftButton.isPressed;
            frame.began = mouse.leftButton.wasPressedThisFrame;
            frame.position = mouse.position.ReadValue();
            frame.delta = mouse.delta.ReadValue();
            return true;
        }

        return false;
    }

    void BeginGesture(PointerFrame frame)
    {
        if (IsPointerOverUI(frame.isTouch, frame.touchId))
        {
            gesture = Gesture.Blocked;
            return;
        }

        bool canTurn = turnsEnabled && cubeManager != null && cam != null;
        RaycastHit hit;
        Cubelet cubelet;
        if (canTurn && RaycastCubelet(frame.position, out hit, out cubelet))
        {
            if (cubeManager.IsBusy || !BuildPick(hit, cubelet, out pick))
            {
                gesture = Gesture.Blocked;
                return;
            }

            pressPosition = frame.position;
            gesture = Gesture.PendingTurn;
            return;
        }

        gesture = orbitCamera != null ? Gesture.Orbit : Gesture.None;
    }

    void UpdatePendingTurn(Vector2 position)
    {
        Vector2 drag = position - pressPosition;
        float threshold = Mathf.Max(minDragPixels, dragThresholdFraction * Mathf.Min(Screen.width, Screen.height));
        if (drag.magnitude < threshold) return;

        CubeMove move;
        bool resolved = DragTurnResolver.TryResolve(
            cubeManager.Size, pick.coord, pick.normalAxis, pick.normalSign,
            pick.screenX, pick.screenY, pick.screenZ,
            new ScreenVector(drag.x, drag.y), out move);

        // Not clear yet (too diagonal): keep waiting as the drag grows.
        if (!resolved) return;

        cubeManager.Enqueue(move);
        gesture = Gesture.TurnIssued;
    }

    // ================= PICKING =================

    bool RaycastCubelet(Vector2 screenPosition, out RaycastHit hit, out Cubelet cubelet)
    {
        cubelet = null;
        Ray ray = cam.ScreenPointToRay(screenPosition);
        if (!Physics.Raycast(ray, out hit, maxPickDistance)) return false;

        cubelet = hit.collider.GetComponentInParent<Cubelet>();
        return cubelet != null;
    }

    bool BuildPick(RaycastHit hit, Cubelet cubelet, out Pick result)
    {
        result = default;

        Transform root = cubeManager.rubikRoot;
        if (root == null) return false;

        // Which face of the cube was hit, in the cube's own axes.
        Vector3 normal = root.InverseTransformDirection(hit.normal);
        float ax = Mathf.Abs(normal.x);
        float ay = Mathf.Abs(normal.y);
        float az = Mathf.Abs(normal.z);

        CubeAxis axis;
        float dominant;
        float signed;
        if (ax >= ay && ax >= az) { axis = CubeAxis.X; dominant = ax; signed = normal.x; }
        else if (ay >= az) { axis = CubeAxis.Y; dominant = ay; signed = normal.y; }
        else { axis = CubeAxis.Z; dominant = az; signed = normal.z; }

        // Only accept clean, face-on hits.
        if (dominant < 0.9f) return false;
        int sign = signed >= 0f ? 1 : -1;

        // The grabbed cubelet must really sit on that outside face.
        CubeCoord coord = cubelet.coord.ToCubeCoord();
        int outerLayer = sign > 0 ? cubeManager.Size - 1 : 0;
        if (coord.Get(axis) != outerLayer) return false;

        result.coord = coord;
        result.normalAxis = axis;
        result.normalSign = sign;

        // Where each cube axis points on screen at the grabbed point.
        Vector3 origin = cam.WorldToScreenPoint(hit.point);
        result.screenX = ScreenDirection(root, Vector3.right, hit.point, origin);
        result.screenY = ScreenDirection(root, Vector3.up, hit.point, origin);
        result.screenZ = ScreenDirection(root, Vector3.forward, hit.point, origin);
        return true;
    }

    ScreenVector ScreenDirection(Transform root, Vector3 localAxis, Vector3 worldPoint, Vector3 originOnScreen)
    {
        Vector3 worldDirection = root.TransformDirection(localAxis).normalized;
        Vector3 shifted = cam.WorldToScreenPoint(worldPoint + worldDirection * 0.5f);
        return new ScreenVector(shifted.x - originOnScreen.x, shifted.y - originOnScreen.y);
    }

    // ================= UI =================

    static bool IsPointerOverUI(bool isTouch, int touchId)
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null) return false;
        return isTouch
            ? eventSystem.IsPointerOverGameObject(touchId)
            : eventSystem.IsPointerOverGameObject();
    }
}
