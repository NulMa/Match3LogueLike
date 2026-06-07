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

## Current URP Bloom Direction

- Use URP Bloom, but only from a duplicated TMP source.
- Keep `AsciiPortrait` as the readable source on the existing battle UI path.
- Add `AsciiPortraitBloomSource` as a separate scene-authored TMP object. It receives the same rich-text ASCII string and text settings from `EnemyHUDUI`, but it is not the readable source.
- Put the bloom source under `Canvas - Ascii Bloom`, a `Screen Space - Camera` canvas assigned to `Ascii Bloom Camera`.
- Put the bloom canvas, bloom source, bloom camera, and bloom volume on the dedicated `AsciiBloom` layer.
- Configure `Ascii Bloom Camera` as a URP Overlay camera in the Main Camera stack. It must not be a standalone enabled Base camera.
- Configure the overlay camera culling mask and volume layer mask to `AsciiBloom` only.
- Configure `AsciiBloomVolume` with a Bloom override on `AsciiBloom` only.
- `EnemyHUDUI` must not create cameras, canvases, volumes, render textures, or scene objects for this feature. It only mirrors text/layout into assigned serialized references.
- Per-letter bloom color comes from the same TMP rich-text `<color>` tags as the readable source. The custom TMP shader multiplies glow output by per-character vertex color, while the bloom-source material drives HDR intensity.
- 2026-06-07 color fix: do not drive BloomSource HDR strength through TMP `_GlowColor.rgb`. TMP declares `_GlowColor` as `fixed4`, so RGB values above 1 can be clamped before the bloom pass and the glow can read as white. The custom shader now uses `_AsciiGlowIntensity` as a float and outputs `vertexColor * _AsciiGlowIntensity` for the glow contribution.
- 2026-06-08 glyph-face emission fix: do not use TMP `GLOW_ON` for `AsciiPortraitBloomSource`. Dense ASCII glyphs can expose SDF glow/padding as cell-sized rectangular artifacts in Game View. BloomSource now disables `GLOW_ON`, keeps face alpha near-transparent to avoid alpha-clip discard, and uses `_AsciiFaceEmissionIntensity` in `AsciiTMPVertexGlow.shader` to emit HDR only from the glyph face mask. URP Bloom then blurs that glyph-shaped HDR source.
- The readable `AsciiPortrait` may keep TMP material glow for direct readability, but the isolated URP Bloom source must use glyph-face emission only.

## Checkpoint Before URP Bloom Split

- The TMP SDF glow path appears to produce glyph-level glow, but it is not URP Bloom. It cannot create true screen-space bloom because the TMP shader only shades its own pixels and does not blur neighboring pixels after the frame is rendered.
- BattleScreen camera/volume state checked from serialized files at that checkpoint:
  - Main Camera `m_RenderPostProcessing` is `0`.
  - `Canvas - BattleUI` and `Canvas - Overlay` are `Screen Space - Overlay`.
  - `DefaultVolumeProfile` has a Bloom component, but Bloom intensity is `0`.
- Therefore global URP Bloom could not affect the ASCII UI path at that checkpoint.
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
- `PlayerStatusPanelTests.EnemyHudUsesAsciiPortraitWhenResourceExists` covers ASCII portrait selection, rich-text color preservation, BloomSource text mirroring, custom shader assignment, and BloomSource HDR intensity.
- 2026-06-08 glyph-face emission verification:
  - `dotnet build Match3.Tests.PlayMode.csproj --no-restore` passed.
  - `AssetDatabase.ImportAsset("Assets/Resources/Shaders/AsciiTMPVertexGlow.shader", ForceUpdate)` completed through MCP `execute_code` with no shader/compiler errors in the Unity console.
  - `run-mcp-playmode-tests.ps1 -TestNames Match3.Tests.PlayerStatusPanelTests.EnemyHudUsesAsciiPortraitWhenResourceExists` passed. Evidence: `.agents/evidence/20260608-014156-unity-mcp-playmode.md`.
  - The PlayMode test now asserts that `AsciiPortraitBloomSource` has TMP `GLOW_ON` disabled, `_AsciiGlowIntensity == 0`, near-transparent `_FaceColor.a`, and `_AsciiFaceEmissionIntensity > 1`.
- 2026-06-07 URP Bloom scene split applied:
  - `AsciiBloom` layer added in `ProjectSettings/TagManager.asset`.
  - `BattleScreen.unity` has `Ascii Bloom Camera` as a URP Overlay camera in the Main Camera stack.
  - `BattleScreen.unity` has `Canvas - Ascii Bloom` and `AsciiPortraitBloomSource` on `AsciiBloom`.
  - `BattleScreen.unity` has `AsciiBloomVolume` using `Assets/_Project/ScriptableObjects/HUD/AsciiBloomVolumeProfile.asset`.
  - `EnemyHUDUI` serialized references point to `AsciiPortraitBloomSource` and `Canvas - Ascii Bloom`.
- 2026-06-07 scene validation through MCP `execute_code`: `stack=1`, `mainPP=True`, `mainMask=257`, `bloomRenderType=Overlay`, `bloomMask=256`, `bloomVolumeMask=256`, `sourceRef=True`, `canvasRef=True`, `hasBloom=True`, `threshold=1.05`, `intensity=1.4`.
- 2026-06-07 verification:
  - `dotnet build Match3.UI.csproj --no-restore` passed.
  - `dotnet build Match3.Tests.PlayMode.csproj --no-restore` passed.
  - `AssetDatabase.ImportAsset("Assets/Resources/Shaders/AsciiTMPVertexGlow.shader", ForceUpdate)` completed through MCP `execute_code`.
  - `run-mcp-playmode-tests.ps1 -TestNames Match3.Tests.PlayerStatusPanelTests.EnemyHudUsesAsciiPortraitWhenResourceExists` passed after the `_AsciiGlowIntensity` color fix. Evidence: `.agents/evidence/20260607-204346-unity-mcp-playmode.md`.
- 2026-06-07 MCP diagnosis: Unity MCP server and Unity Editor connection were healthy, but the existing PowerShell client scripts were unreliable in this Windows PowerShell session. They timed out while reading MCP stdout and command-line JSON arguments lost quote data.
- 2026-06-07 MCP fix: `.agents/scripts/unity_mcp_stdio.py` now owns the stdio JSON-RPC exchange, and the PowerShell wrappers pass JSON through temp files. Verified scripts:
  - `.agents/scripts/test-unity-mcp-stdio.ps1`
  - `.agents/scripts/test-unity-mcp-tools.ps1`
  - `.agents/scripts/run-mcp-playmode-tests.ps1`
- MCP evidence:
  - `.agents/evidence/20260607-201615-unity-mcp-stdio.md`
  - `.agents/evidence/20260607-201618-unity-mcp-tools.md`
