using UnityEngine;

public class MenuController : MonoBehaviour
{
    public GameObject menuPanel;

    [Header("Systems")]
    public InputHandler inputHandler;
    public AlgorithmPlayer algorithmPlayer;

    [Tooltip("Mouse/touch control. Found automatically if left empty. Orbit and zoom always work; layer turns follow the keyboard rules.")]
    public CubePointerController pointerController;

    [Tooltip("On-screen controls guide. Found automatically if left empty. Shown only in Freestyle.")]
    public KeyGuidePanel keyGuide;
    // Timer later

    void Start()
    {
        if (!pointerController) pointerController = FindFirstObjectByType<CubePointerController>();
        if (!keyGuide) keyGuide = FindFirstObjectByType<KeyGuidePanel>();

        inputHandler.enabled = false;
        if (algorithmPlayer) algorithmPlayer.enabled = false;
        SetPointerTurns(false);
    }

    public void StartFreestyle()
    {
        menuPanel.SetActive(false);

        inputHandler.enabled = true;
        if (algorithmPlayer) algorithmPlayer.enabled = false;
        SetPointerTurns(true);
    }

    public void StartLearning()
    {
        menuPanel.SetActive(false);

        inputHandler.enabled = false;
        algorithmPlayer.enabled = true;
        SetPointerTurns(false);
    }

    public void StartTimer()
    {
        menuPanel.SetActive(false);

        inputHandler.enabled = false;
        if (algorithmPlayer) algorithmPlayer.enabled = false;
        SetPointerTurns(false);

        Debug.Log("Timer mode started (logic later)");
    }

    // Layer turns by mouse and the controls guide follow the keyboard rules:
    // only Freestyle plays the cube by hand for now.
    void SetPointerTurns(bool enabled)
    {
        if (pointerController) pointerController.turnsEnabled = enabled;
        if (keyGuide) keyGuide.SetAllowed(enabled);
    }
}
