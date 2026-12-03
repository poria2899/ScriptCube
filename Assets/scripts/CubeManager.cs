using System;
using System.Collections;
using System.Collections.Generic;
using ScriptCube.Core;
using UnityEngine;

/// <summary>
/// Coordinates turns. Everything that wants to turn the cube (keyboard,
/// algorithm player, later the mouse) enqueues a CubeMove here. Moves run one
/// at a time in order, so callers never have to poll or wait, and a move can
/// never be silently dropped because another one was still animating.
///
/// Division of labour:
///   CubeMove / CubeRotation (Core)  what a move means, exact integer maths
///   CubeRotationAnimator            the visual spin only
///   CubeManager (this)              layer selection, queue, final exact pose,
///                                   coordinate bookkeeping, reset/rebuild
/// </summary>
public class CubeManager : MonoBehaviour
{
    [Header("Rubik Root (Parent of All Cubelets)")]
    public Transform rubikRoot;

    [Header("Rotation Settings")]
    public float rotationSpeed = 180f;

    [Header("State")]
    [Tooltip("Source of the cube size and CubeStateModel. Needed for Rebuild.")]
    public CubeSpawner cubeSpawner;

    private const int MaxQueuedMoves = 10000;
    private const float FallbackSpacing = 1.02f;

    private CubeRotationAnimator animator;

    // Moves started by the user are recorded for undo; moves queued by Undo
    // and Redo themselves are not (MoveHistory already moved their entry).
    private struct QueuedMove
    {
        public CubeMove Move;
        public bool Record;
    }

    private readonly Queue<QueuedMove> queue = new Queue<QueuedMove>();
    private Coroutine worker;
    private bool running;

    // The turn currently being animated. Kept so that an interrupted turn can
    // still be finished exactly instead of leaving the cube half-turned.
    private bool turnInProgress;
    private CubeMove currentMove;
    private bool currentRecord;
    private int currentSize;
    private readonly List<Cubelet> turnCubelets = new List<Cubelet>();
    private readonly List<Transform> turnTransforms = new List<Transform>();
    private readonly List<Quaternion> turnStartRotations = new List<Quaternion>();

    /// <summary>Raised when a move has finished and the cube is in its final pose.</summary>
    public event Action<CubeMove> MoveCompleted;

    /// <summary>Raised when the queue runs dry.</summary>
    public event Action QueueDrained;

    /// <summary>
    /// Raised when a committed turn takes the cube from unsolved to solved.
    /// Not raised at startup, on reset or rebuild, or by turns that leave an
    /// already solved cube solved (such as whole-cube rotations).
    /// </summary>
    public event Action Solved;

    private CubeState state;
    private readonly MoveHistory history = new MoveHistory();

    /// <summary>
    /// Exact sticker state, kept in step with the visual cube. Recreated
    /// (solved, with empty history) whenever the cube size changes.
    /// </summary>
    public CubeState State
    {
        get
        {
            EnsureState();
            return state;
        }
    }

    public bool IsSolved => State.IsSolved;
    public bool CanUndo => history.CanUndo;
    public bool CanRedo => history.CanRedo;

    /// <summary>True while a turn is animating or moves are waiting.</summary>
    public bool IsBusy => running || queue.Count > 0;

    public int PendingMoves => queue.Count;

    public int Size
    {
        get
        {
            if (cubeSpawner != null) return cubeSpawner.Size;
            return InferSizeFromChildren();
        }
    }

    float Spacing => cubeSpawner != null ? cubeSpawner.spacing : FallbackSpacing;

    CubeStateModel StateModel => cubeSpawner != null ? cubeSpawner.StateModel : null;

    void Awake()
    {
        if (rubikRoot != null)
        {
            animator = new CubeRotationAnimator(rubikRoot);
        }
    }

    void Start()
    {
        if (rubikRoot == null)
        {
            Debug.LogError("CubeManager: rubikRoot is not assigned.");
        }

        if (cubeSpawner == null)
        {
            Debug.LogWarning("CubeManager: cubeSpawner not assigned. The cube size is inferred from the " +
                             "cubelet count and Rebuild is unavailable; coordinates are read from each Cubelet.");
        }
    }

    void OnEnable()
    {
        if (cubeSpawner != null) cubeSpawner.CubeBuilt += OnCubeBuilt;
    }

    void OnDisable()
    {
        if (cubeSpawner != null) cubeSpawner.CubeBuilt -= OnCubeBuilt;

        // Coroutines stop when the object is disabled. Finish the turn in
        // progress so the cube is not left half-rotated.
        InterruptCurrentTurn(finishTurn: true);
    }

    // ================= PUBLIC API =================

    /// <summary>
    /// Queues a move. Returns false (and does nothing) if the move is not
    /// valid for the current cube size.
    /// </summary>
    public bool Enqueue(CubeMove move)
    {
        return Enqueue(move, record: true);
    }

    /// <summary>
    /// Turns the cube back by the latest recorded move. Refused (false) while
    /// a turn is animating or moves are waiting, so the history can never get
    /// out of step with the cube.
    /// </summary>
    public bool Undo()
    {
        if (IsBusy || !history.TryUndo(out CubeMove inverse)) return false;
        if (Enqueue(inverse, record: false)) return true;

        // The cube refused the move; put the entry back so nothing is lost.
        history.TryRedo(out CubeMove restored);
        return false;
    }

    /// <summary>Repeats the move that was last undone. Same busy rule as Undo.</summary>
    public bool Redo()
    {
        if (IsBusy || !history.TryRedo(out CubeMove move)) return false;
        if (Enqueue(move, record: false)) return true;

        history.TryUndo(out CubeMove restored);
        return false;
    }

    bool Enqueue(CubeMove move, bool record)
    {
        if (!isActiveAndEnabled || animator == null)
        {
            Debug.LogWarning("CubeManager: cannot queue a move while disabled or without a rubikRoot.");
            return false;
        }

        int size = Size;
        if (!move.IsValidFor(size))
        {
            Debug.LogWarning("CubeManager: move " + move + " is not valid on a " + size + "x" + size + " cube.");
            return false;
        }

        if (queue.Count >= MaxQueuedMoves)
        {
            Debug.LogWarning("CubeManager: move queue is full, ignoring move.");
            return false;
        }

        queue.Enqueue(new QueuedMove { Move = move, Record = record });

        if (!running)
        {
            running = true;
            Coroutine started = StartCoroutine(RunQueue());
            // If the queue finished instantly, RunQueue has already cleared
            // 'running' and there is nothing to track.
            if (running) worker = started;
        }
        return true;
    }

    /// <summary>
    /// Drops moves that have not started. The turn in progress, if any,
    /// finishes normally so the cube never stops half-turned.
    /// </summary>
    public void ClearPending()
    {
        queue.Clear();
    }

    /// <summary>Restores the solved cube immediately.</summary>
    public void ResetCube()
    {
        queue.Clear();
        InterruptCurrentTurn(finishTurn: false);
        ResetState();

        if (rubikRoot == null) return;

        CubeStateModel model = StateModel;
        foreach (Transform t in rubikRoot)
        {
            Cubelet c = t.GetComponent<Cubelet>();
            if (!c) continue;

            c.ResetToInitial();
            model?.UpdateCoord(c, c.coord);
        }
    }

    /// <summary>Rebuilds the cube at a new size (2..9), cancelling anything in flight.</summary>
    public bool Rebuild(int newSize)
    {
        if (cubeSpawner == null)
        {
            Debug.LogWarning("CubeManager: cannot rebuild without a cubeSpawner.");
            return false;
        }

        if (!CubeLimits.IsValidSize(newSize))
        {
            Debug.LogWarning("CubeManager: size must be " + CubeLimits.MinSize + ".." + CubeLimits.MaxSize + ", got " + newSize + ".");
            return false;
        }

        queue.Clear();
        InterruptCurrentTurn(finishTurn: false);
        return cubeSpawner.Rebuild(newSize);
    }

    // ================= QUEUE =================

    IEnumerator RunQueue()
    {
        while (queue.Count > 0)
        {
            QueuedMove queued = queue.Dequeue();
            yield return ExecuteTurn(queued.Move, queued.Record);
            MoveCompleted?.Invoke(queued.Move);
        }

        running = false;
        worker = null;
        QueueDrained?.Invoke();
    }

    IEnumerator ExecuteTurn(CubeMove move, bool record)
    {
        currentMove = move;
        currentRecord = record;
        currentSize = Size;

        CollectTurningPieces(move);
        if (turnCubelets.Count == 0)
        {
            yield break;
        }

        turnInProgress = true;
        Vector3 axis = move.Axis.ToUnityAxis();
        yield return animator.Animate(turnTransforms, axis, move.Degrees, rotationSpeed);

        CommitTurn();
        turnInProgress = false;
    }

    /// <summary>
    /// Stops the queue worker and puts any half-animated pieces back under
    /// the root. With finishTurn the interrupted turn is applied exactly, as
    /// if it had completed; without it the pieces are left for the caller to
    /// reset or discard.
    /// </summary>
    void InterruptCurrentTurn(bool finishTurn)
    {
        if (worker != null)
        {
            StopCoroutine(worker);
            worker = null;
        }

        bool wasRunning = running;
        running = false;

        animator?.Abort();

        if (turnInProgress)
        {
            if (finishTurn) CommitTurn();
            turnInProgress = false;
        }

        if (wasRunning)
        {
            // Anything still queued belongs to the run that was just stopped.
            queue.Clear();
        }
    }

    // ================= LAYER SELECTION =================

    void CollectTurningPieces(CubeMove move)
    {
        turnCubelets.Clear();
        turnTransforms.Clear();
        turnStartRotations.Clear();

        CubeStateModel model = StateModel;

        if (model != null)
        {
            foreach (Cubelet c in model.GetAllCubelets())
            {
                Vector3Int? coord = model.GetCoordOf(c);
                if (!coord.HasValue) continue;
                if (move.Contains(coord.Value.ToCubeCoord().Get(move.Axis))) AddTurningPiece(c);
            }
            return;
        }

        // Safety net for scenes where no CubeSpawner/CubeStateModel is wired:
        // every Cubelet still carries its own exact integer coordinate.
        foreach (Transform t in rubikRoot)
        {
            Cubelet c = t.GetComponent<Cubelet>();
            if (!c) continue;
            if (move.Contains(c.coord.ToCubeCoord().Get(move.Axis))) AddTurningPiece(c);
        }
    }

    void AddTurningPiece(Cubelet c)
    {
        turnCubelets.Add(c);
        turnTransforms.Add(c.transform);
        turnStartRotations.Add(c.transform.localRotation);
    }

    // ================= FINAL POSE =================

    /// <summary>
    /// Puts every turned piece at its exact final position, rotation and
    /// logical coordinate. Nothing here is read back from the animated
    /// transforms, so float drift cannot accumulate and an interrupted turn
    /// ends up identical to a completed one.
    /// </summary>
    void CommitTurn()
    {
        CubeStateModel model = StateModel;
        Quaternion turn = Quaternion.AngleAxis(currentMove.Degrees, currentMove.Axis.ToUnityAxis());
        float spacing = Spacing;

        for (int i = 0; i < turnCubelets.Count; i++)
        {
            Cubelet c = turnCubelets[i];
            if (c == null) continue; // destroyed mid-turn

            CubeCoord to = CubeRotation.Rotate(c.coord.ToCubeCoord(), currentMove.Axis, currentMove.Quarters, currentSize);

            Transform t = c.transform;
            t.localPosition = new Vector3(
                CubeLayout.Offset(to.X, currentSize, spacing),
                CubeLayout.Offset(to.Y, currentSize, spacing),
                CubeLayout.Offset(to.Z, currentSize, spacing));
            t.localRotation = CubeRotationAnimator.SnapToAxisAligned(turn * turnStartRotations[i]);

            Vector3Int newCoord = to.ToVector3Int();
            c.SetCoord(newCoord);
            model?.UpdateCoord(c, newCoord);
        }

        // Updated here, at the exact moment the visual cube is, so a turn
        // finished by OnDisable is never missing from the state or history.
        CubeState current = State;
        bool wasSolved = current.IsSolved;
        current.Apply(currentMove);
        if (currentRecord) history.Record(currentMove);
        if (!wasSolved && current.IsSolved) Solved?.Invoke();
    }

    void EnsureState()
    {
        int size = Size;
        if (state != null && state.Size == size) return;

        state = new CubeState(size);
        history.Clear();
    }

    void ResetState()
    {
        EnsureState();
        state.Reset();
        history.Clear();
    }

    void OnCubeBuilt(int size)
    {
        // A fresh cube is solved and has no moves to undo, at any size.
        state = new CubeState(size);
        history.Clear();
    }

    // ================= HELPERS =================

    int InferSizeFromChildren()
    {
        if (rubikRoot == null) return 3;
        int n = Mathf.RoundToInt(Mathf.Pow(rubikRoot.childCount, 1f / 3f));
        return Mathf.Clamp(n, CubeLimits.MinSize, CubeLimits.MaxSize);
    }
}
