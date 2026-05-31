---
name: match3-content-design-review
description: Propose, critique, rank, or approve Match3LogueLike relic, skill, modifier, reward, tag, rarity, or build-archetype ideas before implementation. Use when judging whether content is fun, distinct, readable, balanced enough to prototype, or worth cutting.
---

# Match3 Content Design Review

Use this before implementing relics, modifiers, skills, reward tables, build tags, or synergy packages.

## Inputs To Read

- `documents/planning/game-design.md`
- `documents/planning/relics.md`
- `documents/planning/modifiers.md`
- `documents/dev/open-questions-decisions.md`
- Existing `RelicData`, `SkillModifierData`, `SkillData`, and reward/drop code if implementation impact matters.

## Review Lens

Score every candidate on:

- Distinctness: not just a renamed existing effect.
- Choice pressure: creates a real tradeoff, not an obvious pick.
- Build direction: supports a tag/color/category without making one build mandatory.
- Board/combat fit: interacts with match-3 decisions or turn pressure, not only flat stats.
- Readability: can be explained in one card-sized UI sentence.
- Implementation cost: narrow Data/Combat/Roguelike/UI lane impact is preferred.
- Balance risk: runaway scaling, infinite loops, forced picks, or hard counters.

## Output Shape

```text
Verdict:
Candidates:
- Name / Type / Rarity / Tags / Effect / Cost or downside

Critique:
- Strength:
- Risk:
- Cut or keep:

Implementation Impact:
- Data:
- Combat/Roguelike:
- UI:
- Tests:

Open Questions:
```

## Defaults

- Prefer 3-5 strong candidates over long lists.
- Cut aggressively. A weak idea should become `Reject` or `Needs redesign`, not "maybe later".
- Cursed relics should be mixed-choice tradeoffs unless the design explicitly owns forced penalties.
- Modifiers should usually add power plus cost pressure.
- Avoid content that only increases damage, HP, or gold without changing a decision.

## References

- Slay the Spire GDC: metrics-driven design and balance, https://www.gdcvault.com/play/1025731/contactUs
- Slay the Spire GDC PDF, https://media.gdcvault.com/gdc2019/presentations/Giovannetti_Anthony_SlayTheSpire.pdf
- Unity Game Overrides A/B testing: test one variable at a time, https://docs.unity.com/en-us/game-overrides/ab-testing
