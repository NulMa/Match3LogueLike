# Agent Handoff: combat / status-event-audit

Lane: combat
Branch/worktree: agent/combat/status-event-audit / C:/Unity/agents/Match3LogueLike-combat-status-event-audit
Files changed:
- Assets/_Project/Scripts/Combat/Skill/SkillExecutor.cs
- .agents/handoffs/20260530-210548-combat-status-event-audit.md

Behavior changed:
- Audited player-targeted status events. Combat already emits player-targeted StatusEffectEvent for poison/weakness applications and PlayerStatusChangedEvent snapshots for player status application, turn tick, and poison tick paths.
- Added the missing PlayerStatusChangedEvent snapshot after a PoisonCleanse skill actually reduces player poison stacks, so the player status panel can update immediately instead of waiting for the next turn/status tick.

Verification:
- [x] git status checked
- [x] path guard run: powershell -ExecutionPolicy Bypass -File .agents/scripts/test-agent-paths.ps1 -Task combat-status-event-audit
- [x] architecture scan run: powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1
- [ ] Unity MCP read_console checked, if relevant
- [ ] Unity tests run, if relevant

Known risks:
- SkillExecutor now duplicates CombatManager's PlayerStatusChangedEvent snapshot construction. This keeps the change narrow, but a future shared status projection helper would reduce drift if the event fields change.
- No test coverage was added in this worker because Assets/Tests is owned by another worker per task instructions.

Required follow-up:
- Tests worker should add regression coverage for PoisonCleanse emitting an immediate player status snapshot.
- Verify worker should run Unity MCP read_console and relevant PlayMode/EditMode checks after parallel branches merge.

Open questions:
- None blocking for Combat. For UI accuracy, PlayerStatusChangedEvent is the reliable full player-status snapshot; StatusEffectEvent remains a one-shot applied-effect signal and does not represent removal/expiration by itself.

Suggested next owner:
- tests-player-status-panel, then verify-player-status-panel
