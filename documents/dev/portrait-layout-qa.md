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

## Remaining Before Checklist Closure

- Repeat `MapScreen` at 1080x1920, 720x1600, and a narrow 9:19.5 Android profile.
- Verify `BattleScreen` through the real map-to-combat transition, not only direct scene play.
- Capture reward UI and game-over UI in portrait through the real flow. `GameOverUI` and `RelicRewardUI` generated canvases are now scene-scoped, but reward/game-over visual capture is still required before closing the checklist item.
- Confirm safe-area behavior visually on a notched Android device or emulator profile.
- Only mark `portrait layout QA` complete after map, battle, reward, and game-over flows pass without overlap, clipped labels, or console errors.
