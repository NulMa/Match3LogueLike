---
name: match3-arch-review
description: Review Match3LogueLike code changes. Use before merging, after generated code, when touching EventBus boundaries, Unity UI, ScriptableObject data, gameplay logic, or suspected architecture/performance regressions.
---

# Match3 Architecture Review

Review for concrete regressions first. Findings should include file and line references.

## Required Checks

1. Direct dependency violations:
   - Board must not reference Combat.
   - Combat must not reference Board.
   - UI must not own authoritative game state.
2. Data layer:
   - `Match3.Data` must not add MonoBehaviour.
   - Tunable values should live in SO/config.
3. Performance:
   - No runtime `Find()` or `FindObjectOfType()`.
   - No LINQ, string concat, or `new` allocations in hot `Update()` paths.
   - Pooled objects for gems, particles, and damage text.
4. EventBus:
   - Subscribe/unsubscribe pairs exist.
   - Events do not introduce circular module coupling.
5. Localization:
   - UI text uses localization keys.

## Script

Run the bundled scanner from repo root:

```powershell
powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1
```

The script is a fast heuristic. Treat its output as review leads, not a complete proof.

## Response Shape

Use code-review order:

```text
Findings
- Severity: file:line - issue, impact, fix direction.

Open Questions
- ...

Verification
- Commands/tests run or skipped.
```

If no issues are found, say so and mention residual risk.
