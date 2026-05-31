# Match3LogueLike Agent Board

Updated: 2026-05-31

## Current Goal

Level 5: 반복 운영 가능한 다중 Codex 팀 workflow.

## Status

Orchestration POC is complete.

- Task manifests, worktree creation, worker startup prompts, path guard, branch validation, merge prep, Unity MCP checks, handoffs, and evidence capture all have working scripts.
- Combat, UI, tests, verify, and docs lanes have been exercised at least once.
- Completed POC task manifests are archived under `.agents/tasks/archive/`.
- Completed POC worktrees and agent branches have been removed after clean merge.
- No active worker task is currently assigned.
- `agent/docs/docs-poc` was a process-only POC branch. It was stale against `main`, recorded as abandoned, and removed.

## Current Board

```mermaid
flowchart LR
    ready["Team Workflow Ready"]
    clean["Main workspace clean"]
    archive["Completed tasks archived"]
    verify["Unity MCP evidence recorded"]
    next["Next: Phase 1 gate / Phase 2 planning"]

    ready --> clean
    ready --> archive
    ready --> verify
    ready --> next
```

## Completed POC Tasks

| Task | Lane | Outcome |
| --- | --- | --- |
| `docs-refresh-dev-todo` | docs | Merged to `main`; refreshed TODO/open question docs. |
| `tests-modifier-drop-coverage` | tests | Merged to `main`; deterministic `ItemDropSystem` coverage added. |
| `tests-reward-ui-coverage` | tests | Merged to `main`; reward UI regression coverage added. |
| `combat-skill-executor-phase2-audit` | combat | Merged to `main`; stale SkillExecutor TODO state clarified. |
| `combat-status-event-audit` | combat | Merged to `main`; player status snapshot emission reinforced. |
| `ui-player-status-panel` | UI | Merged to `main`; player status projection implemented without scene/prefab edits. |
| `tests-player-status-panel-coverage` | tests | Merged to `main`; player status panel coverage added. |
| `verify-player-status-panel-poc` | verify | Merged to `main`; Unity MCP and PlayMode evidence recorded. |
| `docs-docs-poc` | docs | Process POC only; abandoned as stale, no gameplay value. |

## Next Operating Step

Run the Phase 1 gate from the clean merge workspace:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .agents/scripts/show-agent-board.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File .agents/scripts/test-unity-mcp-stdio.ps1
```

Then choose one Phase 2 entry lane:

- Content/Data: Act 2 enemies, skills, relics, or special tile schema.
- Tests/Combat: representative Phase 2 `SkillExecutor` smoke tests.
- UI/Localization: `LocalizationManager` and key/table ownership workflow.
- Verify/Playtest: Act 1 runtime, gold/shop economy, swap count, and run-length measurement.

## Open Questions

- Phase 2 `ComputedSkill` fields: keep representative smoke tests as the default, or promote all fields to 1:1 tests?
- Tag bonus validation: split effective weight calculation into a deterministic testable helper before expanding drop systems?
- `ModifierRewardUI` unlock candidates: keep Inspector arrays until Phase 2 reward tables exist, or introduce a table adapter now?
- Relic drops: add a domain-specific `RelicDropSystem` on top of a shared weighted picker when relic content expands?
- Completed worktrees: default to remove after clean merge and evidence capture; create fresh worktrees for the next Phase 2 split.
