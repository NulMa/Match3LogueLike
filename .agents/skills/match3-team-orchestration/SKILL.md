---
name: match3-team-orchestration
description: Coordinate Match3LogueLike multi-agent work. Use when splitting a goal across multiple Codex workers, assigning git worktrees, sequencing Unity MCP checks, collecting handoffs, or deciding whether work should stay single-owner.
---

# Match3 Team Orchestration

Use this for the coordinator role. Do not assume unclear product or architecture decisions; record them as questions.

## Split Work

Split by ownership lane, not by arbitrary file count:

- Board worker: board rules, swaps, match resolution, spawn weights, tile behavior.
- Combat worker: turn flow, enemies, skills, statuses, damage, resources.
- Roguelike worker: run state, map, rewards, relics, shops, rest/events.
- UI worker: HUD, overlays, popups, localization projections.
- Scene worker: single-owner scenes, prefabs, SO assets, and visual composition.
- Data worker: SO schema, enums, config models.
- Verify worker: Unity MCP, batchmode tests, visual checks, evidence, OrPAD board.
- Test/docs worker: tests, scans, docs, handoff cleanup.

Keep scenes, prefabs, SO assets, `.meta`, `Packages`, and `ProjectSettings` single-owner unless the user explicitly accepts the conflict risk.

## Assign Worktrees

Default policy: use direct PowerShell scripts first. Introduce dux/Emdash only after the POC proves that session management is the bottleneck. Use OrPAD later as an evidence and handoff board, not as the first execution engine.

Recommended layout:

```text
C:\Unity\Match3LogueLike                 main human/merge workspace
C:\Unity\agents\match3-board             Board worker
C:\Unity\agents\match3-combat            Combat worker
C:\Unity\agents\match3-ui                UI worker
C:\Unity\agents\match3-scene             Scene worker
C:\Unity\agents\match3-verify            Verify worker
C:\Unity\agents\match3-tests             review/tests worker
```

Each worker uses `match3-parallel-agent` and Unity MCP stdio:

```text
uvx --from mcpforunityserver mcp-for-unity --transport stdio
```

Create initial worktrees with:

```powershell
powershell -ExecutionPolicy Bypass -File .agents/scripts/new-agent-task.ps1 -Lane combat -Task small-combat-poc -Goal "Describe the task goal"
powershell -ExecutionPolicy Bypass -File .agents/scripts/new-worker-worktree.ps1 -Lane combat -Task small-combat-poc -DryRun
powershell -ExecutionPolicy Bypass -File .agents/scripts/new-worker-worktree.ps1 -Lane combat -Task small-combat-poc
powershell -ExecutionPolicy Bypass -File .agents/scripts/start-codex-worker.ps1 -Task combat-small-combat-poc -PrintOnly
```

Run the real creation only after the main workspace is clean.

## Coordination Loop

1. Define success criteria.
2. Split lanes and identify high-conflict files.
3. Write explicit tasks with allowed paths, blocked paths, and verification.
4. Have workers return handoff blocks.
5. Run `validate-agent-branch.ps1` on each branch/worktree.
6. Run `prepare-agent-merge.ps1` before merging a worker branch.
7. Merge in dependency order:
   - Data/events first.
   - Domain logic second.
   - UI/tests last.
8. Run final Unity console/test check from one clean merge workspace with `match3-verify-agent`.
9. Use `show-agent-board.ps1` as the lightweight board until OrPAD is introduced.

## Decision Policy

If unclear, do not invent:

- Product/design uncertainty -> question.
- Architecture uncertainty -> question plus tradeoff.
- Conflict ownership uncertainty -> assign single-owner or ask.
- Test coverage uncertainty -> state residual risk.

Defaults for this project:

- SO `.asset` edits are Human-only or Data-worker single-owner during POC.
- UI workers may add localization keys in code, but table edits are a follow-up single-owner task.
- UI and Scene skills may be created now, but per-worker Editor instances are enabled only after verification becomes a measured bottleneck.
- POC results merge locally. Important gameplay or release-impact changes move to PR after the workflow stabilizes.
- Unity verification uses one clean merge workspace unless a worktree-specific Editor is explicitly assigned.

## Coordinator Output

Use this shape:

```text
Goal:
Recommended split:
Single-owner files:
Worker tasks:
Merge order:
Verification:
Tradeoffs:
Recommendation:
Open questions:
```
