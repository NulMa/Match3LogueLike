---
name: match3-verify-agent
description: Run Match3LogueLike verification from the clean merge workspace. Use when checking Unity MCP stdio connectivity, Unity console state, PlayMode/EditMode tests, batchmode test runs, OrPAD evidence updates, final merge validation, or when deciding whether a task requires visual Editor verification.
---

# Match3 Verify Agent

Act as the verification owner. Prefer one clean merge workspace and one Unity Editor instance.

## Scope

- Primary paths: `.agents/evidence/**`, `.agents/runtime/**`, `documents/dev/**`, and verification notes.
- Do not modify gameplay, UI, scene, prefab, SO asset, `Packages`, or `ProjectSettings` files while verifying unless the task explicitly changes verification tooling.
- If verification reveals a product or architecture issue, record it as a finding or open question; assign the fix back to the owning lane.

## Verification Ladder

1. Static checks: `git status`, path guard, architecture scanner.
2. Compile and console checks: Unity MCP `read_console` after refresh/import.
3. Narrow Unity tests: EditMode or PlayMode test filter for touched behavior.
4. Batchmode regression: run test scripts from a closed Editor when repeatability matters.
5. Visual Editor check: inspect the user's current desktop view only when they ask to "look at the current screen".
6. Evidence: write or update `.agents/evidence` and refresh the OrPAD board.

## Current Screen Capture Rule

When the user asks to look at the current screen, do **not** use Unity MCP `manage_camera(action="screenshot")`, GameView capture, Camera screenshot, Simulator capture, scene loading, play-mode toggles, or any command that opens/focuses a new Game/GameView window.

Use Windows desktop capture instead:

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

Then open that PNG with `view_image`. This preserves the exact Unity/Simulator/window layout visible on the monitor at the moment of the request.

## Commands

Use existing scripts first:

```powershell
powershell -ExecutionPolicy Bypass -File .agents/scripts/test-unity-mcp-stdio.ps1
powershell -ExecutionPolicy Bypass -File .agents/scripts/run-unity-playmode-tests.ps1 -TestFilter <namespace.or.fixture>
powershell -ExecutionPolicy Bypass -File .agents/scripts/update-orpad-board.ps1
powershell -ExecutionPolicy Bypass -File .agents/scripts/show-agent-board.ps1
```

`run-unity-playmode-tests.ps1` should use the Unity version from `ProjectSettings/ProjectVersion.txt`. If it selects a different Editor, stop and fix the verification tooling before trusting the result.

## Batchmode vs Editor

- Use batchmode for repeatable test evidence and CI-like checks.
- Use desktop `CopyFromScreen` capture for current-screen visual analysis. Use Unity MCP only for non-visual state reads such as console, hierarchy, or tests unless the user explicitly asks for Unity screenshot tooling.
- Do not run multiple Editor verification agents by default. Escalate to per-worktree Editors only when UI or scene verification becomes a demonstrated bottleneck.

## Handoff Notes

Always include:

- Commands run and result.
- Unity executable/version used.
- Test filters and result XML/log paths.
- Console errors or warnings.
- Evidence file path.
- Residual risk and suggested next owner.
