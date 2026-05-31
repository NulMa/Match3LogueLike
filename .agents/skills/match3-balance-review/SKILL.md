---
name: match3-balance-review
description: Review Match3LogueLike balance numbers, economy, rarity, drop weights, combat pacing, run length, shop prices, rewards, HP carryover, swap count, or tuning proposals. Use when converting playtest observations into safe balance changes.
---

# Match3 Balance Review

Use this for numeric tuning and economy decisions. Do not invent final values without saying what must be measured.

## Inputs To Read

- `documents/dev/todo.md`
- `documents/dev/dev-plan.md`
- `documents/planning/game-design.md`
- `documents/planning/enemies.md`
- `documents/planning/relics.md`
- `documents/planning/modifiers.md`
- Relevant SO/config schemas and current default values.

## Metrics First

Prefer measured evidence:

- Run length: target Act 1 / full-run timing from docs.
- Combat length: turns, swaps, enemy attacks taken, damage per match.
- Economy: gold earned per node, shop affordability, potion pressure.
- Reward quality: pick rates, skip/no-brainer picks, tag convergence.
- Survival: HP lost per fight, rest frequency, Act transition HP.

## Review Questions

- Is the number in SO/config, not hardcoded?
- Does this change shorten or lengthen combat?
- Does it affect early, mid, or late run hardest?
- Does it improve decisions or only raise power?
- Could one build exploit it with multiplicative scaling?
- Can this be tested with one variable changed at a time?

## Output Shape

```text
Balance Verdict:
Current Evidence:
Risks:
Recommended Change:
Measurement Plan:
Implementation Scope:
Rollback:
```

## Defaults

- For uncertain changes, propose a small delta and a measurement plan.
- Keep temporary numbers explicitly labeled as provisional.
- Reject changes that require scene/prefab/SO asset edits unless a single owner is assigned.
- Avoid probability-distribution tests for balance. Prefer deterministic helper tests plus playtest metrics.

## References

- Slay the Spire GDC: metrics and balance loops, https://www.gdcvault.com/play/1025731/contactUs
- Slay the Spire GDC PDF, https://media.gdcvault.com/gdc2019/presentations/Giovannetti_Anthony_SlayTheSpire.pdf
- Unity Game Overrides A/B testing: isolate one variable per experiment and avoid overlapping tests, https://docs.unity.com/en-us/game-overrides/ab-testing
