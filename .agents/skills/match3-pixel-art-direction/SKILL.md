---
name: match3-pixel-art-direction
description: Review and select Match3LogueLike visual assets for a coherent pixel-art direction. Use before importing or replacing icons, enemy sprites or animations, relic art, HUD art, VFX, fonts, UI skins, tiles, particles, or other visual assets; especially when assets come from web searches and need commercial-use/license screening.
---

# Match3 Pixel Art Direction

Use this skill as the first-pass art director before importing third-party visual assets.

## Visual Target

- Prioritize readable 16x16, 24x24, or 32x32 pixel art with crisp nearest-neighbor edges.
- Prefer cohesive fantasy roguelike/match-3 tone: jewel combat, compact monsters, relic trinkets, simple magic effects, clear HUD glyphs.
- Favor assets with restrained outlines, saturated but not neon colors, and good contrast on dark UI backgrounds.
- Keep enemies, skill icons, relic icons, HUD icons, and VFX in the same pixel density family. Avoid mixing high-res painterly art, vector icons, emoji, or flat UI pictograms with pixel sprites.
- Preserve the existing gem art unless explicitly asked to replace it.

## Asset Fit Checklist

Accept an asset pack only if all are true:

- License explicitly permits commercial use for free.
- License source is attached or linked from the asset page/package.
- Pixel-art style is clear at game size without heavy scaling blur.
- File format is Unity-friendly: PNG spritesheets, individual PNGs, WAV/OGG for audio, TTF/OTF for fonts.
- Atlas frames are regular enough to crop or slice deterministically.
- Palette and outline style can sit beside current board/HUD without looking from a different game.

Reject or defer if:

- License is unclear, "personal use only", NFT/AI-restricted in a way that blocks normal commercial game distribution, or requires a paid tier for commercial use.
- The pack requires attribution that the project cannot reliably display or track.
- The art is AI-generated without clear rights or provenance.
- The style is vector, painterly, 3D render, chibi portrait-only, or too detailed for 32px gameplay UI.
- VFX are huge full-screen effects that obscure board readability.

## Category Guidance

- Skill icons: 32x32 pixel glyphs or small framed sprites; each category should be instantly distinguishable by silhouette and color.
- Enemy sprites: prefer idle/walk/attack/hurt/death spritesheets. If only idle/walk exists, import as temporary but mark missing combat animations.
- Relic icons: small item sprites with recognizable silhouettes, not generic UI symbols.
- HUD icons: simple pixel glyphs for status/trait/action readability. Avoid detailed item art for tiny status badges.
- VFX: use short loop or burst spritesheets for match pop, slash/impact, shield/block, heal, poison/debuff, and reward sparkle. Effects should be bright but small enough not to hide the board.
- Fonts: use readable Korean-capable font for UI; pixel fonts may be used only if Hangul coverage and legibility are strong.

## Import Rules

- Store third-party source notices in `Assets/_Project/Art/ThirdParty/<Vendor>/THIRD_PARTY_NOTICES.md` or extend the existing notices file.
- Keep downloaded source archives out of git unless the user asks to vendor them.
- Generate Unity `.meta` files for new assets with stable GUIDs.
- For pixel PNGs use nearest filtering, no mipmaps, sprite import, transparent alpha, and an appropriate pixels-per-unit.
- Do not touch gem sprites unless the user explicitly asks.

## Verification

- Record source URL, license URL or package license text, and commercial-use conclusion.
- Inspect at least one sample image per pack before import.
- After import, scan for missing serialized sprite references.
- Run the project Phase 2/content audit if affected by content counts.
