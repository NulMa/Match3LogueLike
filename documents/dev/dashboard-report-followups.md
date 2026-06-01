# Dashboard Report Follow-ups

Source report: `https://nulma.github.io/_dashboard/match3loguelike/2026-06-01t13-53-13z/`

Date reviewed: 2026-06-01

## Applied Now

- `SkillRewardSystem.PickUnlockCandidatesSeeded` now builds `HashSet<SkillData>` sets for owned, unlocked, and already-seen unlock candidates before shuffling.
- `ModifierRewardUI` now builds one blocked skill set from owned and reward-unlocked skills, plus one shown set, before creating unlock choice buttons.
- PlayMode coverage now asserts duplicate unlock candidates render once and owned/unlocked candidates remain hidden.

## Deferred

- Split `DamageNumberUI` into focused runtime feedback components.
  - Reason: The file currently owns damage text pooling plus audio, haptics, BGM, and first-combat guide logic. This is real architectural debt, but splitting it safely changes component lifetime and bootstrap behavior across scenes, so it should be a dedicated UI/runtime task with visual and PlayMode evidence.
  - Suggested task: `ui-runtime-feedback-component-split`.

- Extract procedural gem rendering from `Gem.cs`.
  - Reason: The report correctly identifies `Gem.cs` as carrying both game state and procedural view construction. Extracting `GemView` or `GemSpriteFactory` touches hot board visuals, pooling assumptions, and readability regressions. Do this as a board/view refactor with focused gem visual tests and a real BattleScreen capture pass.
  - Suggested task: `board-gem-view-factory-extraction`.

- Define and test runtime singleton lifetime policy.
  - Reason: `RuntimeInitializeOnLoadMethod` bootstraps are useful for scene-independent feedback, but the creation and cleanup policy is currently implicit. This needs a small architecture note plus PlayMode coverage for scene reload/destroy behavior before further singleton additions.
  - Suggested task: `runtime-singleton-lifetime-policy`.

- Remove dependency on global AI collaboration hook setup.
  - Reason: `hooks-guide.md` still describes global `~/.claude/settings.json` setup. This is not gameplay-critical and should be handled as a repo onboarding/docs task, not mixed with runtime fixes.
  - Suggested task: `docs-repo-local-hook-onboarding`.

## Not Applied

- No scene, prefab, ScriptableObject asset, package, or ProjectSettings edits were made for this report pass.
- No large UI file split was attempted in the same change as the reward filtering fix.
