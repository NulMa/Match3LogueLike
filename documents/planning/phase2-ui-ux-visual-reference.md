# Phase 2 UI/UX Visual Reference

Date: 2026-06-03
Scope: Battle HUD, skill slots, enemy presentation, relic/status/HUD icons, VFX, fonts, and general screen composition. Existing gem sprites are excluded and must be preserved.

## Goals

- Keep the current portrait-first match-3 combat structure, but improve readability and visual cohesion.
- Use free commercial-use assets only. Prefer CC0 for temporary art; use OFL for fonts.
- Keep UI and art changes scoped. Do not replace gems. Do not copy commercial game artwork.
- Verify actual placement in the current Unity Simulator screen after each visual batch.

## Product References

### Slay the Spire

- Source: https://steamdb.info/app/646570/screenshots/
- Use as reference for: enemy intent readability, always-visible HP/block, relic row as persistent build context, clear reward-choice hierarchy.
- Do not copy: card frame art, monster art, relic silhouettes, exact combat layout.
- Applicable lesson:
  - The player should always know incoming danger, current survivability, and available actions without opening a tooltip.
  - Relics are small but persistent; they do not compete with the action area until triggered.

### Monster Train

- Source: https://steamdb.info/app/1102190/screenshots/ and https://store.steampowered.com/app/1102190/Monster_Train/
- Use as reference for: dense tactical information, strong lane/zone separation, readable unit stats under pressure.
- Do not copy: train/lane composition, faction art, card frame treatment.
- Applicable lesson:
  - If multiple systems are visible at once, each area needs a stable container and a distinct information role.
  - Status and intent icons should sit close to the object they describe.

### Balatro

- Source: https://www.playbalatro.com/
- Use as reference for: punchy numeric feedback, compact score/action economy, immediate readable state changes.
- Do not copy: poker card identity, joker presentation, neon CRT treatment.
- Applicable lesson:
  - Number changes should feel responsive, but feedback must be anchored to the thing that changed.
  - Large effect moments are reserved for meaningful resolution, not every small UI update.

### Puzzle Quest 3

- Source: https://puzzlequest3.com/ and https://apps.apple.com/us/app/puzzle-quest-3-match-3-rpg/id1490519951
- Use as reference for: match-3 RPG battle framing, enemy/player separation, skill/gear fantasy readability.
- Do not copy: 3D character art, proprietary UI assets, exact panel composition.
- Applicable lesson:
  - The board remains the main interaction zone; RPG information should support the board rather than overtake it.
  - Battle effects need clear anchors: board cells for match effects, enemy body for hits, HUD bars only for full-bar feedback.

### Marvel Puzzle Quest / Gems of War style match-3 RPGs

- Sources:
  - https://steamdb.info/app/234330/screenshots/
  - https://www.gemsofwar.com/
- Use as reference for: status-heavy match-3 battle readability, colored resource matching, team/enemy stat presentation.
- Do not copy: branded characters, portrait treatment, proprietary iconography.
- Applicable lesson:
  - Colorful gems require restrained surrounding UI. HUD palettes should be darker and less saturated than board pieces.

### Grindstone / Candy Crush / Royal Match style match-3 polish

- Sources:
  - https://steamdb.info/app/1818690/screenshots/
  - https://apps.apple.com/gb/app/candy-crush-saga/id553834731
  - https://apps.apple.com/us/app/royal-match/id1482155847
- Use as reference for: board feedback clarity, target/turn counters, finger-readable mobile hit areas.
- Do not copy: candy visuals, proprietary animations, brand palettes.
- Applicable lesson:
  - Board feedback should be cell-local and short. Long or off-anchor effects make the board feel inaccurate.

## Visual Direction

- Style: readable fantasy pixel art, 16x16 to 32x32 icon density, crisp nearest-neighbor scaling.
- UI shell: dark charcoal panels with muted red/blue/gold accents. Avoid a one-note palette and avoid making the UI as saturated as the gems.
- Typography: Noto Sans KR for production-readable Korean/English UI. Pixel fonts are allowed only for small decorative labels, not body or combat numbers.
- Skill icons: silhouette-first, color-coded by category.
  - Attack: warm red/orange, weapon or slash.
  - Defense: cyan/blue, shield or barrier.
  - Heal: green, medicine/leaf/cross.
  - Buff: gold/white, star/strength.
  - Debuff: purple/green, skull/poison/weaken.
- Enemy sprites: compact animated pixel sprites. Fit around a consistent 32x32 frame before scaling in UI.
- Enemy ASCII art: a candidate replacement direction for enemy portraits. See `documents/planning/ascii-enemy-art-direction.md`; keep normal enemies around T1 detail and reserve dense ASCII for elites/bosses.
- Relic icons: item silhouettes, not generic system icons.
- HUD icons: simple symbolic glyphs; do not use detailed item art for tiny status badges.
- VFX:
  - Match: board-cell anchored sparkle/pop only.
  - Attack/hit: enemy portrait/body anchored.
  - Defense/block: player shield icon or player HUD anchored. Do not place a square sprite above the HP bar.
  - HP bar effects: use only if the asset can cover the bar as a full-width overlay, chip, sweep, or mask.

## Commercial-Use Asset Candidates

### Already Imported And Acceptable

- OpenGameArt RPG UI Icons
  - Source: https://opengameart.org/content/rpg-ui-icons
  - License: CC0
  - Use: skills, statuses, traits, relic placeholders.
  - Fit: good for 16x16/32x32 fantasy pixel UI.
- OpenGameArt Animated Monsters
  - Source: https://opengameart.org/content/animated-monsters
  - License: CC0
  - Use: temporary enemy idle sprites.
  - Fit: acceptable after normalized 32x32 framing.
- OpenGameArt Pixel Art Sword Slash Effect
  - Source: https://opengameart.org/content/pixel-art-sword-slash-effect
  - License: CC0
  - Use: attack VFX.
  - Fit: keep enemy anchored and short.
- OpenGameArt 16x16 Explosion
  - Source: https://opengameart.org/content/16x16-explosion
  - License: CC0
  - Use: hit VFX.
  - Fit: acceptable if centered on enemy target and scaled consistently.
- OpenGameArt Item Popup Starburst
  - Source: https://opengameart.org/content/item-popup-starburst
  - License: CC0
  - Use: reward/match sparkle placeholders.
  - Fit: use carefully; reject any frame with visible square boundaries or bad anchor behavior.
- Kenney UI Audio / Game Icons / Roguelike Characters
  - Sources:
    - https://kenney.nl/assets/ui-audio
    - https://kenney.nl/assets/game-icons
    - https://kenney.nl/assets/roguelike-characters
  - License: CC0
  - Use: temporary SFX, map icons, fallback enemy/icon pieces.
  - Fit: UI audio is fine. Game icons are readable but less pixel-fantasy than OpenGameArt RPG UI Icons, so prefer OpenGameArt for battle HUD.
- Noto Sans KR
  - Source: https://notofonts.github.io/noto-docs/website/use/
  - License: SIL Open Font License 1.1
  - Use: main UI font for Korean/English readability.

### Good Replacement Candidates

- Kenney Pixel UI Pack
  - Source: https://kenney.nl/assets/pixel-ui-pack
  - License: CC0
  - Use candidate: pixel panels/buttons if current generated UI needs stronger framing.
  - Fit: clean, broad, commercially safe. Needs palette adjustment to avoid looking generic.
- OpenGameArt Fantasy GUI
  - Source: https://opengameart.org/content/fantasy-gui-0
  - License: CC0
  - Use candidate: fantasy panel/button frame sheet.
  - Fit: stronger fantasy tone than Kenney. Use only if sliced cleanly and if it does not overpower the board.
- OpenGameArt Tiny RPG - Dragon Regalia GUI
  - Source: https://opengameart.org/content/tiny-rpg-dragon-regalia-gui
  - License: CC0
  - Use candidate: item frames, bar frames, extendable headers.
  - Fit: excellent for relic/status/item frames, but must be sliced carefully.
- OpenGameArt Radial Lightning Effect
  - Source: https://opengameart.org/content/radial-lightning-effect
  - License: CC0
  - Use candidate: special hit/channeling effect.
  - Fit: use only for enemy/special skill impact, not HP bars.
- OpenGameArt Gothicvania Magic Pack 9
  - Source: https://opengameart.org/content/gothicvania-magic-pack-9
  - License: CC0
  - Use candidate: spell VFX for poison/fire/lightning/spark.
  - Fit: higher resolution than current 16x16 effects, so downscale/crop consistently before use.

## Rejected Or Deferred Asset Directions

- App Store/Steam screenshots from commercial games: reference only, never asset source.
- AI-generated art without explicit provenance and commercial-use clarity.
- Assets requiring attribution that the project cannot reliably display or track.
- Non-commercial, no-derivatives, or unclear itch.io packs.
- Painterly/vector icons mixed into battle HUD.
- HP-bar effects that do not cover the bar cleanly or have visible rectangular sprite bounds.

## Immediate Application Plan

1. Lock current source-of-truth:
   - Preserve gem sprites.
   - Keep Noto Sans KR as default combat/readable font.
   - Keep OpenGameArt RPG UI Icons as the primary icon family.
2. Repair current battle visual issues:
   - Defense appears inline in HP text, not as a floating label.
   - Remove HP-bar square VFX until a full-bar overlay exists.
   - Enemy hit/slash VFX is anchored to enemy portrait/body.
3. Improve icon consistency:
   - Replace any remaining generic Kenney battle HUD icons with OpenGameArt RPG UI Icons when a better silhouette exists.
   - Use status/relic/skill category color coding in generated UI code instead of one-off arbitrary colors.
4. Improve UI framing without broad scene rebuild:
   - Add restrained generated pixel-style panel/border treatments in code first.
   - Only import Kenney Pixel UI Pack or Dragon Regalia GUI if generated framing cannot reach acceptable quality.
5. Verify after each batch:
   - Unity console after import/compile.
   - Current Simulator desktop capture only.
   - Check: no overlap, readable numbers, VFX anchors, no visible rectangular VFX bounds, no gem replacement.

## Copyright Notes

- CC0 assets are acceptable for commercial use, modification, copying, and distribution without copyright permission, subject to non-copyright rights such as trademarks, privacy/publicity, and endorsement.
- OFL fonts are acceptable for commercial products but should keep font names/license terms intact.
- Keep every imported source listed in the relevant `THIRD_PARTY_NOTICES.md`.
