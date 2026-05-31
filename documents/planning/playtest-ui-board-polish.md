# UI and Board Polish QA Checklist

Scope: portrait-first UI polish, board readability, and narrow regressions that can be checked without scene, prefab, or ScriptableObject ownership.

## References

- Unity Test Framework separates Edit Mode tests from Play Mode tests; use Play Mode for runtime `MonoBehaviour`, lifecycle, EventBus projection, and UI behavior checks: https://docs.unity.cn/Packages/com.unity.test-framework%401.1/manual/edit-mode-vs-play-mode-tests.html
- Android accessibility guidance recommends interactive touch targets of at least 48 x 48 dp: https://developer.android.com/guide/topics/ui/accessibility/views/apps-views
- Apple HIG accessibility guidance lists iOS/iPadOS default controls at 44 x 44 pt and stresses spacing between controls: https://developer.apple.com/design/human-interface-guidelines/accessibility

## Capture Policy

When asked to inspect the current screen, capture the desktop exactly as currently visible. Do not use Unity MCP GameView/Camera screenshots, do not open or focus a new GameView window, do not change simulator scale or aspect ratio, and do not toggle Play Mode for the capture.

Use this PowerShell capture from the project root:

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

Open the saved PNG with `view_image`. Treat `Assets/Screenshots/` as evidence output, not source.

## Portrait Viewports

Check each flow at these portrait sizes before closing the polish pass:

- 720 x 1280: low-end baseline, common 9:16.
- 1080 x 1920: main reference resolution.
- 720 x 1600: narrow/tall Android.
- 1080 x 2340 or 1080 x 2400: 19.5:9 to 20:9 Android.
- Notched or rounded-corner Android profile/device: safe-area confirmation.

For each viewport, capture MapScreen, BattleScreen, reward overlay, game-over overlay, and the real map-to-combat transition. Fail the pass on overlapping text, clipped labels, inaccessible buttons, hidden HP/swap/skill information, or console errors.

## UI Polish Checks

- Interactive controls meet the intended minimum touch area: Android target 48 x 48 dp equivalent, Apple reference 44 x 44 pt.
- Text remains readable without horizontal scrolling or clipping.
- Buttons and icon controls retain stable dimensions across localized strings.
- Tooltip/status/reward overlays do not block primary combat input after dismissal.
- UI text uses localization keys rather than hardcoded player-facing strings.
- No generated overlay canvas survives scene transition unless explicitly intended.
- Exactly one active `EventSystem` exists after MapScreen creation, BattleScreen creation, and map-to-combat transition.

## Board Readability Checks

- Normal gems remain distinguishable by color and shape at 720 x 1280.
- Gem shine reads as a subtle material highlight, not a moving white strike-through.
- Selection highlight is visible without hiding gem color.
- Match resolution, gravity, and refill animations preserve board position readability.
- Special tiles or future blockers have a unique silhouette, not color-only differentiation.
- Particle bursts, damage numbers, and board effects do not obscure the next actionable board state.
- Low-brightness and color-weak checks preserve the ability to identify match candidates.

## Regression Commands

Run from the project root:

```powershell
git status --short
powershell -ExecutionPolicy Bypass -File .agents/scripts/test-agent-paths.ps1 -Task tests-ui-board-polish-qa
powershell -ExecutionPolicy Bypass -File .agents/skills/match3-arch-review/scripts/check_arch.ps1
rg -n "FindObjectOfType|\.Find\(" Assets/_Project/Scripts Assets/Tests
rg -n "DontDestroyOnLoad|EventSystem|InputSystemUIInputModule" Assets/_Project/Scripts/UI Assets/Tests
dotnet build Match3.Tests.PlayMode.csproj --no-restore
powershell -ExecutionPolicy Bypass -File .agents/scripts/run-unity-playmode-tests.ps1 -TestFilter Match3.Tests.MapScreenEventSystemTests
```

If Unity is already in Play Mode and the user asked not to manipulate the current screen, do not stop Play Mode just to run tests. Record the PlayMode test as skipped and run the static/build checks.

## Exit Criteria

- Path guard passes for the task.
- Architecture scan has no new actionable findings.
- `MapScreenEventSystemTests` passes, or is explicitly skipped because the Editor state cannot be changed.
- Desktop current-screen captures show no UI overlap, duplicate EventSystem warning, or distracting gem shine.
- Remaining issues are filed as lane-specific follow-ups for UI, Board, or Verify.
