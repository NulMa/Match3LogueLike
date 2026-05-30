# Match3LogueLike Agent Board

Updated: 2026-05-30

## Current Goal

Level 5: 반복 운영 가능한 다중 Codex 팀 workflow.

## Board

```mermaid
flowchart LR
    goal["Level 5 Team Workflow"]

    board["Coordinator Board<br/>show-agent-board.ps1"]
    docs["docs-refresh-dev-todo<br/>Docs lane<br/>Status: committed"]
    reward["tests-reward-ui-coverage<br/>Tests lane<br/>Status: ready"]
    drop["tests-modifier-drop-coverage<br/>Tests lane<br/>Status: ready"]
    combat["combat-skill-executor-phase2-audit<br/>Combat lane<br/>Status: ready"]

    q1["Question<br/>Phase 2 full tests vs smoke tests"]
    q2["Question<br/>Tag bonus deterministic API?"]
    q3["Question<br/>Unlock candidates: Inspector vs reward table"]
    q4["Question<br/>Relic drops: shared ItemDropSystem vs RelicDropSystem"]

    goal --> board
    board --> docs
    board --> reward
    board --> drop
    board --> combat

    docs --> q1
    drop --> q2
    reward --> q3
    combat --> q1
    combat --> q4
```

## Work Items

| Task | Lane | Owner Scope | Next Action |
| --- | --- | --- | --- |
| `docs-refresh-dev-todo` | docs | `documents/**`, `.agents/**` | Done locally in `c834102` |
| `tests-reward-ui-coverage` | tests | `Assets/Tests/**` | Add PlayMode tests for upgrade/unlock/no-modifier flows |
| `tests-modifier-drop-coverage` | tests | `Assets/Tests/**` | Add deterministic ItemDropSystem tests |
| `combat-skill-executor-phase2-audit` | combat | `Assets/_Project/Scripts/Combat/**`, `Assets/Tests/**` | Audit stale TODOs and propose focused Phase 2 coverage |

## Merge Order

```mermaid
flowchart TD
    A["docs-refresh-dev-todo"] --> B["tests-modifier-drop-coverage"]
    A --> C["tests-reward-ui-coverage"]
    B --> D["combat-skill-executor-phase2-audit"]
    C --> D
    D --> E["Unity MCP console + tests"]
```

## Commands

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .agents/scripts/show-agent-board.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File .agents/scripts/new-worker-worktree.ps1 -Lane tests -Task reward-ui-coverage
powershell -NoProfile -ExecutionPolicy Bypass -File .agents/scripts/new-worker-worktree.ps1 -Lane tests -Task modifier-drop-coverage
powershell -NoProfile -ExecutionPolicy Bypass -File .agents/scripts/new-worker-worktree.ps1 -Lane combat -Task skill-executor-phase2-audit
```

## Open Questions

- Phase 2 필드는 전부 단위 테스트 대상인가, 아니면 출시 핵심 효과만 smoke test로 묶을 것인가?
- 태그 보너스 검증을 확률 분포 테스트로 둘 것인가, 테스트 가능성을 위해 가중치 계산을 내부 API로 분리할 것인가?
- `ModifierRewardUI`의 해금 후보는 Inspector 고정 배열로 유지할 것인가, 런/맵/보상 테이블에서 주입할 것인가?
- 유물 드롭 가중치 시스템은 모디파이어와 같은 `ItemDropSystem`으로 통합할 것인가, 별도 `RelicDropSystem`으로 둘 것인가?
