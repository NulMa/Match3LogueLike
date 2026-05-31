---
name: match3-playtest-analysis
description: Analyze Match3LogueLike playtest notes, run logs, gameplay observations, tester comments, screenshots, or balance metrics and convert them into prioritized product, balance, UX, and engineering follow-up tasks.
---

# Match3 Playtest Analysis

Use this after manual playtests or recorded runs. The goal is to turn noisy observations into decisions and task candidates.

## Inputs To Request Or Read

- Run duration and endpoint.
- Death/win node, Act, boss, enemy, HP, gold, relics, skills, modifiers.
- Pain points: confusion, boredom, no-brainer picks, unfair damage, UI misses.
- Notes from `documents/dev/dev-plan.md` Phase checklists.
- Current open questions in `documents/dev/open-questions-decisions.md`.

## Analysis Steps

1. Separate observation from interpretation.
2. Group issues by loop: board, combat, rewards, economy, map, UI, performance.
3. Mark whether each issue needs code, data tuning, content redesign, or another playtest.
4. Identify decisions that are now safe to make.
5. Produce narrow tasks with lane ownership.

## Output Shape

```text
Summary:
Observed Evidence:
Decisions Now Safe:
Top Issues:
- Severity / Lane / Evidence / Suggested fix / Verification
Balance Follow-up:
Content Follow-up:
Open Questions:
Next Playtest Script:
```

## Defaults

- Do not overfit one run. Label single-run findings as weak evidence.
- Repeated confusion is a UX/design problem, not player error.
- If a player reports "boring", identify the missing decision or pressure source.
- If a player reports "unfair", check intent visibility, telegraphing, and counterplay first.
- Prefer next-run experiment scripts over vague "playtest more" advice.
