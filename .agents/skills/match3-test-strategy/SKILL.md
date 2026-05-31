---
name: match3-test-strategy
description: Decide Match3LogueLike test scope and verification strategy for gameplay, UI, EventBus, Board, Combat, Roguelike, Data, content, balance, Unity MCP, EditMode, PlayMode, batchmode, smoke, regression, and path-guard checks.
---

# Match3 Test Strategy

Use this before adding tests or deciding whether a change needs EditMode, PlayMode, MCP, batchmode, visual, or manual verification.

## Inputs To Read

- `documents/dev/todo.md`
- `documents/dev/open-questions-decisions.md`
- Existing `Assets/Tests/PlayMode` and `Assets/Tests/EditMode` fixtures.
- Changed files and owning lane.

## Test Selection

- Pure data/compute: EditMode or ordinary NUnit if no Unity lifecycle is required.
- GameObject lifecycle, UI, EventBus projection, coroutines: PlayMode.
- Board rules: deterministic unit/PlayMode tests for swaps, matches, gravity, solver recovery.
- Combat turn flow: PlayMode or focused domain tests with explicit event assertions.
- Scene/layout/visual/input: Unity MCP/Game View evidence.
- Remote JSON/SO override: parser + fallback tests, no network dependency.

## Scope Rules

- Start with the narrowest test that can fail for the intended bug.
- Add smoke tests for representative paths; promote to 1:1 regression only after bugs.
- Avoid flaky probability tests. Extract deterministic weighting helpers when needed.
- Always include path guard and architecture scan for worker branches.
- Record skipped checks and residual risk.

## Output Shape

```text
Test Strategy:
Required Checks:
- Static:
- EditMode:
- PlayMode:
- MCP/Visual:
- Manual:

Fixtures To Add Or Reuse:
Flakiness Risks:
Evidence To Capture:
```

## Commands

```powershell
powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1
powershell -ExecutionPolicy Bypass -File .agents/scripts/test-agent-paths.ps1 -Task <task-id>
powershell -ExecutionPolicy Bypass -File .agents/scripts/test-unity-mcp-stdio.ps1
powershell -ExecutionPolicy Bypass -File .agents/scripts/run-unity-playmode-tests.ps1 -TestFilter <fixture>
```

## References

- Unity Test Framework: Edit Mode tests run in the Editor; Play Mode tests run in Play Mode, https://docs.unity.cn/Packages/com.unity.test-framework%402.0/manual/edit-mode-vs-play-mode-tests.html
- Unity QA guidance: automated tests are most valuable for complex projects with frequent updates, https://unity.com/how-to/testing-and-quality-assurance-tips-unity-projects
