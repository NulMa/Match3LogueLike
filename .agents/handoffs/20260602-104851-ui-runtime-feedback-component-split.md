Lane: UI
Branch/worktree: main / C:\Unity\Match3LogueLike
Files changed:
- Assets/_Project/Scripts/UI/Battle/DamageNumberUI.cs
- Assets/_Project/Scripts/UI/Battle/CombatSfxFeedback.cs
- Assets/_Project/Scripts/UI/Battle/RunBgmController.cs
- Assets/_Project/Scripts/UI/Battle/FirstCombatGuideUI.cs

Behavior changed:
- Intended no behavior change.
- DamageNumberUI remains the pooled floating damage/heal/shield text component.
- CombatSfxFeedback, RunBgmController, and FirstCombatGuideUI were moved to same-namespace sibling files with class names, execution orders, RuntimeInitializeOnLoadMethod bootstraps, singleton guards, subscriptions, generated audio, localization calls, and public surface preserved.

Verification:
- dotnet build Match3.UI.csproj --no-restore: blocked by unrelated Board lane compile error in Assets/_Project/Scripts/Board/Gem.cs, missing GemView.
- dotnet build Match3.Tests.PlayMode.csproj --no-restore: blocked by the same unrelated Board lane compile error.
- powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1: passed; reported existing Update method locations only.
- rg "FindObjectOfType|\.Find\(" Assets/_Project/Scripts/UI: no matches.
- rg 'text\s*=\s*"' on touched files: no matches.

Known risks:
- The generated Match3.UI.csproj is not tracked and did not include the new files before Unity project regeneration; Unity asset refresh/regeneration should pick them up.
- Full compile could not reach UI validation until the unrelated Board GemView error is fixed.

Required follow-up:
- Board lane owner should resolve the GemView compile error in Assets/_Project/Scripts/Board/Gem.cs, then rerun the requested dotnet builds after Unity regenerates project files.

Open questions:
- None.

Suggested next owner:
- UI lane for any additional runtime feedback component split slices after compile is unblocked.
