# Feature Smoke Tests

Use smoke tests for cheap, representative runtime checks before manual playtest. They should catch broken UI flow, blocked buttons, missing EventBus completion events, and common overlay lifecycle regressions.

Run all current feature smoke suites:

```powershell
powershell -ExecutionPolicy Bypass -File .agents/scripts/run-feature-smoke-tests.ps1
```

Run one suite:

```powershell
powershell -ExecutionPolicy Bypass -File .agents/scripts/run-feature-smoke-tests.ps1 -Suites node-overlay
```

List known suites:

```powershell
powershell -ExecutionPolicy Bypass -File .agents/scripts/run-feature-smoke-tests.ps1 -ListSuites
```

Run every requested suite and report all failures instead of stopping at the first failure:

```powershell
powershell -ExecutionPolicy Bypass -File .agents/scripts/run-feature-smoke-tests.ps1 -ContinueOnFailure
```

Validate lightweight localization JSON tables:

```powershell
powershell -ExecutionPolicy Bypass -File .agents/scripts/test-localization-json.ps1
```

Compile/run targeted localization runtime coverage:

```powershell
dotnet build Match3.Tests.EditMode.csproj --no-restore
```

Compile/run targeted save roundtrip coverage:

```powershell
powershell -ExecutionPolicy Bypass -File .agents/scripts/run-unity-editmode-tests.ps1 -TestFilter Match3.Tests.SaveManagerPhase1SmokeTests
```

Run the static release gate without launching Unity test runners:

```powershell
powershell -ExecutionPolicy Bypass -File .agents/scripts/run-release-static-gate.ps1
```

Include Unity PlayMode/EditMode runners when the Editor is closed or the current owner intentionally opts in:

```powershell
powershell -ExecutionPolicy Bypass -File .agents/scripts/run-release-static-gate.ps1 -IncludeUnityTests
```

Current suites:

- `node-overlay`: PlayMode raycast-click smoke for generated Rest, Event, and Shop overlay completion buttons, including gameplay-input block/unblock events while modal node overlays are active.
- `shop-flow`: PlayMode shop price, purchase refresh, gold spend, sold-item, and shop-exit map refresh smoke.
- `board-input-recovery`: PlayMode smoke for post-turn board input gate recovery, screen hit detection, swap recovery, gameplay-input blocker stacking, and UI raycastability.
- `board-special-combos`: PlayMode special-gem matrix smoke for Rainbow, Cross, Rainbow+Rainbow, Cross+Cross, and Rainbow+Cross targeting semantics.
- `board-intervention-events`: PlayMode smoke for color seal duration/spawn exclusion and enemy-created tile placement caps.
- `combat-board-intervention-events`: PlayMode contract smoke for enemy actions, pre-turn specials, and composite patterns emitting board-intervention EventBus payloads.
- `combat-turn-transition-ui`: PlayMode end-turn button smoke for `TurnEndedEvent`, full swap-count restoration, transition-bar text, and button raycastability after returning to player input.
- `skill-executor-effects`: PlayMode smoke for representative Phase 2 `ComputedSkill` executor effects.
- `skill-slot-ui`: PlayMode skill slot readability smoke for iconless fallback labels, cost display, usable/unusable visual state, and non-blocking skill info popups.
- `battle-generated-ui`: PlayMode raycast smoke for generated game-over buttons and first-combat tutorial close.
- `reward-overlay`: PlayMode reward overlay lifecycle, completion, modifier candidate filtering, and injected unlock-candidate checks.
- `overlay-interactions`: PlayMode regression smoke for overlay dismissal leaving later generated UI buttons reachable.
- `map-event-system`: PlayMode EventSystem uniqueness checks for MapScreen.
- `run-loop-scene`: PlayMode scene-level smoke for MapScreen node selection, BattleScreen victory reward, MapScreen return, visited node state, HP carryover, and save creation.
- `player-status-panel`: PlayMode HUD status, tooltip, HP/shield, and enemy fallback projection checks.
- `damage-number-pooling`: PlayMode damage number ObjectPool reuse smoke.
- `game-over-actions`: PlayMode game-over restart/quit button action smoke.
- `localization-runtime`: EditMode smoke for fallback behavior, formatting, and Phase 2 combat intent/status keys in `en` and `ko`.

If the Unity Editor is already open for this project, the runner stops by default to avoid competing Editor instances. Close the Editor, or only when intentionally validating from the current owner lane, pass `-ForceWhenEditorOpen`.

When the Editor is already open and MCP stdio is connected, prefer the open-Editor MCP runner instead of launching a second batchmode Editor:

```powershell
powershell -ExecutionPolicy Bypass -File .agents/scripts/run-mcp-playmode-tests.ps1 -TestNames Match3.Tests.MapScreenEventSystemTests
```

Pass comma-separated fixtures to run a focused smoke subset through the same Editor session.
