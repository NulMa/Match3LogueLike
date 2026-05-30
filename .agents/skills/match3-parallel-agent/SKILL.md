---
name: match3-parallel-agent
description: Operate one Codex worker in Match3LogueLike parallel orchestration. Use when working inside a git worktree, splitting tasks across multiple Codex instances, using Unity MCP stdio, or preparing handoff notes.
---

# Match3 Parallel Agent

Act as one isolated worker. Keep the lane narrow and leave clear handoff notes.

## Before Work

1. Confirm the worktree path and branch.
2. Run `git status --short`.
3. Identify the owned lane:
   - Safe: Board, Combat, Roguelike, UI, Data, Tests, Docs.
   - High-conflict: scenes, prefabs, SO assets, `.meta`, `Packages`, `ProjectSettings`.
4. If the task needs a high-conflict lane, state that it should be single-owner.
5. If the task needs SO asset, prefab, scene, package, project setting, or localization table edits, stop and leave it as an open question unless this worker was explicitly assigned that single-owner lane.

## During Work

- Do not modify unrelated lanes.
- Do not reformat files outside the task.
- Do not revert user or other-agent changes.
- Prefer code/data changes over scene/prefab edits unless explicitly assigned.
- For localization, add code keys only and list missing table entries in handoff unless table ownership was assigned.
- Use `stdio` for Unity MCP:

```text
uvx --from mcpforunityserver mcp-for-unity --transport stdio
```

## Handoff

Create a handoff note when the task is ready to return:

```powershell
powershell -ExecutionPolicy Bypass -File .agents/scripts/new-handoff.ps1 -Lane docs -Task docs-poc
```

Fill this shape:

```text
Lane:
Branch/worktree:
Files changed:
Behavior changed:
Verification:
Known risks:
Required follow-up:
Open questions:
Suggested next owner:
```

For merge readiness, run `match3-arch-review` and relevant Unity tests.
