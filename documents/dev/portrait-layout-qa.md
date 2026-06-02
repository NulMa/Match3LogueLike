# Portrait Layout QA

## Current Screen Capture Policy

When a reviewer asks to inspect the current screen, capture the desktop exactly as it is visible on the monitor. Do not use Unity MCP GameView/Camera screenshot tools, do not open a new GameView window, do not change Simulator/device scale, do not load scenes, and do not toggle Play Mode for that request.

Required capture method:

```powershell
Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing
$dir = Join-Path (Get-Location) 'Assets\Screenshots'
New-Item -ItemType Directory -Force -Path $dir | Out-Null
$bounds = [System.Windows.Forms.SystemInformation]::VirtualScreen
$bmp = New-Object System.Drawing.Bitmap $bounds.Width, $bounds.Height
$graphics = [System.Drawing.Graphics]::FromImage($bmp)
try {
    $graphics.CopyFromScreen($bounds.Left, $bounds.Top, 0, 0, $bounds.Size)
    $path = Join-Path $dir ("desktop-current-{0}.png" -f (Get-Date -Format 'yyyyMMdd-HHmmss'))
    $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    Write-Output $path
}
finally {
    $graphics.Dispose()
    $bmp.Dispose()
}
```

Open the saved PNG with `view_image` and analyze only what is visible there. Unity MCP screenshot tools are allowed only when the user explicitly requests a generated GameView/Camera screenshot rather than the current monitor state.

## 2026-05-29 MapScreen Pass

- Target checked: `MapScreen` in Play mode at 720x1280 portrait.
- Visual issue found: the New Run button used Korean hardcoded text while the active TMP font did not include Korean glyphs, producing square tofu characters.
- Runtime issue found: the map ScrollRect viewport used stencil `Mask` with `Sprites-Default` style materials under it, causing `Material Sprites-Default doesn't have _Stencil property` console errors.
- Fix applied: New Run label now uses `map.new_run` localization, and the map viewport uses `RectMask2D` with stencil-safe/default UI materials.
- Verification: `dotnet build Match3.UI.csproj --no-restore`, Unity script validation, Play mode 720x1280 game-view capture, and Unity console error check.

## 2026-05-29 BattleScreen Pass

- Target checked: `BattleScreen` in Play mode at 1080x1920 portrait.
- Visual issue found: first combat tutorial text initially showed localization keys until resources were force-refreshed in Unity.
- Runtime issue found: enemy intent badges tried to add `Image` and `TextMeshProUGUI` to the same GameObject, causing a warning and `NullReferenceException`.
- Visual issue found: starting skill cards displayed as plain gray blocks when `SkillData.Icon` was not assigned.
- Fix applied: badge background and badge text are now separate child objects, and iconless skill cards render category-colored fallback labels from the skill name.
- Verification: `dotnet build Match3.UI.csproj --no-restore`, Unity script validation, Play mode 1080x1920 game-view capture, and Unity console error check.

## 2026-05-29 Reward Overlay Hardening

- Target checked: generated reward overlays used after combat victory.
- Runtime risk found: `RelicRewardUI` created `RelicRewardCanvas` with `DontDestroyOnLoad`, so a dynamically generated reward overlay could survive after scene transition if the scene owner was destroyed first.
- Runtime risk found: `ModifierRewardUI` assumed `SkillsReadyEvent` had populated `_skills` before a victory reward event, which could stall reward flow in direct scene tests or unusual event ordering.
- Fix applied: `RelicRewardCanvas` is now parented under the scene-owned `RelicRewardUI`, reward label graphics no longer raycast over buttons, modifier rewards skip cleanly when no upgrade/unlock choices exist, and upgrade labels now use the existing localization key.
- Verification: `dotnet build Match3.UI.csproj --no-restore`, Unity script validation for `RelicRewardUI` and `ModifierRewardUI`, Unity script refresh, and Unity console error check.
- Regression coverage added: `RewardOverlayTests` PlayMode tests cover scene-owned relic reward canvases, empty modifier reward choices completing the flow, and localized upgrade labels. Verified with `dotnet build Match3.Tests.PlayMode.csproj --no-restore` and PlayMode test run `Match3.Tests.RewardOverlayTests` passing 3/3.

## 2026-05-29 Runtime Safe Area Pass

- Reference checked: Unity `Screen.safeArea` returns the safe area rectangle in screen pixels: https://docs.unity3d.com/ScriptReference/Screen-safeArea.html
- Runtime risk found: script-generated top bars and modal cards used normalized full-screen anchors, so they could overlap Android display cutouts or rounded/notched screen regions.
- Fix applied: added `SafeAreaFitter` and routed script-generated interactive UI roots through it while keeping full-screen dim/background layers outside the safe-area crop.
- Covered surfaces: `MapCanvas`, `OverlayCanvas`, `GameOverCanvas`, `RelicRewardCanvas`, and `FirstCombatGuideCanvas`.
- Verification: Unity script validation for touched UI scripts, forced Unity refresh, `dotnet build Match3.UI.csproj --no-restore`, PlayMode test run `Match3.Tests.RewardOverlayTests` passing 3/3, and Unity console error check.
- Visual caveat: MCP game-view capture stayed in a stale play-mode-transition state during this pass, so device/emulator visual safe-area capture is still required before checklist closure.

## 2026-06-02 GemView Extraction Visual QA

- Target checked: `BattleScreen` in Play mode through Unity Simulator after the `GemView` extraction.
- Runtime state confirmed through MCP: active scene `BattleScreen`, PlayMode `True`, and 42 `Gem` instances spawned.
- Desktop capture evidence:
  - `.agents/evidence/screenshots/battle-gemview-current-20260602-121518.png`
  - `.agents/evidence/screenshots/battle-gemview-guide-hidden-20260602-121555.png`
  - `.agents/evidence/screenshots/battle-gemview-guide-hidden-wait-20260602-121631.png`
  - `.agents/evidence/screenshots/battle-gemview-overlay-free-pref-20260602-123559.png`
- Visual result: normal gems remain distinguishable by color and silhouette at the current Simulator scale; red diamond, blue shield, green cross, yellow cross, white circle, and purple skull shapes are readable on the board.
- Automated coverage: MCP PlayMode `GemVisualReadabilityTests`, `RunLoopSceneSmokeTests`, and `GeneratedBattleUiSmokeTests` passed 8/8.
- Console: after removing the accidental `Assets/Screenshots` capture and clearing stale logs, Unity MCP `read_console` returned 0 error/warning entries.
- Final overlay-free capture: after setting the tutorial completion flag for the verification run, the Simulator captured BattleScreen without the guide overlay. Tutorial PlayerPrefs were restored after capture.
- Remaining caveat: this is a focused BattleScreen visual QA at the current Simulator scale, not a full portrait matrix pass across 720x1280 and 1080x1920.

## 2026-06-02 Generated Battle Overlay Matrix Guard

- Target checked: generated Battle overlays at 720x1280 and 1080x1920 portrait through PlayMode layout assertions.
- Regression coverage added: `GeneratedBattleUiSmokeTests.GeneratedBattleOverlaysStayReadableAcrossPortraitMatrix`.
- Covered surfaces: `FirstCombatGuideCanvas` panel/title/body/step/close button bounds and `GameOverCanvas` card/restart/quit button bounds.
- Assertions: generated overlay elements stay inside their parent canvas/card, close button does not overlap guide title/body/step labels, game-over buttons do not overlap, and minimum interactive sizes are preserved.
- Verification:
  - `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
  - `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
  - `powershell -ExecutionPolicy Bypass -File .agents/scripts/run-mcp-playmode-tests.ps1 -TestNames Match3.Tests.GeneratedBattleUiSmokeTests -TimeoutSeconds 900`
  - MCP PlayMode result: 4/4 passed, evidence `.agents/evidence/20260602-124731-unity-mcp-playmode.md`.
- Earlier exact GameView capture caveat: Editor `Screen.SetResolution(720,1280)` did not force the docked GameView to 720x1280. Internal `SetMainPlayModeViewSize(720,1280)` set the target size, but the saved docked GameView screenshot was actually 1168x398 because the docked Editor panel constrained the visible render area.
- Non-closure evidence from the failed docked attempt: `.agents/evidence/screenshots/battle-gemview-docked-target-720-actual-1168x398-20260602.png`.
- Conclusion: automated generated-overlay bounds coverage for the 720x1280/1080x1920 matrix is in place. Exact BattleScreen visual evidence was captured in the follow-up pass below using an auxiliary floating GameView.

## 2026-06-02 Exact BattleScreen Portrait Matrix Capture

- Target checked: direct `BattleScreen` PlayMode at exact 720x1280 and 1080x1920.
- Capture method: MCP `execute_code` opened an auxiliary floating `UnityEditor.GameView`, hid its toolbar, set `SetPlayModeViewSize` and `SetMainPlayModeViewSize`, verified `Screen.width`/`Screen.height`, then captured the GameView through MCP.
- Tutorial overlay handling: `tutorial.first_combat.completed` was set only for the verification run, `FirstCombatGuideCanvas` was hidden for overlay-free evidence, then the PlayerPrefs key was deleted after capture.
- Exact overlay-free evidence:
  - `.agents/evidence/screenshots/battle-gemview-exact-720x1280-overlay-free-20260602.png` (`720x1280`)
  - `.agents/evidence/screenshots/battle-gemview-exact-1080x1920-overlay-free-auxtoolbarless-20260602.png` (`1080x1920`)
- Overlay-visible reference captures were retained with explicit names:
  - `.agents/evidence/screenshots/battle-gemview-exact-720x1280-overlay-visible-20260602.png`
  - `.agents/evidence/screenshots/battle-gemview-exact-1080x1920-overlay-visible-20260602.png`
- Visual result: normal gem colors and silhouettes remain readable in both exact portrait captures. The board is playable/readable at 720x1280, but the bottom row sits very close to the screen edge and should get more breathing room in a later Board/UI layout pass.
- Console: after clearing verification-environment logs, MCP `read_console` returned 0 error/warning entries.
- Remaining caveat: this closes exact direct BattleScreen/GemView capture for 720x1280 and 1080x1920, not the full portrait checklist for MapScreen, reward overlays, game-over overlays, real map-to-combat transition, or notched-device safe area.

## 2026-06-02 Board Bottom Margin Runtime Fit

- Target issue: exact 720x1280 BattleScreen capture showed the bottom gem row readable but too close to the screen edge.
- Fix applied: `BoardController` now applies a portrait-only runtime bottom-margin clamp before board fill and when the screen/camera dimensions change.
- Scope: code-only Board lane change; no scene, prefab, ScriptableObject, package, or project setting edits.
- Current BattleScreen scene values remain authored as `BoardController y=-4`, `_cellSize=0.85`, and Main Camera orthographic size `6.6`; the runtime clamp raises the board to about `y=-3.500` at portrait sizes with default margin settings.
- Automated verification:
  - `dotnet build Match3.Board.csproj --no-restore`
  - `dotnet build Match3.Tests.PlayMode.csproj --no-restore`
  - `powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1`
  - `powershell -ExecutionPolicy Bypass -File .agents/scripts/run-mcp-playmode-tests.ps1 -TestNames Match3.Tests.BoardInputRecoverySmokeTests,Match3.Tests.GemVisualReadabilityTests,Match3.Tests.GeneratedBattleUiSmokeTests -TimeoutSeconds 900`
  - MCP PlayMode result: 15/15 passed, evidence `.agents/evidence/20260602-134928-unity-mcp-playmode.md`.
- Tuning note: a larger `0.50` bottom margin produced exact 720x1280 and 1080x1920 captures with the board fully away from the bottom edge, but it pushed the top row into the `END TURN` button area. The final `0.395` margin keeps the movement smaller while still lifting the tight 720 bottom row.
- Visual candidate evidence: `.agents/evidence/screenshots/battle-gemview-boardfit-720-candidate-20260602.png`, `.agents/evidence/screenshots/battle-gemview-boardfit-720-actual-720x1233-20260602.png`, and `.agents/evidence/screenshots/battle-gemview-boardfit-postfix-current-1440x3088-20260602.png` show the visual direction, but current MCP/GameView capture selection is unstable and not reliable exact matrix closure evidence for the final margin.
- Remaining caveat: re-run exact 720x1280 and 1080x1920 captures after stabilizing or restarting the Unity GameView capture path; this pass verifies the code path and tests, but not exact post-fix capture closure for the final tuned margin.

## Remaining Before Checklist Closure

- Repeat `MapScreen` at 1080x1920, 720x1600, and a narrow 9:19.5 Android profile.
- Verify `BattleScreen` through the real map-to-combat transition, not only direct scene play.
- Capture reward UI and game-over UI in portrait through the real flow. `GameOverUI` and `RelicRewardUI` generated canvases are now scene-scoped, but reward/game-over visual capture is still required before closing the checklist item.
- Confirm safe-area behavior visually on a notched Android device or emulator profile.
- Only mark `portrait layout QA` complete after map, battle, reward, and game-over flows pass without overlap, clipped labels, or console errors.
