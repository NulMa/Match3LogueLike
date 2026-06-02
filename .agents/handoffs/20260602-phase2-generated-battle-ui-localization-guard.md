# Agent Handoff: tests-localization / phase2-generated-battle-ui-localization-guard

Lane: tests-localization
Branch/worktree: main / C:/Unity/Match3LogueLike

Files changed:
- `Assets/Tests/EditMode/LocalizationManagerRuntimeSmokeTests.cs`
- `.agents/tasks/phase2-generated-battle-ui-localization-guard.json`
- `.agents/handoffs/20260602-phase2-generated-battle-ui-localization-guard.md`

Behavior changed:
- Added `GeneratedBattleUiKeysAreLocalized` to assert generated/runtime battle UI keys resolve in both `en` and `ko`.
- Covered `CombatResultUI`, `GameOverUI`, `FirstCombatGuideUI`, `ModifierRewardUI`, `RelicRewardUI`, `SkillInfoPopupUI`, and `TransitionBarUI` keys already referenced by current runtime UI code.
- No production code, localization JSON tables, scenes, prefabs, ScriptableObject assets, package files, ProjectSettings, or `.meta` files were changed.

Verification:
- [x] `dotnet build Match3.Tests.EditMode.csproj --no-restore`
- [x] `powershell -ExecutionPolicy Bypass -File .agents/scripts/test-localization-json.ps1`
- [x] `git diff --check -- Assets/Tests/EditMode/LocalizationManagerRuntimeSmokeTests.cs`
- [x] PowerShell UTF-8 JSON key presence check: 36 added guard keys present in `en` and `ko`
- [ ] `powershell -ExecutionPolicy Bypass -File .agents/scripts/test-agent-paths.ps1 -Task phase2-generated-battle-ui-localization-guard`: failed because the shared workspace already contains many unrelated dirty files outside this task's allowed paths.

Known risks:
- Unity EditMode runner was not invoked for this narrow slice; requested checks were build and localization JSON validation.
- Runtime UI labels that come from ScriptableObject names/descriptions are not guarded here because they are not localization keys.

Suggested next owner:
- Verify lane can run Unity EditMode `LocalizationManagerRuntimeSmokeTests` when MCP/editor availability is stable.
