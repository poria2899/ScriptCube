
using UnityEngine;

public class AlgorithmPlaybackTest : MonoBehaviour
{
    public AlgorithmPlayer player;

    [TextArea(2, 5)]
    public string testAlgorithm = "R U R' U' F2";

    // Called by the UI Button
    public void PlayAlgorithm()
    {
        if (player == null)
        {
            Debug.LogError("AlgorithmPlayer is not assigned!");
            return;
        }

        player.Play(testAlgorithm);
    }

    public void StopAlgorithm()
    {
        if (player != null)
            player.Stop();
    }
}
