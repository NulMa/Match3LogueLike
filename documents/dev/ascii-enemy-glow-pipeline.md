# ASCII Enemy Glow Pipeline

This note records the rejected glow attempts and the chosen direction for enemy ASCII portraits.

## Goal

- Keep the current per-character colored ASCII portrait as the readable source.
- Add color-aware glow around the ASCII portrait only.
- Do not bloom the gem board, skill bar, HP UI, or the rest of the battle canvas.
- Do not introduce visible glyph-cell rectangles behind characters.

## Rejected Attempts

### Global URP Bloom

Global Bloom affected the whole camera/canvas output. It made unrelated UI and lower gem-board areas pick up the same greenish glow, so it failed the isolation requirement.

### Duplicate TMP Text Directly Behind The Source

A second `TextMeshProUGUI` behind the source text looked attractive because it reused the same rich text and colors. In practice, TMP SDF glow and UI outline expose glyph quad or padding artifacts when the ASCII grid is dense. The result shows rectangular cells behind individual characters and still does not create a convincing soft glow.

This approach is rejected unless the duplicate text is rendered offscreen and blurred before display.

### TMP Material Glow Only

TMP SDF glow depends on the exact shader and font material variant. Dynamic font assets can use material variants where glow is absent or visually too weak. It also still operates per glyph and can show artifacts on dense ASCII portraits.

### CPU Generated Glow Texture

Generating a separate `Texture2D` from ASCII/color JSON on the CPU works in principle, but it duplicates rendering logic outside TMP, is harder to keep visually identical to the live text, and adds manual blur code and texture lifetime risk. It is not the preferred runtime path.

## Rolled Back Direction

The RenderTexture glow pass was removed from `EnemyHUDUI` after repeated visual regressions where the readable ASCII disappeared or only appeared in the wrong Unity view.

Do not reintroduce the glow pass until the visible source path has a stable visual regression check.

The stable baseline is:

1. Keep the visible `AsciiPortrait` TMP exactly as-is.
2. Keep per-character JSON colors unchanged.
3. Keep placement driven by the scene `AsciiPortraitAnchor`.
4. Do not create duplicate glow text, offscreen cameras, offscreen canvases, or RenderTextures from `EnemyHUDUI`.

Any future glow implementation must be layered without changing these four points.

## Current Implementation

- Runtime owner: `Assets/_Project/Scripts/UI/Battle/EnemyHUDUI.cs`
- Visible source: `AsciiPortrait` remains the readable TMP portrait.
- Scene layout anchor: `BattleScreen.unity` contains `Panel - EnemyHUD/AsciiPortraitAnchor`.
  Moving or resizing this RectTransform in Edit Mode controls the runtime ASCII portrait placement.
- Source colors are preserved by default. `_asciiColorMinBrightness` defaults to `0`, so per-cell JSON hex colors are used unchanged unless a designer deliberately enables a brightness floor.
- Removed rollback artifacts: `AsciiRtGlow`, `AsciiRtGlowSource`, `AsciiRtGlowCamera`, `AsciiRtGlowCanvas`, and `Assets/Resources/Shaders/AsciiGlowBlur.shader`.

## Implementation Constraints

- Do not use runtime object search APIs.
- Keep scene and prefab edits out of this implementation unless a scene-owner task explicitly takes them.
- The fallback state is the existing non-glow ASCII portrait.

## Verification Notes

- `dotnet build Match3.UI.csproj --no-restore` passed after rollback.
- `dotnet build Match3.Tests.PlayMode.csproj --no-restore` passed after rollback.
- UI runtime search scan passed: `rg -n "FindObjectOfType|\\.Find\\(" Assets/_Project/Scripts/UI`.
- UI literal text scan passed with no matches: `rg -n 'text\\s*=\\s*"' Assets/_Project/Scripts/UI`.
- `PlayerStatusPanelTests.EnemyHudUsesAsciiPortraitWhenResourceExists` now covers ASCII portrait selection and rich-text color data only.
- Unity MCP stdio is currently unreliable in this Editor session. It returned initialize errors / disposed-object logs during visual diagnosis, so do not use it as proof of Game/Simulator visibility in this state.
