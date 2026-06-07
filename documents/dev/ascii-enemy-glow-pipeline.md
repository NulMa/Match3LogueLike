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
- Glow source: `AsciiPortrait` uses a runtime material instance with `TextMeshPro/Distance Field ASCII Vertex Glow`.
- The custom shader is copied from TMP SDF and changes the glow pass so `glowColor.rgb *= input.color.rgb`. TMP rich-text `<color>` tags already become per-character vertex colors, so glow now follows each glyph color instead of a shared material color.
- It does not draw duplicate text, create cell quads, create a camera, allocate a RenderTexture, or alter the visible TMP rich text.
- Scene layout anchor: `BattleScreen.unity` contains `Panel - EnemyHUD/AsciiPortraitAnchor`.
  Moving or resizing this RectTransform in Edit Mode controls the runtime ASCII portrait placement.
- Source colors are preserved by default. `_asciiColorMinBrightness` defaults to `0`, so per-cell JSON hex colors are used unchanged unless a designer deliberately enables a brightness floor.
- Glow strength is tuned by `_asciiGlowAlpha`, `_asciiGlowOffset`, `_asciiGlowInner`, `_asciiGlowOuter`, and `_asciiGlowPower` on `EnemyHUDUI`.
- Removed rollback artifacts: `AsciiRtGlow`, `AsciiRtGlowSource`, `AsciiRtGlowCamera`, `AsciiRtGlowCanvas`, and `Assets/Resources/Shaders/AsciiGlowBlur.shader`.

## Checkpoint Before URP Bloom Split

- The TMP SDF glow path appears to produce glyph-level glow, but it is not URP Bloom. It cannot create true screen-space bloom because the TMP shader only shades its own pixels and does not blur neighboring pixels after the frame is rendered.
- BattleScreen camera/volume state checked from serialized files:
  - Main Camera `m_RenderPostProcessing` is `0`.
  - `Canvas - BattleUI` and `Canvas - Overlay` are `Screen Space - Overlay`.
  - `DefaultVolumeProfile` has a Bloom component, but Bloom intensity is `0`.
- Therefore global URP Bloom cannot currently affect the ASCII UI path.
- Next direction: keep `AsciiPortrait` as the readable source, create a separate duplicate TMP `AsciiPortraitBloomSource`, and route only that duplicate through a bloom-specific rendering path. The original ASCII UI must remain untouched and must continue to drive placement/readability.
- Safer split criteria:
  - Source separation: original TMP vs bloom-source TMP.
  - Visibility separation: bloom-source GameObject on a dedicated layer or isolated render target.
  - Post-processing separation: bloom-specific camera/volume/RenderTexture path, without changing the main Battle UI canvas layout.

## URP Bloom Split Rollback

- A runtime duplicate TMP path was tested in `EnemyHUDUI` with:
  - `AsciiPortraitBloomSource`
  - `AsciiPortraitBloomCanvas`
  - `AsciiPortraitBloomCamera`
  - `AsciiPortraitBloomVolume`
- That path is rolled back from active code.
- Root cause of the gem regression: `AsciiPortraitBloomCamera` was a standalone enabled camera rendering directly to the screen, not a configured URP Overlay camera in the existing camera stack and not an isolated RenderTexture pass.
- With `cullingMask = ~0`, the runtime bloom camera rendered board/gem layers again and visually changed the gem area.
- With `cullingMask = 0`, the bloom-source canvas could not contribute to the final image, and the standalone camera could still disrupt the main camera output.
- Do not create an enabled screen camera from `EnemyHUDUI` for this feature again.
- Next URP attempt must use one of:
  - A scene-authored URP Camera Stack where the bloom camera is a proper Overlay camera added to the Main Camera stack.
  - RenderTexture isolation where the bloom source is rendered offscreen, bloomed, then composited behind the readable ASCII.
  - A scene-authored camera/canvas setup verified in Game View before enabling by default.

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
