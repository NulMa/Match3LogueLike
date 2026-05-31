---
name: match3-enemy-pattern-review
description: Design or review Match3LogueLike enemy, elite, boss, countdown, intent, phase, board-intervention, status, and counterplay patterns. Use before adding Act 2-3 enemies or connecting enemy actions to special tiles.
---

# Match3 Enemy Pattern Review

Use this for enemy concepts, elite/boss kits, and behavior audits.

## Inputs To Read

- `documents/planning/enemies.md`
- `documents/planning/game-design.md`
- Existing `EnemyData`, enemy actions, intent UI, and combat turn code.
- Relevant board/special tile docs when an enemy modifies gems.

## Review Lens

- Telegraph: player can see what is coming.
- Counterplay: player can respond through board, skill, defense, cleanse, or timing.
- Build pressure: counters one habit without invalidating an entire archetype.
- Pacing: countdown and damage fit target combat length.
- Board intervention: color seal, flood, curse, ice, or timed tiles are readable and reversible.
- Phase clarity: boss phase changes are visible and do not silently rewrite rules.

## Output Shape

```text
Pattern Verdict:
Enemy Kit:
- Role:
- Intent cycle:
- Board/combat interaction:
- Counterplay:

Risks:
Data Needed:
UI/Telegraph Needs:
Test Plan:
Cut/Keep:
```

## Defaults

- Prefer one signature mechanic per normal enemy.
- Elites may combine two pressures; bosses may add phase changes.
- Avoid enemies that only increase HP/damage.
- Avoid hard locks that can create unwinnable boards without a recovery rule.
- If intent cannot be shown clearly, redesign the pattern before implementation.

## References

- Slay the Spire-like intent systems work because enemy information and balance are designed together.
