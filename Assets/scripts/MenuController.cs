using UnityEngine;

public class MenuController : MonoBehaviour
{
    public GameObject menuPanel;

    [Header("Systems")]
    public InputHandler inputHandler;
    public AlgorithmPlayer algorithmPlayer;
    // Timer later

    void Start()
    {
        inputHandler.enabled = false;
        if (algorithmPlayer) algorithmPlayer.enabled = false;
    }

    public void StartFreestyle()
    {
        menuPanel.SetActive(false);

        inputHandler.enabled = true;
        if (algorithmPlayer) algorithmPlayer.enabled = false;
    }

    public void StartLearning()
    {
        menuPanel.SetActive(false);

        inputHandler.enabled = false;
        algorithmPlayer.enabled = true;
    }

    public void StartTimer()
    {
        menuPanel.SetActive(false);

        inputHandler.enabled = false;
        if (algorithmPlayer) algorithmPlayer.enabled = false;

        Debug.Log("Timer mode started (logic later)");
    }
}
