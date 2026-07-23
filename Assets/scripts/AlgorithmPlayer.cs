using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AlgorithmPlayer : MonoBehaviour
{
    public CubeManager cubeManager;
    public float delayBetweenMoves = 0.02f;

    Queue<AlgorithmParser.ParsedMove> playQueue = new Queue<AlgorithmParser.ParsedMove>();
    List<AlgorithmParser.ParsedMove> cachedMoves = new List<AlgorithmParser.ParsedMove>();

    int currentIndex = 0;
    bool isPlaying = false;

    // =========================
    // LOAD + PLAY ALL
    // =========================
    public void Play(string algorithm)
    {
        if (string.IsNullOrWhiteSpace(algorithm)) return;

        Stop();
        cachedMoves.Clear();
        currentIndex = 0;

        cachedMoves = AlgorithmParser.Parse(algorithm);
        EnqueueFromIndex(currentIndex);
        TryStart();
    }

    // =========================
    // PLAY NEXT (STEP MODE)
    // =========================
    public void PlayNext()
    {
        if (isPlaying) return;
        if (currentIndex >= cachedMoves.Count) return;

        EnqueueMove(cachedMoves[currentIndex]);
        currentIndex++;
        TryStart();
    }

    // =========================
    // INTERNAL HELPERS
    // =========================
    void EnqueueFromIndex(int index)
    {
        for (int i = index; i < cachedMoves.Count; i++)
            EnqueueMove(cachedMoves[i]);
    }

    void EnqueueMove(AlgorithmParser.ParsedMove p)
    {
        int times = Mathf.Max(1, p.count);
        for (int i = 0; i < times; i++)
        {
            var single = p;
            single.count = 1;
            playQueue.Enqueue(single);
        }
    }

    void TryStart()
    {
        if (isPlaying || playQueue.Count == 0) return;
        StartCoroutine(PlayQueueCoroutine());
    }

    IEnumerator PlayQueueCoroutine()
    {
        isPlaying = true;

        while (playQueue.Count > 0)
        {
            var m = playQueue.Dequeue();
            bool finished = false;
            Action onDone = () => finished = true;

            switch (m.type)
            {
                case AlgorithmParser.MoveType.Face:
                    cubeManager.RotateFace(m.axis, m.layer, m.dir, onDone);
                    break;
                case AlgorithmParser.MoveType.Wide:
                    cubeManager.RotateDoubleLayer(m.axis, m.layer, m.dir, onDone);
                    break;
                case AlgorithmParser.MoveType.Slice:
                    cubeManager.RotateFace(m.axis, m.layer, m.dir, onDone);
                    break;
                case AlgorithmParser.MoveType.Whole:
                    cubeManager.RotateWholeCube(m.axis, m.dir, onDone);
                    break;
            }

            while (!finished)
                yield return null;

            if (delayBetweenMoves > 0)
                yield return new WaitForSeconds(delayBetweenMoves);
        }

        isPlaying = false;
    }

    // =========================
    // RESET
    // =========================
    public void Stop()
    {
        StopAllCoroutines();
        playQueue.Clear();
        isPlaying = false;
    }
}
