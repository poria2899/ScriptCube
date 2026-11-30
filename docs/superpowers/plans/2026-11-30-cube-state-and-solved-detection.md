# Cube State, Solved Detection and Undo/Redo Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Give the cube an exact sticker-level state in `ScriptCube.Core` so the app can tell when the cube is solved, and add undo/redo on top of it.

**Architecture:** `CubeState` stores one colour per sticker and applies the existing `CubeMove` with the same integer rotation maths as `CubeRotation`, so it can never disagree with the visual cube. `MoveHistory` is a small engine-free undo/redo stack. `CubeManager` owns one `CubeState` and one `MoveHistory`, updates both at the exact moment a turn is committed, and exposes `IsSolved`, a `Solved` event, `Undo()` and `Redo()`.

**Tech Stack:** Unity 6000.2, C# (Core asmdef has `noEngineReferences`), NUnit EditMode tests in `ScriptCube.Tests.EditMode`, Input System 1.16.

**Spec:** Claude Docs "ScriptCube – Product & UX Proposal" (https://claude.ai/artifact/6arHJ7y9UCnByKVci8gLE4), section 6 (solved detection comes first) and section 8 step 2.

**Base branch:** `main` after the `feature/keyboard-guide` PR is merged (Task 5 edits `InputHandler.cs` and `ControlsGuide.cs` from that PR). Work on a new branch `feature/cube-state`.

## Global Constraints

- Core code lives in `Assets/scripts/Core/`, namespace `ScriptCube.Core`, and must not reference `UnityEngine`.
- Cube sizes 2..9 (`CubeLimits.MinSize`, `CubeLimits.MaxSize`); layers are indexed `0..size-1` along the positive axis.
- A face is **solved** when all its stickers have one colour; the colours need not match the face names, so whole-cube rotations (`x y z`) keep a solved cube solved.
- Rotation maths is exact integer maths (doubled centred coordinates); no floats.
- Colours are named by the face they start on: `CubeFace.U` is the colour that starts on the U face.
- Tests are NUnit in `Assets/Tests/EditMode/`; `Assert.AreEqual(expected, actual, message)` style as in the existing tests.
- Commit messages end with `Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>` and `Claude-Session: https://claude.ai/code/session_01N2thmEPbztVTsEzZrVSczC`. Push to the feature branch only; the user merges.
- Preserve existing behaviour; do not change move notation, input rules or visuals.

## Review Focus

1. **Undo/redo pressed while a turn is animating or moves are queued** – expected: ignored without an error, never a desync (Task 4 test checklist, Task 3 empty-stack tests).
2. **Cube rebuilt to another size or reset** – expected: state is solved at the new size and undo/redo history is empty (Task 4).
3. **Interrupted turn** (`CubeManager` disabled mid-turn commits it) – expected: `CubeState` still equals the visual cube (Task 4 applies the move inside `CommitTurn`).
4. **Ctrl+Z / Ctrl+Y while typing in a text field** – expected: does nothing to the cube (Task 5 reuses `IsTypingInUI`).
5. **`Solved` event firing at the wrong time** – expected: only on a transition from unsolved to solved, not on startup, reset, or whole-cube rotations of an already solved cube (Task 4).

---

### Task 1: Expose vector rotation in CubeRotation

`CubeState` must rotate both a cubelet position and a sticker normal. Share one implementation instead of duplicating the `switch`.

**Files:**
- Modify: `Assets/scripts/Core/CubeRotation.cs`
- Test: `Assets/Tests/EditMode/CubeRotationTests.cs`

**Interfaces:**
- Consumes: `CubeAxis`.
- Produces: `public static void RotateVector(ref int x, ref int y, ref int z, CubeAxis axis, int quarters)` – rotates an integer vector about the origin by quarter turns, same sign convention as `CubeMove.Quarters`. `CubeRotation.Rotate` is refactored to call it with no change in results.

- [ ] **Step 1: Write the failing tests** in `CubeRotationTests`:
  - `RotateVector_QuarterAboutX_MovesFrontToUp`: `(0,0,-1)` with `CubeAxis.X`, `+1` becomes `(0,1,0)`.
  - `RotateVector_MatchesRotate_ForEverySizeCoordAxisAndTurn`: for sizes 2..9, every coord, each axis, quarters in `-2..2`, rotating the doubled centred vector `(2i-(n-1), …)` with `RotateVector` and converting back with `(v + n - 1) / 2` equals `CubeRotation.Rotate(coord, axis, quarters, n)`.
- [ ] **Step 2: Run the EditMode tests.** Expected: the two new tests fail to compile (`RotateVector` missing).
- [ ] **Step 3: Implement `RotateVector`** by moving the existing per-axis switch and the `((quarters % 4) + 4) % 4` loop out of `Rotate`; `Rotate` converts to doubled coordinates, calls `RotateVector`, converts back.
- [ ] **Step 4: Run the EditMode tests.** Expected: all pass, including every existing rotation test.
- [ ] **Step 5: Commit** `Add CubeRotation.RotateVector`.

### Task 2: CubeState (sticker model and solved detection)

**Files:**
- Create: `Assets/scripts/Core/CubeState.cs` (+ `.meta` with a new guid, MonoImporter format like the other Core files)
- Test: `Assets/Tests/EditMode/CubeStateTests.cs` (+ `.meta`)

**Interfaces:**
- Consumes: `CubeMove`, `CubeCoord`, `CubeFace`, `CubeAxis`, `CubeLimits`, `CubeRotation.RotateVector`.
- Produces:
  ```csharp
  public sealed class CubeState : IEquatable<CubeState>
  {
      public CubeState(int size);                       // solved; ArgumentOutOfRangeException if size invalid
      public int Size { get; }
      public CubeFace StickerAt(CubeFace face, int row, int col);
      public void Apply(CubeMove move);                 // ArgumentException if !move.IsValidFor(Size)
      public void Apply(IEnumerable<CubeMove> moves);
      public bool IsSolved { get; }
      public CubeState Clone();
      public void Reset();
  }
  ```
  Later plans (timer, solver, algorithm database) rely on exactly these names.

**Sticker grid convention** (row 0 is the top row as drawn in a standard cross-shaped net, col 0 the left column; cell is `(x, y, z)` layer indices, normal is the outward direction; F is −Z, B is +Z):

| Face | cell for `(row, col)` | normal |
|---|---|---|
| U | `(col, N-1, N-1-row)` | +Y |
| D | `(col, 0, row)` | −Y |
| F | `(col, N-1-row, 0)` | −Z |
| B | `(N-1-col, N-1-row, N-1)` | +Z |
| R | `(N-1, N-1-row, col)` | +X |
| L | `(0, N-1-row, N-1-col)` | −X |

- [ ] **Step 1: Write the failing tests** in `CubeStateTests`:
  - `NewCube_IsSolved_AndEachStickerMatchesItsFace` for sizes 2..9 (`StickerAt(face,r,c) == face` for all).
  - `ClockwiseR_On3x3_BringsDownColourToFrontRightColumn`: after `R`, `StickerAt(F, row, 2) == CubeFace.D` for rows 0..2, `StickerAt(F, row, 0) == CubeFace.F`, and `StickerAt(U, row, 2) == CubeFace.F`.
  - `AMoveFollowedByItsInverse_RestoresTheCube` for every face turn on sizes 2..9 (use `MoveNotation.Parse`).
  - `SexyMoveRepeatedSixTimes_Restores3x3`: `(R U R' U')6`; and `(R U R' U')` once is not solved.
  - `QuarterTurnRepeated_FourTimes_Restores`: `2R` four times on a 5×5 is solved; `2R` once is not.
  - `OppositeFaces_Commute`: `R L` and `L R` give equal states (`Equals`).
  - `WholeCubeRotation_KeepsASolvedCubeSolved_ButMovesTheColours`: after `x` on sizes 2..9, `IsSolved` is true and `StickerAt(CubeFace.U, 0, 0) == CubeFace.F`.
  - `EveryColourKeepsNSquareStickers_AfterRandomMoves`: seeded `System.Random(1)`, 200 random valid moves on sizes 2..9, each colour appears exactly `N*N` times.
  - `RandomSequenceThenReversedInverses_IsSolved`: same random moves, then the inverses in reverse order, `IsSolved`.
  - `InvalidMove_Throws`: `new CubeMove(CubeAxis.X, 0, 3, 1)` on a 3×3 throws `ArgumentException`.
  - `Clone_IsIndependent_AndEqual`, `Reset_RestoresSolved`.
- [ ] **Step 2: Run the EditMode tests.** Expected: compile failure, `CubeState` missing.
- [ ] **Step 3: Implement `CubeState`.** Store `CubeFace[]` of length `6*N*N`. Build, once per size and cached in a static table, the two-way mapping between a slot index and its `(cell, normal)` from the grid table above. `Apply`: for each slot whose cell layer along `move.Axis` is inside the move range, rotate the doubled cell vector `(2i-(N-1))` and the normal with `CubeRotation.RotateVector`, convert the cell back, find the destination slot, and write into a copy of the array; then swap arrays. `IsSolved` checks each face's stickers are equal. `GetHashCode` hashes the array.
- [ ] **Step 4: Run the EditMode tests.** Expected: all pass. If the `R` test fails, the grid table or rotation direction is wrong; fix the table, not the test.
- [ ] **Step 5: Commit** `Add CubeState sticker model with solved detection`.

### Task 3: MoveHistory (engine-free undo/redo)

**Files:**
- Create: `Assets/scripts/Core/MoveHistory.cs` (+ `.meta`)
- Test: `Assets/Tests/EditMode/MoveHistoryTests.cs` (+ `.meta`)

**Interfaces:**
- Consumes: `CubeMove`.
- Produces:
  ```csharp
  public sealed class MoveHistory
  {
      public MoveHistory(int capacity = 5000);
      public int UndoCount { get; }
      public int RedoCount { get; }
      public bool CanUndo { get; }
      public bool CanRedo { get; }
      public void Record(CubeMove move);            // clears redo; drops the oldest entry beyond capacity
      public bool TryUndo(out CubeMove inverse);    // inverse of the latest move; entry moves to redo
      public bool TryRedo(out CubeMove move);       // the original move; entry moves back to undo
      public void Clear();
  }
  ```

- [ ] **Step 1: Write the failing tests:**
  - `Undo_ReturnsTheInverseOfTheLatestMove`: record `R`, `U`; `TryUndo` yields `U'`, then `R'`, then returns false.
  - `Redo_ReturnsTheOriginalMoves_InOrder` after two undos.
  - `RecordingAfterUndo_ClearsRedo`.
  - `Capacity_DropsTheOldestEntry`: capacity 3, record 4 moves, `UndoCount == 3` and the oldest is gone.
  - `EmptyHistory_ReturnsFalseAndLeavesOutputDefault`.
  - `Clear_EmptiesBothStacks`.
- [ ] **Step 2: Run the EditMode tests.** Expected: compile failure.
- [ ] **Step 3: Implement `MoveHistory`** with two `List<CubeMove>`-backed stacks; capacity trimming removes index 0.
- [ ] **Step 4: Run the EditMode tests.** Expected: all pass.
- [ ] **Step 5: Commit** `Add MoveHistory for undo and redo`.

### Task 4: CubeManager owns the state, history and solved event

**Files:**
- Modify: `Assets/scripts/CubeManager.cs`

**Interfaces:**
- Consumes: `CubeState`, `MoveHistory`, `CubeSpawner.CubeBuilt`.
- Produces on `CubeManager`:
  ```csharp
  public CubeState State { get; }                 // recreated if the cube size changed
  public bool IsSolved { get; }
  public bool CanUndo { get; }
  public bool CanRedo { get; }
  public event Action Solved;                     // unsolved -> solved transition only
  public bool Undo();                             // false if busy or nothing to undo
  public bool Redo();                             // false if busy or nothing to redo
  public bool Enqueue(CubeMove move);             // unchanged signature; the move is recorded for undo
  ```

Decisions (the plan's calls): history is recorded when a turn is **committed**, not when it is queued, so `ClearPending` can never leave the history out of step with the cube; `Undo`/`Redo` are refused while `IsBusy`, which is the simplest behaviour that cannot desync (revisit if it feels sluggish).

- [ ] **Step 1: Queue items carry a record flag.** Replace `Queue<CubeMove>` with a queue of a private `struct QueuedMove { CubeMove Move; bool Record; }`. The public `Enqueue(CubeMove)` queues with `Record = true`; `Undo`/`Redo` queue with `Record = false`. Remember the flag of the turn in progress in a `currentRecord` field next to `currentMove`.
- [ ] **Step 2: Own the state.** Add a private `EnsureState()` that creates `CubeState(Size)` and clears the history when there is none or `state.Size != Size`; `State` calls it. Subscribe to `cubeSpawner.CubeBuilt` in `OnEnable`/`OnDisable` and reset state and history there.
- [ ] **Step 3: Update at commit time.** In `CommitTurn`, after the coordinate loop: `bool wasSolved = State.IsSolved; State.Apply(currentMove);` then, if `currentRecord`, `history.Record(currentMove)`; then raise `Solved` only if `!wasSolved && State.IsSolved`. Doing this inside `CommitTurn` keeps the state correct when `OnDisable` finishes an interrupted turn.
- [ ] **Step 4: Undo/Redo and reset.** `Undo()` returns false when `IsBusy` or `!history.TryUndo(out m)`, otherwise queues `m` with `Record = false`. `Redo()` is symmetrical: `MoveHistory.TryRedo` already moves the entry back onto the undo stack, so the queued move also uses `Record = false` (recording it again would clear the rest of the redo stack). `ResetCube` calls `State.Reset()` and `history.Clear()` and does not raise `Solved`.
- [ ] **Step 5: Verify in Unity** (Play mode, Freestyle, 3×3): `Debug.Log(cubeManager.IsSolved)` after `R` → false; `R'` → true and `Solved` fires once; after Reset `Solved` does not fire; `Undo()` pressed while a turn animates returns false; switching the CubeSpawner size and rebuilding gives `IsSolved == true` and `CanUndo == false`. Remove the log lines afterwards.
- [ ] **Step 6: Commit** `CubeManager tracks CubeState, solved event and undo/redo`.

### Task 5: Ctrl+Z / Ctrl+Y and guide entry

**Files:**
- Modify: `Assets/scripts/InputHandler.cs`, `Assets/scripts/Core/ControlsGuide.cs`
- Test: `Assets/Tests/EditMode/KeyboardMovesTests.cs` (the `ControlsGuideTests` class)

**Interfaces:**
- Consumes: `CubeManager.Undo()`, `CubeManager.Redo()`, `InputHandler.IsTypingInUI()`.
- Produces: guide entry with `Keys == "Ctrl + Z / Ctrl + Y"` and description `"Undo / redo"` in the Keyboard section, shown for every size.

- [ ] **Step 1: Write the failing test** `UndoRedoHelp_IsShownForEverySize` in `ControlsGuideTests`: for sizes 2..9, `HasKeys(ControlsGuide.Build(size), "Ctrl + Z / Ctrl + Y")`.
- [ ] **Step 2: Run the EditMode tests.** Expected: the new test fails.
- [ ] **Step 3: Add the entry** to the Keyboard section in `ControlsGuide.Build`, before the `H` entry.
- [ ] **Step 4: Handle the keys in `InputHandler.Update`.** After the `IsTypingInUI()` guard and before the `ShortcutModifierHeld` guard, if Ctrl or Cmd is held and Alt is not: `Z` with Shift (or `Y`) calls `cubeManager.Redo()`, `Z` alone calls `cubeManager.Undo()`; the result is ignored (no rejection message). Other Ctrl/Alt/Cmd combinations still return early as before.
- [ ] **Step 5: Run the EditMode tests.** Expected: all pass. Verify in Play mode: turn a few faces, Ctrl+Z walks back one move at a time, Ctrl+Y walks forward; a new move after undo discards redo; Ctrl+Z inside a focused text field does nothing to the cube.
- [ ] **Step 6: Commit** `Undo/redo shortcuts and guide entry`.

### Task 6: Verify and open the PR

**Files:** none.

- [ ] **Step 1: Run the whole EditMode suite** (Test Runner, or the mcs shim harness). Expected: all tests pass (68 existing plus the new ones).
- [ ] **Step 2: Push** `feature/cube-state` and confirm `git ls-remote origin feature/cube-state` equals `git rev-parse HEAD`.
- [ ] **Step 3: Report** to the user with the Play-mode checks from Tasks 4 and 5 as test steps.

## Not in this plan (next plans)

Pattern masks for algorithm cases, random-move and random-state scramble generation, the Algorithm Player (pause, step, reverse, speed), and the save system. They build on `CubeState` and are planned separately.
