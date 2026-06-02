# Dashboard Report Follow-ups

Source report: `https://nulma.github.io/_dashboard/match3loguelike/2026-06-01t13-53-13z/`

Date reviewed: 2026-06-01

## Applied Now

- `SkillRewardSystem.PickUnlockCandidatesSeeded` now builds `HashSet<SkillData>` sets for owned, unlocked, and already-seen unlock candidates before shuffling.
- `ModifierRewardUI` now builds one blocked skill set from owned and reward-unlocked skills, plus one shown set, before creating unlock choice buttons.
- PlayMode coverage now asserts duplicate unlock candidates render once and owned/unlocked candidates remain hidden.
- `DamageNumberUI.cs` now owns only pooled floating combat text; runtime SFX, BGM, and first-combat guide projections live in focused UI feedback classes.
- `Gem.cs` now keeps gameplay-facing pooled gem state while an internal `GemView` helper owns child renderer construction, shine/highlight updates, special markers, and tile overlay visuals.
- Runtime feedback singletons now clear their static owner reference on destroy, with PlayMode coverage in `GeneratedBattleUiSmokeTests`.
- Runtime singleton lifetime policy is documented in `documents/dev/runtime-singleton-lifetime.md`.
- `documents/dev/hooks-guide.md` now documents repository-local hook source as the default and treats global settings only as a temporary pointer fallback.

## Deferred

- Split `DamageNumberUI` into focused runtime feedback components.
  - Status: first safe split completed for SFX, BGM, and first-combat guide classes.
  - Reason: Further splitting should wait for visual and audio ownership decisions, but the high-risk multi-class file is now separated.
  - Suggested task: `ui-runtime-feedback-component-split`.

- Extract procedural gem rendering from `Gem.cs`.
  - Status: first safe extraction completed with an internal `GemView` helper in `Gem.cs`.
  - Reason: Moving `GemView` to a separate file or extracting sprite factories should wait for a visual capture pass because it touches hot board visuals, pooling assumptions, and readability regressions.
  - Suggested task: `board-gem-view-factory-extraction`.

- Define and test runtime singleton lifetime policy.
  - Status: policy note added in `documents/dev/runtime-singleton-lifetime.md`; runtime feedback singleton destroy cleanup is covered by PlayMode smoke.
  - Reason: Additional scene reload coverage can wait until more runtime singletons are added or scene ownership changes.
  - Suggested task: `runtime-singleton-lifetime-policy`.

- Remove dependency on global AI collaboration hook setup.
  - Status: `documents/dev/hooks-guide.md` now documents repository-local hook source as the default and treats global settings only as a temporary pointer fallback.
  - Reason: Hook behavior should be reproducible from repository files instead of depending on user-global setup.
  - Suggested task: `docs-repo-local-hook-onboarding`.

## Not Applied

- No scene, prefab, ScriptableObject asset, package, or ProjectSettings edits were made for this report pass.
- No large UI file split was attempted in the same change as the reward filtering fix.
