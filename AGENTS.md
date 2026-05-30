# Match3LogueLike Agent Guide

Unity 6.0.3.8f1 project, URP 2D, portrait-first Android target.

Read this before changing code. Prefer the project documents over generic Unity advice:

- `documents/dev/architecture.md`
- `documents/dev/rules.md`
- `documents/dev/dev-plan.md`
- `documents/dev/multi-agent-team-ops.md`
- `documents/dev/naming.md`
- `documents/planning/`
- Module notes at `Assets/_Project/Scripts/*/CLAUDE.md`

## Architecture

Assembly direction:

```text
Match3.Data -> Match3.Core -> Match3.Board / Match3.Combat / Match3.Roguelike / Match3.Meta / Match3.UI / Match3.Ads
```

Rules:

- Board and Combat communicate through `EventBus` only.
- Game logic notifies UI through `EventBus` only.
- `Match3.Data` contains ScriptableObject, interface, enum, and data types only. Do not add MonoBehaviour there.
- Balance numbers belong in SO/config data, not hardcoded code paths.
- UI text must use localization keys through `LocalizationManager.Get(key)`.

## Hard Bans

- Runtime `Find()` / `FindObjectOfType()`.
- LINQ, string concat, or `new` allocations inside hot `Update()` paths.
- Gem, particle, or damage text instantiation without pooling.
- Direct Board <-> Combat references.
- UI classes owning authoritative game state.
- Scene, prefab, `.asset`, or `.meta` bulk edits during parallel agent work unless the task explicitly owns them.

## Parallel Agent Rules

Use one git worktree per Codex worker. Keep each worker on a narrow module or task boundary.

Safe parallel lanes:

- `Assets/_Project/Scripts/Board`
- `Assets/_Project/Scripts/Combat`
- `Assets/_Project/Scripts/Roguelike`
- `Assets/_Project/Scripts/UI`
- `Assets/_Project/Scripts/Data`
- `Assets/Tests`
- `documents`

High-conflict lanes:

- Scenes, prefabs, ScriptableObject assets, generated `.meta` files, package files, and project settings.
- Only one worker should touch a high-conflict lane at a time.
- Use `match3-scene-agent` for explicitly assigned scene/prefab/SO asset ownership.
- Use `match3-verify-agent` for Unity Editor/Game View verification and evidence capture.

Use Unity MCP through stdio unless the user explicitly switches transport:

```text
uvx --from mcpforunityserver mcp-for-unity --transport stdio
```

Known-good MCP check: `read_console` succeeds through stdio. HTTP local has shown Unity console failures in this project, so do not assume it works.

## Verification

For code changes, run the narrowest relevant checks first:

- `rg` architecture scans for direct references and banned APIs.
- Unity MCP `read_console` after refresh or compilation.
- Unity tests through MCP `run_tests` when the task touches gameplay logic or UI flow.

Report any skipped checks and why.

## Codex Skills

Project-local skills live under `.agents/skills`.

- `match3-session-start`: start or resume a session with a compact project snapshot.
- `match3-feature-workflow`: implement gameplay/content/UI/data changes.
- `match3-arch-review`: review changes and run architecture scans.
- `match3-parallel-agent`: operate one worker in a git worktree.
- `match3-team-orchestration`: coordinate multiple workers and preserve open questions.
- `match3-ui-agent`: operate the UI lane without taking scene/prefab/asset ownership.
- `match3-scene-agent`: operate single-owner scene, prefab, and ScriptableObject asset work.
- `match3-verify-agent`: run Unity MCP, batchmode, visual checks, and evidence capture.

Helper scripts live under `.agents/scripts`.

- `new-worker-worktree.ps1`: create one worker branch/worktree after the main tree is clean.
- `show-team-status.ps1`: summarize main workspace and agent worktree status.
- `new-handoff.ps1`: create a worker handoff note from the standard template.
- `new-agent-task.ps1`: create a task manifest with lane allowed/blocked paths.
- `test-agent-paths.ps1`: check branch changes against a task manifest.
- `start-codex-worker.ps1`: print or run the Codex command for a worker worktree.
- `validate-agent-branch.ps1`: run status, path guard, architecture scan, and handoff checks.
- `prepare-agent-merge.ps1`: validate a worker branch and preview or run the local merge.
- `show-agent-board.ps1`: summarize tasks, worktrees, worker status, and handoffs.
