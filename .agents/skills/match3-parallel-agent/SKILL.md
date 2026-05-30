---
name: match3-parallel-agent
description: Operate one Codex worker in Match3LogueLike parallel orchestration. Use when working inside a git worktree, splitting tasks across multiple Codex instances, using Unity MCP stdio, or preparing handoff notes.
---

# Match3 Parallel Agent

Act as one isolated worker. Keep the lane narrow and leave clear handoff notes.

## Before Work

1. Confirm the worktree path and branch.
2. Read the assigned task manifest in `.agents/tasks`.
3. Run `git status --short`.
4. Identify the owned lane:
   - Safe: Board, Combat, Roguelike, UI, Data, Tests, Docs, Review.
   - Single-owner: Scene and Verify.
   - High-conflict: scenes, prefabs, SO assets, `.meta`, `Packages`, `ProjectSettings`.
5. If the task needs a high-conflict lane, use `match3-scene-agent` or leave it as a follow-up.
6. If the task needs SO asset, prefab, scene, package, project setting, or localization table edits, stop and leave it as an open question unless this worker was explicitly assigned that single-owner lane.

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
powershell -ExecutionPolicy Bypass -File .agents/scripts/validate-agent-branch.ps1 -Task docs-docs-poc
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

For merge readiness, run `validate-agent-branch.ps1` and relevant Unity tests.
