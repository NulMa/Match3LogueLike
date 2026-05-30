---
name: match3-session-start
description: Orient on Match3LogueLike before work. Use at the start of Codex sessions, after context compaction, when joining a worktree, or before planning a non-trivial Unity gameplay, UI, data, or content task.
---

# Match3 Session Start

Start with a compact project snapshot before editing.

## Checklist

1. Read `AGENTS.md`.
2. Read the task-relevant docs:
   - Architecture/rules: `documents/dev/architecture.md`, `documents/dev/rules.md`.
   - Phase and backlog: `documents/dev/dev-plan.md`.
   - Feature design: `documents/planning/`.
   - Module-local rules: `Assets/_Project/Scripts/<Module>/CLAUDE.md`.
3. Check current worktree state:
   - `git status --short`
   - Current branch/worktree path.
   - Recent edits relevant to the task.
4. Identify the lane:
   - Board, Combat, Roguelike, UI, Scene, Data, Tests, Docs, Review, Verify, or high-conflict Unity asset lane.
5. State the expected verification:
   - `rg` scans for rules.
   - Unity MCP `read_console`.
   - Unity tests when gameplay logic, EventBus flow, or UI flow changes.

## Output Shape

Keep the orientation short:

```text
Phase:
Lane:
Files likely touched:
Constraints:
Verification:
Risks:
```

If the user asked for implementation, continue into the work after the snapshot.
