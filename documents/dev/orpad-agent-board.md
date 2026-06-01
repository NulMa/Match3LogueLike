# Match3LogueLike Agent Board

Updated: 2026-06-01

## Current Goal

Level 5: 반복 운영 가능한 다중 Codex 팀 workflow.

## Status

Orchestration POC is complete. Phase 1 visual QA gates are closed, and Phase 2 kickoff work has started on `main`.

- Task manifests, worktree creation, worker startup prompts, path guard, branch validation, merge prep, Unity MCP checks, handoffs, and evidence capture all have working scripts.
- Combat, UI, tests, verify, and docs lanes have been exercised at least once.
- Completed POC task manifests are archived under `.agents/tasks/archive/`.
- Completed POC worktrees and agent branches have been removed after clean merge.
- No long-running worker task is currently assigned.
- `main` has local Phase 1/Phase 2 validation commits that are not yet pushed to `origin/main`.
- `agent/docs/docs-poc` was a process-only POC branch. It was stale against `main`, recorded as abandoned, and removed.

## Current Board

```mermaid
flowchart LR
    ready["Team Workflow Ready"]
    clean["Main workspace clean"]
    archive["Completed tasks archived"]
    verify["Unity MCP evidence recorded"]
    next["Next: Phase 2 content/data or localization lane"]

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
| `phase2-computed-skill-smoke-tests` | tests-combat | Merged to `main`; representative Phase 2 computed skill smoke coverage added, 11/11 PlayMode passed. |
| `phase2-board-special-combo-coverage` | board-tests | Merged to `main`; special combo regression coverage added, 6/6 PlayMode passed. |
| `phase2-board-intervention-smoke-tests` | board-tests | Merged to `main`; color seal duration/spawn exclusion and tile placement caps covered through MCP PlayMode. |
| `phase2-combat-board-intervention-event-tests` | combat-tests | Merged to `main`; enemy board-intervention actions covered as EventBus contract tests through MCP PlayMode. |
| `phase2-combat-composite-board-pattern-tests` | combat-tests | Merged to `main`; pre-turn and composite board-intervention patterns covered through MCP PlayMode. |
| `phase2-localization-key-coverage` | tests-ui | Merged to `main`; Phase 2 enemy intent/status localization keys covered through MCP EditMode. |
| `phase2-modifier-reward-choice-filter` | ui-tests | Merged to `main`; `ModifierRewardUI` choice filtering isolated and owned/unlocked candidate exclusion covered through MCP PlayMode. |
| `phase2-modifier-reward-injected-candidates` | ui-tests | Merged to `main`; EventBus adapter added for reward-table-driven unlock candidates with Inspector fallback. |
| `ui-phase2-reward-candidate-producer` | ui/roguelike-tests | Merged to `main`; `SaveCatalog` unlock candidate producer wired through `GameFlowController`, MCP EditMode/PlayMode passing. |
| `data-phase2-unlocked-skill-save` | data/roguelike-tests | Merged to `main`; reward-unlocked skills and their modifiers persist across SaveManager save/load, MCP EditMode passing. |
| `phase2-run-loop-smoke` | tests/verify | Merged to `main`; scene-level MapScreen -> BattleScreen -> reward -> MapScreen PlayMode smoke added, batchmode 1/1 passed. |

## Next Operating Step

Choose one narrow Phase 2 lane from the clean merge workspace:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .agents/scripts/show-agent-board.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File .agents/scripts/test-unity-mcp-stdio.ps1
```

Recommended Phase 2 entry lanes:

- Content/Data: Act 2 enemies, skills, relics, or special tile schema. Assign one owner before `.asset` edits.
- Board/Combat: new enemy-created blockers, seals, countdown tiles, or composite board interventions, preceded by focused rule tests.
- UI/Localization: `LocalizationManager` table ownership workflow and later Unity Localization Package migration.
- Rewards/UI: reward count and catalog composition tuning; `SaveCatalog` unlock candidate producer and unlocked skill save/load are now wired and covered.
- Verify/Playtest: full manual Act 1 runtime, gold/shop economy, swap count, and run-length measurement beyond the automated MapScreen -> BattleScreen -> reward -> MapScreen smoke.

## Open Questions

- Phase 2 `ComputedSkill` fields: keep representative smoke tests as the default, or promote all fields to 1:1 tests?
- `ModifierRewardUI` unlock candidates: catalog-driven producer is wired; reward count and catalog composition remain tuning follow-up.
- Relic drops: add a domain-specific `RelicDropSystem` on top of a shared weighted picker when relic content expands?
- Completed worktrees: default to remove after clean merge and evidence capture; create fresh worktrees for the next Phase 2 split.

## Resolved Questions

- Tag bonus validation: current deterministic behavior is covered by `ItemDropWeightTests.GetModifierWeight_AddsOwnedTagBonusDeterministically`; no helper extraction is needed until drop-system complexity grows.
