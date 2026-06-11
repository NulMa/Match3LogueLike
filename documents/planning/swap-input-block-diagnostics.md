# Swap Input Block Diagnostics

Date: 2026-06-12
Status: Implemented first recovery pass and runtime diagnostics.

## Problem

During longer battle play, swap input could appear permanently blocked. The likely failure modes were:

- `SwapUsedEvent` treated a full swap count as a new-turn reset and cleared board processing/input blocker state.
- Board-processing coroutines could exit through exceptions without clearing `_isProcessing`.
- Gem burst particle pool cleanup could throw `MissingReferenceException` during playmode/editor state changes.
- A single `EventBus` subscriber exception could abort the caller and leave Combat or Board state half-updated.
- Enemy-turn delayed action execution could fail before `_enemyActed` was set, preventing the FSM from returning to `PlayerInput`.

## Current Runtime Rules

- `BoardController` owns board-processing input lock state.
- `SwapUsedEvent` synchronizes swap counts only. It must not clear `_isProcessing` or gameplay input blockers.
- Board-processing coroutines should call `BeginProcessing(reason)` and clear through `EndProcessing(reason)`, preferably from `finally`.
- Gameplay input blockers are source-based. A blocker should be removed by the same source that added it.
- `EventBus.Emit` isolates subscriber exceptions and logs the failing subscriber instead of aborting the entire event flow.
- `ObjectPool<T>` must tolerate Unity fake-null components when pools are cleared.

## User-Facing Debug Flow

If swap input blocks again during play, click/tap the board once and collect the latest Unity console line with:

```text
[BoardInputDiag]
```

The line includes:

- `reason`: `board_processing`, `gameplay_input_blocked`, or `processing_watchdog`
- `processingReason`
- `processingFor`
- `dragging`
- `swaps`
- `blockers`
- `nullCells`
- `hasValidMove`

That single line should be enough to tell whether the block is a board coroutine, an overlay/input blocker, a corrupted grid, or a no-valid-move solver issue.

## Verification

Validated on 2026-06-12:

- `dotnet build Match3.Core.csproj --no-restore`
- `dotnet build Match3.Board.csproj --no-restore`
- `dotnet build Match3.Combat.csproj --no-restore`
- `dotnet build Match3.UI.csproj --no-restore`
- `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- Unity PlayMode targeted set:
  - `Match3.Tests.BoardInputRecoverySmokeTests`
  - `Match3.Tests.CombatBoardInterventionEventTests`
  - `Match3.Tests.EnemySpecialBehaviorTests`

Result: 47 passed, 0 failed.
