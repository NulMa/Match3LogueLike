---
name: match3-special-tile-design
description: Design or review Match3LogueLike special tile mechanics such as bomb, rainbow, ice, curse, timed bomb, color seal, color flood, blockers, enemy-created tiles, and board intervention rules before Board/Combat implementation.
---

# Match3 Special Tile Design

Use this before adding a new tile type or enemy board intervention.

## Inputs To Read

- `documents/planning/game-design.md`
- `documents/dev/dev-plan.md`
- Board module notes and `BoardController`, `Gem`, `GemSpawner`, `MatchFinder`, `BoardSolver`.
- Combat/event contracts if tile effects produce damage, resources, statuses, or enemy actions.

## Design Checklist

- Trigger: match, adjacent match, countdown, swap, turn start/end, enemy action.
- Ownership: player-created, enemy-created, neutral, or relic-created.
- Board rules: can swap, can match, can fall, can be destroyed, blocks solver?
- Combat effect: resource, damage, shield, status, cleanse, or no combat effect.
- Recovery: what prevents unwinnable boards or infinite loops?
- Readability: visual state can fit portrait board cells.
- Pooling: no per-effect instantiation without pooling.

## Output Shape

```text
Tile Verdict:
Tile Definition:
- Trigger:
- Board behavior:
- Combat/event behavior:
- Counterplay:
- Visual/readability:

Architecture Impact:
- Board:
- Combat/EventBus:
- Data:
- UI/VFX:

Risks:
Test Plan:
```

## Defaults

- Board and Combat communicate through EventBus only.
- Add tile identity in Data/Core before Board behavior if shared.
- Prefer deterministic board tests for match, fall, solver, and recovery behavior.
- Reject tile rules that need scene/prefab edits unless a scene-owner task exists.
- Keep first versions mechanically clear; polish/VFX can come later.
