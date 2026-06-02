# TODO

## 2026-06-02 Phase 2 player status short-label localization update

Applied:
- Player HUD status icon fallback labels now use `LocalizationManager.Get("status.short.*")` instead of direct literal characters.
- Added `status.short.*` keys to `en` and `ko` localization JSON for poison, bleed, burn, weakness, color seal, color flood, skill cost up, and unknown status.
- Added EditMode localization coverage and updated `PlayerStatusPanelTests` to expect localized fallback labels.

Verification:
- `dotnet build Match3.UI.csproj --no-restore`
- `dotnet build Match3.Tests.EditMode.csproj --no-restore`
- `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- `powershell -ExecutionPolicy Bypass -File .agents/scripts/test-localization-json.ps1`
- `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- `rg "FindObjectOfType|\\.Find\\(" Assets/_Project/Scripts/UI`
- Direct literal short-label regression scan
- `git diff --check -- Assets/_Project/Scripts/UI/Battle/PlayerHUDUI.cs Assets/Resources/localization/en.json Assets/Resources/localization/ko.json Assets/Tests/EditMode/LocalizationManagerRuntimeSmokeTests.cs Assets/Tests/PlayMode/PlayerStatusPanelTests.cs`

Skipped / pending:
- Unity MCP PlayMode `PlayerStatusPanelTests` and EditMode `LocalizationManagerRuntimeSmokeTests` are pending because MCP stdio currently times out during initialize (`.agents/evidence/20260602-163916-unity-mcp-stdio.md`).

Notes:
- This closes a code-only UI localization gap without touching scenes, prefabs, ScriptableObject assets, packages, ProjectSettings, or `.meta` files.
- Broader ScriptableObject-authored content localization remains a separate single-owner data/table task.

## 2026-06-01 Phase 2 kickoff update

Phase 1 visual QA gates are closed and Phase 2 has started on `main`.

Completed kickoff work:
- `67df11a`: broadened representative Phase 2 `SkillExecutorComputedSkillTests`.
- `d0aa966`: covered Phase 2 board special combos and removed stale board TODO wording.
- `fd6219e`: added board-side smoke coverage for color seals and enemy-created tile placement caps.
- `a7d2e6a`: added Combat EventBus contract coverage for enemy board-intervention actions.
- `b38e34a`: extended Combat coverage to pre-turn and composite board-intervention patterns.
- `ef93471`: added EditMode coverage for Phase 2 combat intent/status localization keys in `en` and `ko`.
- `afd2c06`: isolated `ModifierRewardUI` skill-choice filtering and covered owned/unlocked candidate exclusion.
- `6bd749e`: added `ModifierRewardCandidatesEvent` so reward-table producers can inject unlock candidates without UI knowing table details.
- `agent/phase2-reward-candidate-producer`: added deterministic catalog-driven unlock candidate generation and `GameFlowController` emission before the reward overlay displays choices.
- `agent/phase2-unlocked-skill-save`: persisted reward-unlocked skills and modifiers attached to those skills across SaveManager save/load.
- `agent/phase2-run-loop-smoke`: added a scene-level PlayMode smoke for MapScreen combat node selection, BattleScreen victory reward, return to MapScreen, HP carryover, visited node state, and save creation.
- Existing `ItemDropWeightTests` already cover deterministic tag-bonus weight behavior for `ItemDropSystem`.

Current recommended next lanes:
- Content/Data: design and data path for Act 2 enemies or enemy-created tile rules. Avoid `.asset` edits unless a single owner is assigned.
- Board/Combat: add new blocker, color seal, countdown, or enemy-created special tile variants only after a small rule/test plan.
- UI/Localization: define localization table ownership before broad key/table edits; current intent/status key coverage is in place.
- Rewards: unlock candidate producer now exists for `SaveCatalog` skills and reward-unlocked skills now survive save/load; reward count and catalog composition remain balance/content follow-up.
- Verify/Playtest: batchmode run-loop smoke now covers the core MapScreen -> BattleScreen -> reward -> MapScreen path; keep using Unity MCP stdio for open-Editor console/state evidence and batchmode for repeatable PlayMode evidence.

## 2026-06-02 Phase 2 decay tile countdown update

Applied:
- `SpawnBoardTileEvent` now carries optional `InitialCounter`.
- `BoardController` applies a positive `InitialCounter` to spawned `BoardTileType.Decay` tiles and keeps `_decayInitialTurns` as the default when no counter is provided.
- `CombatManager` now maps `SpawnDecayTile.SecondaryValue` to that initial counter.
- Existing `SpawnDecayTile` actions with `SecondaryValue = 0` keep the previous default countdown behavior.

Verification:
- `dotnet build Match3.Core.csproj --no-restore`
- `dotnet build Match3.Board.csproj --no-restore`
- `dotnet build Match3.Combat.csproj --no-restore`
- `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- `git diff --check`
- Unity MCP PlayMode `BoardInterventionSmokeTests`, `CombatBoardInterventionEventTests`: 16/16 passed, evidence `.agents/evidence/20260602-150110-unity-mcp-playmode.md`.

Notes:
- This is a code-only Act 2/3 enemy board-intervention hook; real enemy asset tuning still needs a single scene/data owner.
- Console showed test-runner/audio-listener and existing TMP obsolete warnings after the run; no compile errors were observed.

## 2026-06-02 Phase 2 board intervention status projection update

Applied:
- `SealGemColor` now emits player-facing `StatusEffectEvent` with `StatusEffectType.ColorSeal` in addition to the board-facing `GemColorSealedEvent`.
- `FloodGemColor` now emits player-facing `StatusEffectEvent` with `StatusEffectType.ColorFlood` in addition to the board-facing `GemConvertRequestEvent`.
- `PlayerHUDUI` already supports these projected status types, so no UI ownership or localization table changes were needed.

Verification:
- `dotnet build Match3.Combat.csproj --no-restore`
- `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- `git diff --check`
- Unity MCP PlayMode `CombatBoardInterventionEventTests`: 15/15 passed, evidence `.agents/evidence/20260602-151403-unity-mcp-playmode.md`.

Notes:
- This keeps Board/Combat communication on EventBus and keeps UI as projection-only.
- `PlayerStatusPanelTests` has a separate existing EnemyHUD intent fixture failure under the current MCP runs; the new Combat event contract is covered by `CombatBoardInterventionEventTests`.

## 2026-06-02 Phase 2 hostile tile regression coverage update

Applied:
- Added deterministic `BoardInterventionSmokeTests` coverage for existing `Cursed` tile removal damage.
- Added deterministic `BoardInterventionSmokeTests` coverage for adjacent `Ice` cracking when a neighboring gem is removed.
- No production board behavior, scenes, prefabs, ScriptableObject assets, package files, or ProjectSettings were changed for this slice.

Verification:
- `dotnet build Match3.Board.csproj --no-restore`
- `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- `git diff --check`

Skipped / pending:
- Unity MCP PlayMode `BoardInterventionSmokeTests` is pending because MCP stdio currently times out during initialize (`.agents/evidence/20260602-153123-unity-mcp-stdio.md`; earlier attempts `.agents/evidence/20260602-152704-unity-mcp-playmode.md`, `.agents/evidence/20260602-152741-unity-mcp-playmode.md`).
- Batchmode PlayMode was attempted, but Unity refused to open the same project while it is already open in the Editor (`.agents/evidence/20260602-152832-unity-playmode.md`).

Notes:
- This closes another code-only Phase 2 board-intervention regression gap at compile/static-check level.
- Verify lane should rerun the actual PlayMode fixture after Editor/MCP recovery.

## 2026-06-02 Phase 2 relic combat setup coverage update

Applied:
- Added `RelicCombatSetupEffectTests` for Phase 2 relic effects that feed combat startup.
- Covered `RelicManager` aggregation for `WeaknessImmunity`, `FirstTurnCostDown`, `LowHpDmgReduction`, `SkillResourceBonus`, `HealOnUnblockedDmg`, `BonusSwapInterval`, `GoldPerUnusedGem`, `StartResourceBonus`, `DotDoubleTick`, and `ColorCarryover`.
- Covered combat setup behavior for weakness immunity, first-turn cost reduction, low-HP incoming damage reduction, skill-use resource bonus, start resource bonus, unblocked-damage healing, bonus swap interval, unused-gem gold, double DoT ticking, and color carryover conversion requests.
- No production code, scenes, prefabs, ScriptableObject assets, package files, ProjectSettings, or `.meta` files were changed for this slice.

Verification:
- `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- `git diff --check`

Skipped / pending:
- Unity MCP PlayMode `RelicCombatSetupEffectTests` is pending because MCP stdio currently times out during initialize (`.agents/evidence/20260602-153738-unity-mcp-stdio.md`).

## 2026-06-02 Phase 2 relic reward duplicate filter update

Applied:
- `RelicDropSystem` now removes duplicate relic references from available reward pools.
- Added `ItemDropWeightTests` coverage so repeated relic references cannot produce duplicate reward choices.
- No scenes, prefabs, ScriptableObject assets, package files, ProjectSettings, or `.meta` files were changed.

Verification:
- `dotnet build Match3.Roguelike.csproj --no-restore`
- `dotnet build Match3.Tests.EditMode.csproj --no-restore`
- `git diff --check -- Assets/_Project/Scripts/Roguelike/ItemDropSystem.cs Assets/Tests/EditMode/ItemDropWeightTests.cs`

Skipped / pending:
- Unity MCP EditMode `ItemDropWeightTests` is pending because MCP stdio currently times out during initialize in this session.

## 2026-06-02 Phase 2 enemy special behavior contract coverage update

Applied:
- Added tests-only `EnemySpecialBehaviorTests`.
- Covered existing implemented behavior flags: `ReviveOnce`, `HealHalfDamageTaken`, `ShieldAbsorb`, `FleeAtThreshold`, `PierceShield`, `EscalatingAttacks`, `ReduceSkillGaugeOnAttack`, and `IceOuterOnEnter`.
- No production code, scenes, prefabs, ScriptableObject assets, package files, ProjectSettings, or `.meta` files were changed.

Verification:
- `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- `git diff --check -- Assets/Tests/PlayMode/EnemySpecialBehaviorTests.cs`

Skipped / pending:
- Unity MCP PlayMode `EnemySpecialBehaviorTests` is pending because MCP stdio currently times out during initialize in this session.

## 2026-06-02 Phase 2 computed skill residual contract coverage update

Applied:
- Added focused `SkillExecutorComputedSkillTests` coverage for under-covered implemented Phase 2 modifier paths.
- Covered `WeaknessStrike`, raw bleed, guaranteed `DoubleHeal` plus `HealMultiplier`, `HealOnBuff`, `SwapOnBuff`, `AttackBonusMult`, active `ComboBonus`, and `BurnPerDamage` event emission.
- No production code, scenes, prefabs, ScriptableObject assets, package files, ProjectSettings, or `.meta` files were changed for this slice.

Verification:
- `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- `git diff --check`

Skipped / pending:
- Unity MCP PlayMode `SkillExecutorComputedSkillTests` is pending because MCP stdio currently times out during initialize (`.agents/evidence/20260602-160304-unity-mcp-stdio.md`).

## 2026-06-02 Phase 2 reward unlock candidate lifecycle filter update

Applied:
- `ModifierRewardUI` now consumes injected unlock candidates as one-shot reward-screen data, preventing stale injected candidates from reappearing on later reward screens.
- Event `GiveRandomSkill` and shop skill inventory now use `SkillRewardSystem.PickUnlockCandidatesSeeded`, so reward-unlocked skills are not re-offered through event/shop routes.
- Added PlayMode coverage in `RewardOverlayTests`, `NodeOverlaySmokeTests`, and `ShopFlowSmokeTests`.
- No scenes, prefabs, ScriptableObject assets, package files, ProjectSettings, or `.meta` files were changed.

Verification:
- `dotnet build Match3.UI.csproj --no-restore`
- `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- `git diff --check`

Skipped / pending:
- Unity MCP PlayMode `RewardOverlayTests`, `NodeOverlaySmokeTests`, and `ShopFlowSmokeTests` are pending because MCP stdio currently times out during initialize (`.agents/evidence/20260602-160304-unity-mcp-stdio.md`).

## 2026-06-02 Phase 2 enemy action gem color guard update

Applied:
- `SealGemColor` and `FloodGemColor` enemy actions now guard GemColor payloads before emitting board-intervention EventBus events.
- Out-of-range values default to `GemColor.Red`.
- Added `CombatBoardInterventionEventTests` coverage for invalid Seal/Flood payloads.
- No scenes, prefabs, ScriptableObject assets, package files, ProjectSettings, or `.meta` files were changed.

Verification:
- `dotnet build Match3.Combat.csproj --no-restore`
- `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- `git diff --check`

Skipped / pending:
- Unity MCP PlayMode `CombatBoardInterventionEventTests` is pending because MCP stdio currently times out during initialize (`.agents/evidence/20260602-160304-unity-mcp-stdio.md`).

## 2026-06-02 Phase 2 buff duration runtime bridge update

Applied:
- `Mod_BuffDuration` now affects runtime behavior for the existing attack-bonus buff path instead of only writing an unused `ComputedSkill.BuffDurationBonus` field.
- `PlayerEntity` can carry a turn attack bonus across the configured number of future player-input resets.
- Added `SkillExecutorComputedSkillTests` coverage for current-turn application, one-turn carryover, and expiry.
- No scenes, prefabs, ScriptableObject assets, package files, ProjectSettings, or `.meta` files were changed.

Verification:
- `dotnet build Match3.Combat.csproj --no-restore`
- `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- `git diff --check`

Skipped / pending:
- Unity MCP PlayMode `SkillExecutorComputedSkillTests` is pending because MCP stdio currently times out during initialize (`.agents/evidence/20260602-161302-unity-mcp-stdio.md`).

## 2026-06-02 Phase 2 combat player debuff event contracts update

Applied:
- Added tests-only `CombatPlayerDebuffEventTests`.
- Covered Combat EventBus contracts for `PoisonAttack`, `WeakenAttack`, `WeakenPlayer`, and `IncreaseSkillCost`.
- The tests assert authoritative `PlayerStatusChangedEvent` snapshots and existing player-facing `StatusEffectEvent` emissions where applicable.
- No production code, scenes, prefabs, ScriptableObject assets, package files, ProjectSettings, or `.meta` files were changed for this slice.

Verification:
- `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- `git diff --check`

Skipped / pending:
- Unity MCP PlayMode `CombatPlayerDebuffEventTests` is pending because MCP stdio currently times out during initialize (`.agents/evidence/20260602-161302-unity-mcp-stdio.md`).

## 2026-06-02 Phase 2 gameflow reward completion guard update

Applied:
- `GameFlowController.OnRelicAcquired` now ignores stray or duplicate relic-acquired events when there is no pending victory reward completion.
- Pending reward HP/gold state is consumed once.
- Added `RewardOverlayTests` coverage for normal combat reward completion after `ModifierSelectedEvent` and elite reward completion after `RelicAcquiredEvent`.
- No scenes, prefabs, ScriptableObject assets, package files, ProjectSettings, or `.meta` files were changed.

Verification:
- `dotnet build Match3.UI.csproj --no-restore`
- `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- `git diff --check`

Skipped / pending:
- Unity MCP PlayMode `RewardOverlayTests` is pending because MCP stdio currently times out during initialize (`.agents/evidence/20260602-161302-unity-mcp-stdio.md`).

## 2026-06-02 Phase 2 rest node modifier application coverage update

Applied:
- Added no-asset `NodeOverlaySmokeTests` coverage for the rest-node upgrade path.
- The test uses in-memory `SkillData`, `ModifierLibrary`, and `Mod_DamageFlat`, clicks through the overlay, then verifies `RunState.AddModifier`, node completion, overlay hide, and gameplay input unblock.
- No production code, scenes, prefabs, ScriptableObject assets, package files, ProjectSettings, or `.meta` files were changed for this slice.

Verification:
- `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- `git diff --check`

Skipped / pending:
- Unity MCP PlayMode `NodeOverlaySmokeTests` is pending because MCP stdio currently times out during initialize (`.agents/evidence/20260602-161302-unity-mcp-stdio.md`).

## 2026-06-02 Phase 2 rest node empty modifier fallback update

Applied:
- Rest-node skill upgrade now handles the empty compatible-modifier branch with a localized message plus Exit and Back actions.
- Added `NodeOverlaySmokeTests` coverage that an incompatible modifier pool does not offer an invalid modifier, can complete the node through Exit, hides the overlay, and unblocks input.
- Added `node.rest.no_modifiers` to `en` and `ko` localization JSON.

Verification:
- `dotnet build Match3.UI.csproj --no-restore`
- `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- `powershell -ExecutionPolicy Bypass -File .agents/scripts/test-localization-json.ps1`
- `git diff --check`

Skipped / pending:
- Unity MCP PlayMode `NodeOverlaySmokeTests` is pending because MCP stdio currently times out during initialize (`.agents/evidence/20260602-162158-unity-mcp-stdio.md`).

## 2026-06-02 Phase 2 flood tiled-cell guard update

Applied:
- `GemConvertRequestEvent` now skips normal gems with tile overlays so color flood does not recolor hostile/blocker cells.
- Added `BoardInterventionSmokeTests` coverage for Rock, Ice, Cursed, and Decay cells preserving tile and color during a full-board flood request.

Verification:
- `dotnet build Match3.Board.csproj --no-restore`
- `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- `git diff --check`

Skipped / pending:
- Unity MCP PlayMode `BoardInterventionSmokeTests` is pending because MCP stdio currently times out during initialize (`.agents/evidence/20260602-162158-unity-mcp-stdio.md`).

## 2026-06-02 Phase 2 combat resource projection events update

Applied:
- `CombatSetup.StartResourceBonus` now emits `ResourceChangedEvent` after adding starting resources.
- `ReduceSkillGaugeOnAttack` now emits `ResourceChangedEvent` after attack and poison-attack gauge drain.
- Added EventBus contract coverage in `EnemySpecialBehaviorTests` and `RelicCombatSetupEffectTests`.

Verification:
- `dotnet build Match3.Combat.csproj --no-restore`
- `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- `git diff --check`

Skipped / pending:
- Unity MCP PlayMode `EnemySpecialBehaviorTests` and `RelicCombatSetupEffectTests` are pending because MCP stdio currently times out during initialize (`.agents/evidence/20260602-162158-unity-mcp-stdio.md`).

## 2026-06-02 Phase 2 save-load current node guard update

Applied:
- `SaveManager.Load` now restores current-node data using the clamped `RunManager.CurrentAct` instead of raw save data.
- Invalid negative current-node columns are ignored instead of indexing into the act map.
- Added EditMode coverage for out-of-range act restoration and invalid current-node column handling.

Verification:
- `dotnet build Match3.Roguelike.csproj --no-restore`
- `dotnet build Match3.Tests.EditMode.csproj --no-restore`
- `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- `git diff --check`

Skipped / pending:
- Unity MCP EditMode `SaveManagerPhase1SmokeTests` is pending because MCP stdio currently times out during initialize (`.agents/evidence/20260602-162922-unity-mcp-stdio.md`).

## 2026-06-02 Phase 2 shop price label localization update

Applied:
- Generated shop item price labels now use `LocalizationManager.Get("node.shop.item_price", item.Label, item.Price)`.
- Added `node.shop.item_price` to `en` and `ko` localization JSON.
- Updated shop smoke tests to derive expected button labels from the localization key.

Verification:
- `dotnet build Match3.UI.csproj --no-restore`
- `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- `dotnet build Match3.Tests.EditMode.csproj --no-restore`
- `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- `powershell -ExecutionPolicy Bypass -File .agents/scripts/test-localization-json.ps1`
- `git diff --check`

Skipped / pending:
- Unity MCP PlayMode `ShopFlowSmokeTests` and EditMode `LocalizationManagerRuntimeSmokeTests` are pending because MCP stdio currently times out during initialize (`.agents/evidence/20260602-162922-unity-mcp-stdio.md`).

## 2026-06-02 Phase 2 composite intent display value update

Applied:
- Enemy next-action projection now walks composite action arrays and resolves the first upcoming attack value.
- Buff followed by Attack now displays the buffed attack value instead of zero.
- Added `CombatBoardInterventionEventTests` coverage for the composite `EnemyCountdownChangedEvent` snapshot.

Verification:
- `dotnet build Match3.Combat.csproj --no-restore`
- `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- `git diff --check`

Skipped / pending:
- Unity MCP PlayMode `CombatBoardInterventionEventTests` is pending because MCP stdio currently times out during initialize (`.agents/evidence/20260602-162922-unity-mcp-stdio.md`).

## 2026-06-02 Phase 2 reward choice count config update

Applied:
- Added reward count fields to existing config schemas:
  - `ModifierDropConfig.ModifierChoiceCount`
  - `ModifierDropConfig.UnlockSkillChoiceCount`
  - `RelicDropConfig.RewardChoiceCount`
- `ModifierRewardUI` and `GameFlowController` now use these config values with default fallback count `3`.
- Added `RewardOverlayTests` coverage for modifier upgrade choice count, unlock candidate count, and relic reward choice count.
- No config `.asset`, scene, prefab, package, ProjectSettings, or `.meta` edits were made.

Verification:
- `dotnet build Match3.Data.csproj --no-restore`
- `dotnet build Match3.UI.csproj --no-restore`
- `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- `git diff --check`

Skipped / pending:
- Unity MCP PlayMode `RewardOverlayTests` is pending because MCP stdio currently times out during initialize (`.agents/evidence/20260602-153738-unity-mcp-stdio.md`).
- Existing config assets still need a single data/scene owner if non-default balance values are desired.

## 2026-06-02 Phase 2 item drop weighted picker helper update

Applied:
- Added internal shared weighted non-replacement picker logic in `ItemDropSystem.cs`.
- `ItemDropSystem.PickModifiers` and `RelicDropSystem.PickRelicsSeeded` now share the helper while preserving their public APIs.
- `PickModifiersSeeded` remains shuffle-based because it is a deterministic rest-node path rather than a weighted reward path.
- No scenes, prefabs, ScriptableObject assets, package files, ProjectSettings, or `.meta` files were changed.

Verification:
- `dotnet build Match3.Roguelike.csproj --no-restore`
- `dotnet build Match3.Tests.EditMode.csproj --no-restore`
- `git diff --check -- Assets/_Project/Scripts/Roguelike/ItemDropSystem.cs Assets/Tests/EditMode/ItemDropWeightTests.cs`

Skipped / pending:
- Unity MCP EditMode `ItemDropWeightTests` is pending because MCP stdio currently times out during initialize in this session.

## 2026-06-01 dashboard report follow-up

Reviewed dashboard report `2026-06-01t13-53-13z`.

Applied:
- Reward unlock candidate filtering was changed to use `HashSet<SkillData>` membership for owned, unlocked, and duplicate candidates.
- `ModifierRewardUI` now suppresses duplicate unlock buttons with a per-display `HashSet<SkillData>`.
- `DamageNumberUI.cs` was split so pooled combat text, SFX feedback, BGM feedback, and first-combat guide projection are in focused classes.
- `Gem.cs` now delegates child renderer construction and gem visual projection to an internal `GemView` helper while keeping pooled gameplay state in `Gem`.
- Runtime feedback singletons now clear stale static owner references on destroy and have PlayMode coverage.
- Generated Battle overlay layout now has PlayMode matrix coverage for 720x1280 and 1080x1920 bounds, no-overlap checks, and minimum button sizes.
- Direct BattleScreen exact-size captures now exist for 720x1280 and 1080x1920 using an auxiliary floating GameView; GemView colors and silhouettes are readable at both sizes.
- `BoardController` now applies a portrait-only runtime bottom-margin clamp so the BattleScreen board is lifted from its tight 720x1280 bottom placement without scene or prefab edits.
- `documents/dev/runtime-singleton-lifetime.md` defines runtime singleton ownership and verification policy.
- `documents/dev/hooks-guide.md` now documents repo-local hook source as the default and global registration only as a fallback pointer.

Deferred and recorded in `documents/dev/dashboard-report-followups.md`:
- Further visual/audio extraction after a BattleScreen visual capture pass.
- Moving `GemView` or sprite factories into separate files after board visual QA.
- Exact post-fix BattleScreen captures at 720x1280 and 1080x1920 for the final `0.395` bottom-margin clamp. Current Unity/MCP capture selection became unstable after repeated GameView resolution changes, so this needs a clean capture pass or Editor restart.
- Broader scene reload coverage for runtime singleton lifetime if more runtime singletons are added.

## 2026-06-02 Phase 2 board intervention update

Applied:
- Added `FloodGemColor` as a code-only enemy board-intervention action.
- `CombatManager` now emits `GemConvertRequestEvent` with a configured conversion count through the existing EventBus boundary.
- `BoardController` now supports converting multiple normal gems per request while preserving the existing default one-gem conversion behavior.
- `EnemyHUDUI` now renders localized color-flood intent labels, badges, and tooltip text.
- `en` and `ko` resource localization tables include the new flood intent keys.

Verification:
- `dotnet build Match3.Data.csproj --no-restore`
- `dotnet build Match3.Core.csproj --no-restore`
- `dotnet build Match3.Board.csproj --no-restore`
- `dotnet build Match3.Combat.csproj --no-restore`
- `dotnet build Match3.UI.csproj --no-restore`
- `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- `dotnet build Match3.Tests.EditMode.csproj --no-restore`
- `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- `powershell -ExecutionPolicy Bypass -File .agents/scripts/test-localization-json.ps1`
- Unity MCP PlayMode `BoardInterventionSmokeTests`, `CombatBoardInterventionEventTests`, `PlayerStatusPanelTests`: 18/18 succeeded, evidence `.agents/evidence/20260602-142704-unity-mcp-playmode.md`.
- Unity MCP EditMode `LocalizationManagerRuntimeSmokeTests`: 7/7 passed, evidence `.agents/evidence/20260602-142815-unity-mcp-editmode.md`.

Notes:
- `FloodGemColor` was appended to `EnemyActionType` to avoid shifting existing serialized enum values for current enemy assets.
- This unlocks another Act 2/3 enemy pattern route without touching scenes, prefabs, ScriptableObject assets, packages, or project settings.

## 2026-06-02 Phase 2 boss shield routing update

Applied:
- `BossShieldPhase` now routes all `EnemyEntity.TakeDamage` paths through boss shield absorption before normal shield and HP damage.
- Breaking boss shield starts the configured boss charge countdown.
- Overflow damage after shield break continues into boss HP.
- `SkillExecutor` now accepts an optional HP-damage callback; `CombatManager` uses it to run boss phase transition checks between multi-hit skill packets so newly initialized phase shields can absorb later hits.
- `AbsorbBossShield` now ignores non-positive damage and reports only breaks caused by the current damage packet.
- DOT, thorns/counterattack, gem-match damage, and skill damage now share the same boss shield routing because they all call `EnemyEntity.TakeDamage`.

Verification:
- `dotnet build Match3.Combat.csproj --no-restore`
- `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- `git diff --check`
- Unity MCP PlayMode `SkillExecutorComputedSkillTests`: 16/16 passed, evidence `.agents/evidence/20260602-144004-unity-mcp-playmode.md`.
- Unity MCP PlayMode `SkillExecutorComputedSkillTests`: 16/16 passed after all-damage routing, evidence `.agents/evidence/20260602-145704-unity-mcp-playmode.md`.

Notes:
- Console showed test-runner/audio-listener/TMP font fallback warnings after the all-damage routing run; no compile errors were observed.

## 2026-06-02 Phase 2 relic source update

Applied:
- Added `RelicDropSystem.ResolveRelicPool(RelicLibrary)` as the single code fallback point for `Resources.LoadAll<RelicData>("Relics")`.
- `GameFlowController` post-combat relic rewards now use injected `RelicLibrary` when assigned.
- `NodeOverlayManager` event-node random relic outcomes and shop relic inventory now use injected `RelicLibrary` when assigned.
- Existing `RelicDropSystem.PickRelicsSeeded` still filters null, owned, and cursed relics by default.

Verification:
- `dotnet build Match3.Roguelike.csproj --no-restore`
- `dotnet build Match3.UI.csproj --no-restore`
- `dotnet build Match3.Tests.EditMode.csproj --no-restore`
- `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
- `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
- `git diff --check`
- `rg "Resources\\.LoadAll<RelicData>" Assets/_Project/Scripts` now reports only the fallback in `ItemDropSystem.cs`.
- Unity MCP PlayMode `RewardOverlayTests`, `ShopFlowSmokeTests`, `NodeOverlaySmokeTests`: 19/19 passed, evidence `.agents/evidence/20260602-144830-unity-mcp-playmode.md`.
- Unity MCP EditMode `ItemDropWeightTests`: 7/7 passed, evidence `.agents/evidence/20260602-144908-unity-mcp-editmode.md`.

Notes:
- No `RelicLibrary` asset, scene, prefab, package, or ProjectSettings edits were made. Production scenes still use the Resources fallback until a single scene/data owner wires a library asset.
- Console showed TMP font fallback warnings and the known MCP stdio disposed-object log after tool invocations; no compile errors were observed and the console was cleared.

## 현재 우선순위

문서 갱신일: 2026-05-31

현재 중심은 신규 기능보다 **Phase 1 마감 검증, 플레이테스트 기준 확정, Phase 2 진입 작업 선택**이다. 병렬 에이전트 POC는 완료되었고, 관련 task manifest는 `.agents/tasks/archive/`로 이동했다.

### 1. Phase 1 게이트 확인

남은 작업:
- clean merge workspace에서 architecture scan 실행.
- Unity MCP stdio `read_console` 확인.
- 관련 PlayMode/EditMode 테스트 재실행.
- Phase 1 플레이테스트 체크리스트 결과 기록.

확인할 체크리스트:
- 1런 실측 시간이 15~20분 내외인가.
- Act 2 진입 시점에 빌드 방향성이 잡히는가.
- 스킬 게이지 충전·소비 사이클이 자연스러운가.
- 3택1 보상 선택이 고민되는가.
- 드롭 시너지 가중치가 체감되는가.
- 저장·불러오기 안정성이 충분한가.

### 2. 밸런스와 플레이테스트 확정

남은 작업:
- 스왑 데미지 수치 확정.
- 유물 드롭 가중치 확정.
- 상점 가격, 골드 획득량, 전투 길이 확정.
- Act 간 HP 이월 방식 확정.
- 스킬 업그레이드 방식 확정.

이 항목들은 자동화보다 플레이테스트 결과가 선행되어야 한다.

### 3. Phase 2 첫 작업 선택

후보:
- 콘텐츠/Data: Act 2~3 적, 엘리트, 보스, 스킬, 유물 확장.
- Board/Combat: 폭탄, 무지개, 얼음, 저주, 시한폭탄 등 특수 타일과 적 보드 개입.
- Tests/Combat: Phase 2 `ComputedSkill` 대표 효과 smoke test 보강.
- UI/Localization: `LocalizationManager`, localization key/table 운영 방식 정착.
- Remote/Data: Addressables, remote JSON, SO override 구조 설계.

권장 시작점:
- 플레이테스트가 먼저면 Verify lane에서 Phase 1 gate를 연다.
- 코드 확장이 먼저면 Tests/Combat lane에서 Phase 2 대표 효과 smoke test를 먼저 보강한다.
- 출시 기반을 먼저 잡을 경우 UI/Localization lane을 단일 owner로 연다.

### 4. 운영 정리

완료:
- 병렬 작업용 task manifest, worker worktree, path guard, branch validation, merge prep, handoff, evidence workflow POC.
- Combat/UI/Tests/Verify/Docs lane POC.
- 완료 task manifest archive 이동.
- 완료 worker worktree 및 agent branch 제거.
- stale `docs-docs-poc` branch/worktree 폐기.

남은 작업:
- Phase 2 split을 만들 때 active task manifest를 새로 생성.

---

## 완료된 것

- 보드 손맛 1차: 보석 기본 광택 루프.
- 보드 손맛 1차: 매치 성공 시 색 기반 짧은 폭발/파티클 연출.
- 출시 품질 목표 및 레퍼런스 문서 (`documents/dev/release-quality-goal.md`).
- 모디파이어 기획 문서 (`documents/planning/modifiers.md`).
- Phase 1 `Mod_` 클래스 + 에셋.
- Phase 2 `Mod_` 클래스 28개 + 에셋 42개 전체.
- `ComputedSkill` Phase 2 필드 추가.
- `SkillModifierData.CostIncrease` 필드 + `SkillInstance.Compute` 자동 합산.
- `SkillInstance`: `HealMultiplier` / `AttackBonusMultiplier` Compute 적용.
- 전투 후 모디파이어 보상 UI.
- 유물 보상 UI 1택.
- `ItemDropSystem` 모디파이어 드롭 가중치 시스템.
- `ItemDropSystem` category filtering, duplicate prevention, seeded pick 테스트.
- `ModifierRewardUI` upgrade, unlock, no-modifier completion flow 테스트.
- `SkillExecutor` Phase 2 stale TODO 정리.
- 플레이어 상태이상 패널 projection 및 테스트.
- `Shifting Prism` 유물 (`ColorCarryover`).
- `ChainCostReduction` 삭제.
- 스킬 코스트 x10.
- 스왑 데미지 기본 구현.
- 맵 노드 가중치 조정.
- 렌즈 유물 gem weight 2로 변경.

---

## 질문으로 남길 것

- Phase 2 필드는 전부 단위 테스트 대상인가, 아니면 출시 핵심 효과만 smoke test로 묶을 것인가?
- 태그 보너스 검증을 확률 분포 테스트로 둘 것인가, 테스트 가능성을 위해 가중치 계산을 내부 API로 분리할 것인가?
- `ModifierRewardUI`의 해금 후보는 Inspector 고정 배열로 유지할 것인가, 런/맵/보상 테이블에서 주입할 것인가?
- 유물 드롭 가중치 시스템은 모디파이어와 같은 `ItemDropSystem`으로 통합할 것인가, 별도 `RelicDropSystem`으로 둘 것인가?
- 완료 worktree는 clean merge와 evidence capture 후 제거한다. 예외가 필요하면 task manifest의 open question에 남긴다.

---

## Phase 2 remote data service / SO override foundation update

- Added `Assets/_Project/Scripts/Core/Remote/RemoteDataService.cs` with remote JSON, cache fallback, and default fallback priority.
- Added `Assets/_Project/Scripts/Core/Remote/RemoteConfigService.cs` for SDK-free feature flags and typed int/float/string remote config values.
- Added `Assets/_Project/Scripts/Core/Remote/SOOverrideSystem.cs` for runtime `EnemyData`, `SkillData`, `RelicData`, `ShopConfig`, `ModifierDropConfig`, and `RelicDropConfig` overrides.
- Enemy overrides cover `BaseHp` / `GoldDrop` by `EnemyData.name` or `EnemyName`.
- Skill overrides cover scalar combat values and gem weight bonus by `SkillData.name` or `SkillName`; `ResourceCost[]`, rarity, category, names, descriptions, icons, and modifier pools remain intentionally deferred.
- Relic overrides cover effect-safe `Value`, selected `SecondaryValue`, and `TargetColor` by `RelicData.name` or `RelicName`; cursed HP penalty secondary values remain closed to remote JSON for now.
- Shop overrides cover prices, potion heal percent, and shop item counts with clamping.
- Drop config overrides cover modifier/relic choice counts, weights, and tag bonus with clamping.
- Added `Assets/Tests/EditMode/RemoteDataServiceTests.cs` covering remote success, cache fallback, default fallback, matched-only enemy/skill/relic override, omitted-field preservation, invalid-value clamping, config document validation, and null target no-op.
- Added `Assets/Tests/EditMode/RemoteConfigServiceTests.cs` covering typed values, missing-key defaults, invalid JSON preservation, and overrides.
- Verified with temp linked SDK compiles, generated-project dotnet builds, architecture scan, localization JSON validation, banned API scan, and diff check.
- Unity runner rerun is pending because MCP stdio initialization still times out.

## Phase 2 remote content pipeline update

- Added `Assets/_Project/Scripts/Core/Remote/RemoteContentPipeline.cs` as an SDK-free bootstrap boundary over `RemoteDataService`, `RemoteConfigService`, and `SOOverrideSystem`.
- Added manifest/context/result DTOs for endpoint enabled state, remote URL, cache key, runtime targets, per-document source/error/applied count, total applied count, and aggregate error state.
- `ApplyAllAsync` applies in deterministic order: RemoteConfig, Enemy, Skill, Relic, Shop, Drop.
- Disabled endpoints and null runtime targets return no-op results; partial document failures do not stop later documents; cancellation propagates.
- Pipeline remote config fetch validates versioned documents before applying typed config values.
- Added `Assets/Tests/EditMode/RemoteContentPipelineTests.cs` covering single-document apply, full-order aggregation, disabled endpoint skip, null target no-op, partial failure continuation, cache fallback, default fallback, remote config validation, and cancellation.
- Hardened `RemoteConfigService` so public apply paths require `version` and replace omitted keys instead of leaving stale config values active.
- Changed enemy override applied counts to count actual fields changed rather than matched enemy rows.
- Changed pipeline remote caching so remote JSON is written to cache only after it applies at least one runtime change; unknown-id payloads no longer replace a known-good cache entry.
- Added `RemoteContentCompatibilityPolicy`; remote documents can declare `schemaVersion` and `minAppVersion`, and incompatible payloads fall back to cache/default before applying or replacing cache.
- Added tests for config version rejection, key replacement, cache-write opt out, no-cache-poison behavior, schema-version fallback, and minimum-app-version fallback.
- Verified the remote slice with temp linked SDK compile, `dotnet build Match3.Tests.EditMode.csproj --no-restore`, `dotnet build Match3.Core.csproj --no-restore`, architecture scan, localization JSON validation, banned API scan, and `git diff --check`.
- Unity EditMode rerun for `RemoteDataServiceTests`, `RemoteConfigServiceTests`, and `RemoteContentPipelineTests` is pending because MCP stdio initialization still times out (`.agents/evidence/20260602-171552-unity-mcp-stdio.md`).
- Unity `.meta` files are now present for the new remote scripts/tests; Unity EditMode rerun remains pending until MCP stdio recovers.

## 2026-06-02 Phase 2 remote script meta import update

- Recorded Unity-generated `.meta` files for the new Core/Remote scripts and Remote EditMode tests as `phase2-remote-script-meta-import`.
- This separates Unity import ownership from the code-only remote foundation task.
- Verified with meta file listing, `dotnet build Match3.Core.csproj --no-restore`, `dotnet build Match3.Tests.EditMode.csproj --no-restore`, architecture scan, and `git diff --check`.
- Unity EditMode rerun remains pending because MCP stdio initialization still times out (`.agents/evidence/20260602-171552-unity-mcp-stdio.md`).

## 2026-06-02 Phase 2 composite intent default buff preview update

- Fixed composite enemy intent preview so default `Buff -> Attack` uses the same `2x` multiplier as runtime enemy action execution.
- Added `CombatBoardInterventionEventTests.EnemyNextActionDisplaysDefaultBuffedSubActionAttackValue`.
- Verified with `dotnet build Match3.Combat.csproj --no-restore`, `dotnet build Match3.Tests.PlayMode.csproj --no-restore`, and architecture scan.
- Unity PlayMode rerun remains pending because MCP stdio initialization still times out (`.agents/evidence/20260602-172255-unity-mcp-stdio.md`).

## 2026-06-02 Phase 2 combat Unity null analyzer cleanup

- Replaced UnityEngine.Object null propagation/coalescing in `CombatManager` and `EnemyEntity` with explicit Unity null checks.
- This removed the recurring `UNT0007` / `UNT0008` warnings from generated-project Combat and PlayMode builds.
- Verified with targeted `rg` scan, `dotnet build Match3.Combat.csproj --no-restore`, `dotnet build Match3.Tests.PlayMode.csproj --no-restore`, and architecture scan.
- Unity PlayMode rerun remains pending because MCP stdio initialization still times out (`.agents/evidence/20260602-172939-unity-mcp-stdio.md`).

## 2026-06-02 Phase 2 remote manifest JSON validation update

- Added `RemoteContentManifestService` as the explicit parser/validator boundary for deployed remote manifest JSON.
- Added JSON metadata for `RemoteContentManifest` and `RemoteContentEndpoint`.
- Manifest JSON now requires `version`.
- Manifest validation checks `schemaVersion` and `minAppVersion` through `RemoteContentCompatibilityPolicy`.
- Enabled endpoints require both `remoteUrl` and `cacheKey`; disabled endpoints may omit both.
- Duplicate cache keys across enabled endpoints are rejected.
- Added `RemoteContentPipelineTests` coverage for compatible manifest parsing, missing version, incompatible schema/minimum app, missing enabled endpoint fields, and duplicate cache keys.
- Verified with `dotnet build Match3.Core.csproj --no-restore`, `dotnet build Match3.Tests.EditMode.csproj --no-restore`, temp linked compile, and architecture scan.
- Unity EditMode rerun remains pending because MCP stdio initialization still times out (`.agents/evidence/20260602-173459-unity-mcp-stdio.md`).

## 2026-06-02 Phase 2 remote manifest fetch bootstrap update

- Added `RemoteContentManifestBootstrapResult` to preserve manifest source/error plus the existing content apply aggregate.
- Added `RemoteContentPipeline.ApplyAllAsync(string manifestRemoteUrl, string manifestCacheKey, RemoteContentRuntimeContext, ...)`.
- Kept `ApplyManifestAsync(...)` as a compatibility wrapper over the new overload.
- Manifest fetch uses `RemoteDataService` remote -> cache -> default fallback with `RemoteContentManifestService` validation.
- Remote manifest JSON is not cached immediately. It is stored only when fetched from remote and delegated content apply has no errors.
- Remote manifest JSON is also withheld when an enabled endpoint fetched remote JSON but applied zero changes, because that endpoint payload would not be cached for later offline fallback.
- Invalid remote manifests can fall back to cached manifests.
- Invalid manifest without remote/cache/default fallback skips endpoint document fetches.
- Manifest bootstrap preserves detailed `RemoteContentManifestService` validation errors, such as missing `version`, in `RemoteContentManifestBootstrapResult.ManifestError`.
- Added EditMode tests for remote manifest fetch/apply, cache fallback, no-valid-manifest skip, clean-apply manifest cache write, content-error cache preservation, and cancellation propagation.
- Verified with `dotnet build Match3.Core.csproj --no-restore`, `dotnet build Match3.Tests.EditMode.csproj --no-restore`, architecture scan, and targeted banned API scan.
- Unity EditMode rerun remains pending because MCP stdio initialization still times out (`.agents/evidence/20260602-184119-unity-mcp-stdio.md`).

## 2026-06-02 Phase 2 interstitial ad policy remote-config update

- Added `InterstitialAdPolicy` as an SDK-free decision boundary for Phase 2 interstitial ad display.
- Policy checks ad-removal state before allowing any ad trigger.
- Policy reads `RemoteConfigService` keys for global enable, run-end enable, battle-return enable, battle-return frequency, and minimum interval seconds.
- Run-end interstitials can be enabled independently from battle-return frequency.
- Battle-return interstitials require the configured battle count threshold.
- Added PlayMode tests covering ad-removal suppression, remote global disable, minimum interval, remote frequency, per-trigger disable, and invalid remote value clamping.
- Verified with `dotnet build Match3.Ads.csproj --no-restore`, `dotnet build Match3.Tests.PlayMode.csproj --no-restore`, and architecture scan.
- Unity PlayMode rerun remains pending because MCP stdio initialization still times out (`.agents/evidence/20260602-174054-unity-mcp-stdio.md`).

## 2026-06-02 Phase 2 enemy weakness reapply strength guard update

- `EnemyEntity.ApplyWeakness` now keeps the stronger weakness percent when weakness is reapplied.
- Reapplied weakness still extends the existing duration.
- Added `SkillExecutorComputedSkillTests.EnemyWeakness_ReapplyStrongerPercentUpgradesAndExtendsDuration`.
- Verified with `dotnet build Match3.Combat.csproj --no-restore`, `dotnet build Match3.Tests.PlayMode.csproj --no-restore`, and architecture scan.
- Unity PlayMode rerun remains pending because MCP stdio initialization still times out (`.agents/evidence/20260602-174054-unity-mcp-stdio.md`).

## 2026-06-02 Phase 2 event node localization key fallback update

- Added optional `EventData.TitleKey` and `EventData.DescriptionKey`.
- Added optional `EventData.EventChoice.LabelKey`.
- `NodeOverlayManager.BuildEvent` now resolves localization keys first for authored event title, description, and choice labels.
- Existing literal EventData fields remain fallback values for current assets and missing keys.
- Added `NodeOverlaySmokeTests.EventDataUsesLocalizationKeysWithLiteralFallbackCompatibility` using existing `node.event.*` keys.
- Verified with `dotnet build Match3.Data.csproj --no-restore`, `dotnet build Match3.UI.csproj --no-restore`, `dotnet build Match3.Tests.PlayMode.csproj --no-restore`, architecture scan, and targeted literal-projection rg scan.
- Unity PlayMode rerun remains pending because MCP stdio initialization still times out (`.agents/evidence/20260602-174458-unity-mcp-stdio.md`).

## 2026-06-02 Phase 2 ad manager EventBus interstitial gate update

- Added SDK-free `AdManager` over existing `RunEndEvent` plus a new precise `BattleReturnedToMapEvent` contract.
- Added injectable `IInterstitialAdGateway`, `IAdEntitlementProvider`, and `IAdClock` seams for package-free tests and later AdMob/IAP wiring.
- Added `BattleReturnedToMapEvent` to the existing Core node-completion event file.
- `GameFlowController.OnRelicAcquired` emits `BattleReturnedToMapEvent` for combat, elite, and boss nodes after reward completion and before map load.
- `RunEndEvent(IsVictory=true)` is ignored by `AdManager` to avoid showing an interstitial before reward flow.
- `BattleReturnedToMapEvent` increments battle-return count and gates through `InterstitialAdPolicy`.
- `RunEndEvent(IsVictory=false)` can request a run-ended interstitial through the same policy gate.
- Counters and last-show time reset only after the gateway is ready and `Show()` succeeds.
- Added `AdManagerTests` for battle-return wait, non-battle node completion ignore, ad-removal suppression, run-ended display, and failed show counter retention.
- Verified with `dotnet build Match3.Core.csproj --no-restore`, `dotnet build Match3.UI.csproj --no-restore`, `dotnet build Match3.Ads.csproj --no-restore`, `dotnet build Match3.Tests.PlayMode.csproj --no-restore`, architecture scan, and targeted banned API scan.
- Unity PlayMode rerun remains pending because MCP stdio initialization still times out (`.agents/evidence/20260602-174952-unity-mcp-stdio.md`).

## 2026-06-02 Phase 2 enemy DOT reapply strength guard update

- `EnemyEntity.ApplyPoison` now preserves combined stacks while upgrading per-stack damage to the stronger reapplied value.
- `EnemyEntity.ApplyBleed` now preserves combined stacks while upgrading per-stack damage to the stronger reapplied value.
- Added `SkillExecutorComputedSkillTests` coverage for stronger poison and bleed reapply tick damage.
- Verified with `dotnet build Match3.Combat.csproj --no-restore`, `dotnet build Match3.Tests.PlayMode.csproj --no-restore`, and architecture scan.
- Unity PlayMode rerun remains pending because MCP stdio initialization still times out (`.agents/evidence/20260602-174952-unity-mcp-stdio.md`).

## 2026-06-02 Phase 2 modifier reward test localization expectation update

- `RewardOverlayTests.ModifierRewardUsesLocalizedUpgradeLabel` now derives its expected upgrade label through `LocalizationManager.Get("modifier_reward.upgrade_skill", "Strike")`.
- Removed the hardcoded `"Upgrade: Strike"` expectation from `RewardOverlayTests`.
- Verified with `dotnet build Match3.Tests.PlayMode.csproj --no-restore`, targeted hardcoded-label rg scan, and `git diff --check`.
- Unity PlayMode rerun remains pending because MCP stdio initialization still times out (`.agents/evidence/20260602-174952-unity-mcp-stdio.md`).

## 2026-06-02 Phase 2 ad-removal entitlement provider update

- Added `PlayerPrefsAdEntitlementProvider` for persisted ad-removal state.
- `AdManager` now defaults to `PlayerPrefsAdEntitlementProvider.Instance` when no entitlement provider is injected.
- Later IAP purchase/restore callbacks can call `SetAdsRemoved(true)` without changing the ad policy gate.
- Added `AdEntitlementProviderTests.PlayerPrefsAdEntitlementProvider_PersistsAdsRemovedState`.
- Verified with `dotnet build Match3.Ads.csproj --no-restore`, `dotnet build Match3.Tests.PlayMode.csproj --no-restore`, and architecture scan.
- Unity PlayMode rerun remains pending because MCP stdio initialization still times out (`.agents/evidence/20260602-175642-unity-mcp-stdio.md`).

## 2026-06-02 Phase 2 interstitial frequency cap policy update

- Added RemoteConfig keys `ads.interstitial.session_cap` and `ads.interstitial.daily_cap`.
- `InterstitialAdPolicy` now blocks interstitials when session or daily shown counts reach configured caps.
- Defaults match the BM document: session cap 2, daily cap 5.
- Added `IAdDateProvider`, `IAdImpressionStore`, and `PlayerPrefsAdImpressionStore`.
- `AdManager` now sends session count and persisted daily count into `InterstitialAdPolicy`.
- Successful gateway show increments session count and daily persisted count.
- Added policy and manager coverage for session cap, daily cap, persisted daily count, and invalid cap clamping.
- Verified with `dotnet build Match3.Ads.csproj --no-restore`, `dotnet build Match3.Tests.PlayMode.csproj --no-restore`, architecture scan, and targeted banned API scan.
- Unity PlayMode rerun remains pending because MCP stdio initialization still times out (`.agents/evidence/20260602-180053-unity-mcp-stdio.md`).

## 2026-06-02 Phase 2 run-completed interstitial contract update

- Added `RunCompletedEvent` as the precise final run completion EventBus contract for Ads.
- `RunManager.CompleteCurrentNode` now emits `RunCompletedEvent(IsVictory = true)` when the final boss completes the run.
- `AdManager` subscribes to `RunCompletedEvent` and routes final run victory through the existing run-ended interstitial policy gate.
- `AdManager` still ignores `RunEndEvent(IsVictory = true)` so ordinary battle victory does not show an interstitial before the reward flow returns to the map.
- `AdManager` suppresses same-flow `BattleReturnedToMapEvent` after `RunCompletedEvent`, preventing permissive remote config from producing duplicate terminal-boss interstitial attempts.
- `RunStartedEvent` resets that suppression flag and the battle-return counter for the next run.
- Added `AdManagerTests.RunCompletedVictory_RequestsRunEndedInterstitial`.
- Added `AdManagerTests.RunCompletedVictorySuppressesSameFlowBattleReturnInterstitial`.
- Added `AdManagerTests.RunStartedResetsRunCompletedBattleReturnSuppression`.
- Verified with `dotnet build Match3.Core.csproj --no-restore`, `dotnet build Match3.Roguelike.csproj --no-restore`, `dotnet build Match3.Ads.csproj --no-restore`, `dotnet build Match3.Tests.PlayMode.csproj --no-restore`, architecture scan, and targeted banned API scan.
- Unity PlayMode rerun remains pending because MCP stdio initialization still times out (`.agents/evidence/20260602-181128-unity-mcp-stdio.md`).

## 2026-06-02 Phase 2 banner ad policy boundary update

- Added `BannerAdPolicy` as the SDK-free banner decision boundary.
- Policy reads RemoteConfig keys `ads.banner.enabled`, `ads.banner.show_on_main_menu`, and `ads.banner.show_on_map`.
- Policy suppresses banners when ad removal is active.
- Policy allows `MainMenu` and `Map` placements by default and always suppresses `Battle`.
- Added injectable `IBannerAdGateway` for later AdMob package wiring.
- Added `AdManager.ConfigureRemoteConfig(RemoteConfigService)` so later boot/Firebase wiring can bind interstitial and banner policies to the same shared config instance.
- `AdManager` shows map banners on `RunStartedEvent` and `BattleReturnedToMapEvent`.
- Added `NodeSelectedEvent.StartsBattle`, emitted by `RunManager.SelectNode`.
- `AdManager` hides banners only when `NodeSelectedEvent.StartsBattle` is true, so shop/event/rest map overlays keep the map banner visible.
- Same-flow battle return after `RunCompletedEvent` remains suppressed, so final boss completion does not restore a map banner through that event path.
- Added `BannerAdPolicyTests`.
- Added `AdManagerTests` coverage for map banner show, battle-node hide, non-battle-node banner retention, battle-return restore, ad-removal suppression, and run-completed battle-return suppression.
- Verified with `dotnet build Match3.Core.csproj --no-restore`, `dotnet build Match3.Roguelike.csproj --no-restore`, `dotnet build Match3.Ads.csproj --no-restore`, `dotnet build Match3.Tests.PlayMode.csproj --no-restore`, architecture scan, and targeted banned API scan.
- Unity PlayMode rerun remains pending because MCP stdio initialization still times out (`.agents/evidence/20260602-182035-unity-mcp-stdio.md`).

## 2026-06-02 Phase 2 Act 3 Mirror/DemonKing action contract update

- Added tests-only coverage for `MirrorAttack`.
- Added tests-only coverage for `MirrorDefense`.
- Added tests-only coverage for `DemonKingCombo` first and second non-board patterns.
- Mirror tests use computed skill modifiers, proving the action paths read `SkillInstance.Compute()` rather than raw `SkillData` fields.
- Mirror fallback tests preserve default damage/shield behavior when the matching player skill category is absent.
- DemonKing pattern 1 now has coverage for attack damage, player damage event, enemy shield, and combo-index advance.
- DemonKing pattern 2 now has coverage for charge multiplier, player weakness event/snapshot, and absence of board-spawn events.
- Verified with `dotnet build Match3.Combat.csproj --no-restore`, `dotnet build Match3.Tests.PlayMode.csproj --no-restore`, architecture scan, and targeted banned API scan.
- Unity PlayMode rerun remains pending because MCP stdio initialization still times out (`.agents/evidence/20260602-182701-unity-mcp-stdio.md`).

## 2026-06-02 Phase 2 ad-removal purchase/restore bridge update

- Added `IAdRemovalPurchaseGateway` as the SDK-free purchase/restore boundary for later Unity IAP wiring.
- Added `IAdRemovalEntitlementStore` and made `PlayerPrefsAdEntitlementProvider` implement it.
- Added `AdRemovalPurchaseService` plus `AdManager.TryPurchaseAdRemoval` and `TryRestoreAdRemoval`.
- Successful purchase/restore marks ads removed, hides the active banner immediately, and suppresses later interstitial/banner decisions through the existing policy gates.
- Failed or not-ready purchase/restore does not mutate entitlement.
- Added `AdManagerTests` coverage for purchase success, purchase failure, purchase not-ready, restore success, and restore failure.
- Verified with `dotnet build Match3.Ads.csproj --no-restore`, `dotnet build Match3.Tests.PlayMode.csproj --no-restore`, architecture scan, targeted Unity IAP/banned API scan, and diff check.
- Unity PlayMode rerun remains pending because MCP stdio initialization still times out (`.agents/evidence/20260602-184706-unity-mcp-stdio.md`).

## 2026-06-02 Phase 2 Act 2 enemy special behavior residual contract update

- Added tests-only coverage for `SelfHealUnblockedDmg`.
- Added tests-only coverage for `HealWithPlayerHeal`.
- Added tests-only coverage for `BonusDmgVsShield`.
- Added tests-only coverage for `PoisonReflectOnHit`.
- Added deterministic in-memory `EnemyData.BonusDmgMultiplier` setup in `EnemySpecialBehaviorTests`.
- No combat production code, scenes, prefabs, ScriptableObject assets, package files, ProjectSettings, or `.meta` files were changed.
- Verified with `dotnet build Match3.Combat.csproj --no-restore`, `dotnet build Match3.Tests.PlayMode.csproj --no-restore`, architecture scan, targeted behavior scan, and diff check.
- Unity PlayMode rerun remains pending because MCP stdio initialization still times out (`.agents/evidence/20260602-184706-unity-mcp-stdio.md`).

## 2026-06-02 Phase 2 half-HP tile spawner one-shot update

- `SpawnTilesAtHalfHp` now consumes a one-shot trigger inside `EnemyEntity`.
- `EnemyEntity.Initialize` resets that consumed state for each enemy instance.
- `CombatManager` now emits the half-HP `SpawnBoardTileEvent` only through `EnemyEntity.TryConsumeHalfHpTileSpawn`.
- Added `CombatBoardInterventionEventTests.EnemyTurnWithHalfHpTileSpawnerEmitsOnlyOnceBelowThreshold`.
- Verified with `dotnet build Match3.Combat.csproj --no-restore`, `dotnet build Match3.Tests.PlayMode.csproj --no-restore`, architecture scan, Combat direct Board-reference scan, Combat banned Find API scan, and diff check.
- Unity PlayMode rerun remains pending because MCP stdio initialization still times out (`.agents/evidence/20260602-185628-unity-mcp-stdio.md`).

## 2026-06-02 Phase 2 player debuff reapply strength guard update

- `PlayerEntity.ApplyEnemyWeakness` now preserves the stronger weakness percent on reapply.
- Player weakness duration now extends additively on reapply, matching the enemy-side weakness contract.
- Added direct tests for weaker reapply preserving stronger weakness and stronger reapply upgrading weakness.
- Added a skill-cost reapply regression confirming weaker/shorter skill-cost pressure does not overwrite stronger/longer state.
- Verified with `dotnet build Match3.Combat.csproj --no-restore`, `dotnet build Match3.Tests.PlayMode.csproj --no-restore`, architecture scan, Combat banned Find API scan, and diff check.
- Unity PlayMode rerun remains pending because MCP stdio initialization still times out (`.agents/evidence/20260602-185628-unity-mcp-stdio.md`).

## 2026-06-02 Phase 2 Ads dotnet verification visibility update

- `Match3.Ads.csproj` now includes `AdManager.cs`, `BannerAdPolicy.cs`, and `InterstitialAdPolicy.cs` while MCP/editor refresh is unavailable.
- `Match3.Tests.PlayMode.csproj` now includes `AdEntitlementProviderTests.cs`, `AdManagerTests.cs`, `BannerAdPolicyTests.cs`, and `InterstitialAdPolicyTests.cs`.
- Fixed `AdManagerTests.CreateManager` to accept `IAdDateProvider`, so the sequence date-provider regression compiles when Ads tests are actually included.
- Re-ran Ads and PlayMode builds after the include fix; both now pass with 0 warnings and 0 errors.
- Note: root `.csproj` files are Unity-generated and should be rechecked after Editor/MCP project refresh recovers.
- Unity PlayMode rerun remains pending because MCP stdio initialization still times out (`.agents/evidence/20260602-185628-unity-mcp-stdio.md`).

## 2026-06-02 Phase 2 Remote manifest endpoint normalization update

- Enabled manifest endpoint `RemoteUrl` and `CacheKey` values are now trimmed during validation.
- Duplicate enabled cache-key detection now uses the normalized cache key, so whitespace variants are rejected instead of becoming separate cache entries.
- Added `RemoteContentPipelineTests` coverage for endpoint trimming and duplicate detection after trim.
- Verified with `dotnet build Match3.Core.csproj --no-restore`, `dotnet build Match3.Tests.EditMode.csproj --no-restore`, architecture scan, and diff check.
- Unity EditMode rerun remains pending because MCP stdio initialization still times out (`.agents/evidence/20260602-190723-unity-mcp-stdio.md`).

## 2026-06-02 Phase 2 final boss reward reentry guard update

- Act 3 boss completion now emits only `RunCompletedEvent(IsVictory=true)` after the final relic reward is consumed.
- Removed the second ordinary victory `RunEndEvent` from final run completion, preventing `GameFlowController` and `ModifierRewardUI` from re-entering reward flow after final boss completion.
- Added `RewardOverlayTests.GameFlowFinalBossRelicRewardCompletesRunWithoutRewardReentry`.
- Verified with `dotnet build Match3.Core.csproj --no-restore`, `dotnet build Match3.Roguelike.csproj --no-restore`, `dotnet build Match3.UI.csproj --no-restore`, `dotnet build Match3.Tests.PlayMode.csproj --no-restore`, architecture scan, and diff check.
- Unity PlayMode rerun remains pending because MCP stdio initialization still times out (`.agents/evidence/20260602-190723-unity-mcp-stdio.md`).

## 2026-06-02 Phase 2 boss completion save persistence update

- Boss node completion now saves before returning from the boss branch.
- Act 1/2 boss completion persists the advanced act, cleared current node, refreshed available nodes, earned gold, and visited boss.
- Final boss completion persists the terminal visited boss state before `RunCompletedEvent`.
- Added `SaveManagerPhase1SmokeTests` coverage for Act boss advancement persistence and final boss terminal persistence.
- Verified with `dotnet build Match3.Roguelike.csproj --no-restore`, `dotnet build Match3.Tests.EditMode.csproj --no-restore`, architecture scan, banned Find API scan, and diff check.
- Unity EditMode rerun remains pending because MCP stdio initialization still times out (`.agents/evidence/20260602-191716-unity-mcp-stdio.md`).

## 2026-06-02 Phase 2 modifier reward candidate ordering update

- `ModifierRewardUI` now defers victory skill-choice display by one frame so all `RunEndEvent` subscribers can finish.
- This removes subscription-order dependency when `GameFlowController` emits catalog-driven `ModifierRewardCandidatesEvent` during the same victory event.
- Pending deferred display is cancelled on disable.
- Added `RewardOverlayTests.GameFlowCatalogUnlockCandidatesDoNotDependOnSubscriptionOrder`.
- Verified with `dotnet build Match3.UI.csproj --no-restore`, `dotnet build Match3.Tests.PlayMode.csproj --no-restore`, architecture scan, banned Find API scan, and diff check.
- Unity PlayMode rerun remains pending because MCP stdio initialization still times out (`.agents/evidence/20260602-191716-unity-mcp-stdio.md`).

## 2026-06-02 Phase 2 player board-status projection expiry update

- `PlayerHUDUI` now listens for `TurnEndedEvent`.
- Projected `ColorSeal` icons tick down and clear when their projected duration reaches zero.
- Projected `ColorFlood` icons clear on the next turn end because flood is a transient board conversion.
- Added `PlayerStatusPanelTests` coverage for color seal tick/clear and color flood clear.
- Verified with `dotnet build Match3.UI.csproj --no-restore`, `dotnet build Match3.Tests.PlayMode.csproj --no-restore`, architecture scan, banned Find API scan, and diff check.
- Unity PlayMode rerun remains pending because MCP stdio initialization still times out (`.agents/evidence/20260602-192053-unity-mcp-stdio.md`).

## 2026-06-02 Phase 2 RemoteConfig empty cache contract update

- Valid empty RemoteConfig documents now replace cached config even when they apply zero key values.
- Manifest caching now treats a successful RemoteConfig endpoint with zero applied values as cache-safe.
- SO override endpoints keep the existing no-cache-poison behavior when remote content applies zero target overrides.
- Added direct fallback coverage proving a valid empty RemoteConfig replaces stale cached flags.
- Added manifest bootstrap coverage proving the remote manifest and zero-value RemoteConfig are cached together.
- Verified with `dotnet build Match3.Core.csproj --no-restore`, `dotnet build Match3.Tests.EditMode.csproj --no-restore`, architecture scan, Core banned Find API scan, and diff check.
- Unity EditMode rerun remains pending because MCP stdio initialization still times out (`.agents/evidence/20260602-192804-unity-mcp-stdio.md`).

## 2026-06-02 Phase 2 RemoteConfig ApplyJson compatibility update

- Added `RemoteConfigService.ApplyJson(string json, RemoteContentCompatibilityPolicy compatibility)`.
- Existing `ApplyJson(string json)` behavior is preserved.
- The compatibility-aware overload rejects schema-version and min-app incompatible documents without clearing existing config.
- Added `RemoteConfigServiceTests.ApplyJson_WithCompatibilityRejectsIncompatibleDocumentsAndKeepsExistingValues`.
- Verified with `dotnet build Match3.Core.csproj --no-restore`, `dotnet build Match3.Tests.EditMode.csproj --no-restore`, architecture scan, Core banned Find API scan, and diff check.
- Unity EditMode rerun remains pending because MCP stdio initialization still times out (`.agents/evidence/20260602-193004-unity-mcp-stdio.md`).

## 2026-06-02 Phase 2 consolidated verification pass

- Re-ran consolidated generated-project builds after the latest Phase 2 code-only slices.
- `Match3.Core.csproj`, `Match3.Roguelike.csproj`, `Match3.UI.csproj`, `Match3.Tests.EditMode.csproj`, and `Match3.Tests.PlayMode.csproj` all build with 0 warnings and 0 errors.
- Re-ran architecture scan; it passed and only reported existing `Update()` method locations.
- Re-ran full scripts banned `FindObjectOfType` / runtime `Find` scan; no matches were found.
- Re-ran `git diff --check` for the latest Phase 2 code/test/docs files; no whitespace errors were found, only Git LF-to-CRLF normalization warnings on touched files.
- A final read-only explorer pass found no remaining safe Phase 2 code/test/docs task to start in the current dirty main workspace.
- Remaining Phase 2 work is single-owner content/asset/package/settings/Boot wiring or MCP/manual verification: Act 2/3 SO content, real `RelicLibrary` asset wiring, EventData localization asset migration, Boot/Addressables/Firebase, AdMob/IAP package integration, and Unity runner/manual playtest passes.
- Unity MCP console/test reruns remain pending because MCP stdio initialization still times out (`.agents/evidence/20260602-193614-unity-mcp-stdio.md`).

## 2026-06-02 Phase 2 Remote pipeline shared-config readiness update

- `RemoteContentPipeline` can now be constructed with no arguments and defaults the remote-data dependency to `new RemoteDataService()`.
- Added `RemoteContentPipeline.RemoteConfig` so future Boot/Firebase wiring can use the pipeline-owned shared config instance.
- This keeps the path ready for `AdManager.ConfigureRemoteConfig(pipeline.RemoteConfig)` without introducing scene, prefab, asset, package, or ProjectSettings ownership.
- Added coverage that an omitted `RemoteContentRuntimeContext.RemoteConfig` updates the pipeline-owned config.
- Added coverage that null constructor dependencies allow an empty manifest apply without throwing.
- Verified with `dotnet build Match3.Tests.EditMode.csproj --no-restore`, sequential `dotnet build Match3.Core.csproj --no-restore`, architecture scan, Core banned Find API scan, and diff check.
- Unity EditMode rerun remains pending because MCP stdio initialization still times out (`.agents/evidence/20260602-194254-unity-mcp-stdio.md`).

## 2026-06-02 Phase 2 remaining single-owner lane split

- Added explicit task manifests for the remaining high-conflict Phase 2 lanes:
  - `phase2-remote-boot-addressables-firebase-wiring`
  - `phase2-ads-admob-iap-package-wiring`
  - `phase2-content-act2-act3-asset-authoring`
  - `phase2-boss-phase-content-pass`
  - `phase2-special-tile-semantics-alignment`
  - `phase2-skill-catalog-expansion-savecatalog`
  - `phase2-relic-library-asset-scene-wiring`
  - `phase2-localization-eventdata-asset-migration`
  - `phase2-unity-runner-verification-recovery`
- Each manifest records allowed paths, blocked paths, verification gates, and open questions.
- Read-only content audit found the current remaining gaps as: Act 2/3 enemy assets at 16 total versus 20+ target, boss phase content still needing distinct Act 2/3 behavior, special tile semantics missing timed bomb/row-column lock/board shrink coverage, relic assets above target at 40 but no wired RelicLibrary asset, skill assets at 6 versus 15+ target, and EventData assets still using literal text fields without serialized localization keys.
- Read-only verification audit confirmed the current `dotnet build` evidence is not enough for Phase 2 closure because Unity import, scene wiring, MonoBehaviour lifecycle, PlayerPrefs/runtime behavior, Unity console state, and Unity runner execution remain unproven.
- This is docs/orchestration only; no runtime code, scene, prefab, ScriptableObject asset, package, ProjectSettings, or `.meta` file changed in this lane split.
- Remaining Phase 2 execution should be single-owner per lane. Do not run content assets, localization assets, packages/settings, scenes, or verification capture owners concurrently against the same dirty main workspace.

## 2026-06-02 Phase 2 MCP tools diagnostic update

- Re-ran the MCP tools diagnostic after repeated stdio initialize timeouts.
- `test-unity-mcp-tools.ps1` failed before a usable console response and wrote `.agents/evidence/20260602-195435-unity-mcp-tools.md`.
- The transcript shows MCP `initialize` was sent, then the server emitted `mcp.server.exception_handler` with `Internal Server Error`, and the client timed out waiting for response id 1.
- Batchmode EditMode was not forced in this pass because six `Unity.exe` processes were active; forcing another batchmode Editor while the project/editor environment is open would risk project-lock conflicts and weak evidence.
- Next verify owner should close or isolate Unity Editor instances, rerun stdio/tools diagnostics, then run closed-Editor batchmode `RemoteContentPipelineTests` before wider pending EditMode/PlayMode chunks.

## 2026-06-02 Phase 2 static content audit update

- Added `.agents/scripts/audit-phase2-content.ps1` to make Phase 2 content gaps reproducible without launching Unity.
- The script audits Act 2/3 enemy-pool entries, SkillData assets, SaveCatalog skill references, Resources relic count, RelicLibrary asset presence, and EventData localization key serialization.
- Latest evidence: `.agents/evidence/20260602-195911-phase2-content-audit.md`.
- Current static result:
  - Act 2+3 enemy entries: 16 total versus 20+ target.
  - SkillData assets and SaveCatalog references: 6 versus 15+ target.
  - Relic assets: 40, but no RelicLibrary asset found.
  - EventData assets `Event_HpChoice` and `Event_Merchant` still have no serialized title, description, or label keys.
- This is static evidence only and does not replace Unity import, scene wiring, PlayMode, or visual verification.
