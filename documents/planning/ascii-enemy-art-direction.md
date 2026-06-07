# ASCII Enemy Art Direction

Date: 2026-06-04
Scope: Enemy portrait art, enemy idle/action animation, mobile battle readability.
Status: Candidate art direction after the first Wolf prototype.

## Direction

ASCII enemies are a strong candidate for the enemy visual identity. They fit the compact roguelike tone, avoid dependency on mismatched temporary sprite packs, and can be animated with low asset cost. The board can keep its colorful gem focus while enemies become a stylized "terminal fantasy" layer above it.

This should be treated as an authored art direction, not as a fallback for missing sprites.

## Current Prototype

- Target: Wolf/Goblin name match in `EnemyHUDUI`.
- Display: TextMeshPro ASCII portrait over the existing enemy portrait anchor.
- Animation: 2-frame idle loop.
- Verification: current Unity Simulator capture confirmed the Wolf ASCII portrait is readable and does not overlap HP bars or the board.

Prototype limitation:

- The ASCII frames are hardcoded in `EnemyHUDUI`.
- The font is still the general UI font with `<mspace>` compensation.
- Only idle animation exists.

Production direction:

- Store ASCII frames as enemy art data, not HUD code.
- Keep HUD as a projection layer that renders the selected enemy art.
- Use a licensed monospaced font or a generated TMP asset suitable for ASCII portraits.

## Detail Budget

The main open question is how detailed the ASCII should be. The recommended answer is tiered detail by enemy importance.

| Tier | Use | Canvas | Lines | Columns | Animation |
|------|-----|--------|-------|---------|-----------|
| T0 Placeholder | Dev-only missing art | tiny | 3-4 | 7-11 | none or 2-frame blink |
| T1 Normal | Common enemies | compact | 5-7 | 9-15 | 2-3 idle frames |
| T2 Elite | Elites and signature normals | readable detail | 7-9 | 15-21 | 3-4 idle frames, 2-3 action frames |
| T3 Boss | Bosses only | large signature | 9-12 | 21-31 | 4-6 idle frames, action/hurt/death variants |

Recommended default:

- Use T1 for normal enemies.
- Use T2 for elites and visually important enemies.
- Reserve T3 for bosses or special battle scenes.
- Avoid T3 in the normal enemy portrait slot unless the battle layout is adjusted, because dense ASCII can compete with HP, intent, and the board on portrait mobile.

## Readability Rules

- Silhouette must read at a glance before detail is noticed.
- Each enemy should have one or two identity marks only: horns, ears, staff, wings, crown, broken armor, etc.
- Avoid dense texture fill. Use empty space as part of the shape.
- Prefer stable outer contours. Animate small internal shifts rather than changing the whole shape every frame.
- Avoid tiny one-character facial details that disappear after scaling.
- Keep all frames in the same line and column budget to prevent UI jitter.
- Do not let ASCII extend beyond the enemy portrait anchor.

Preferred character set:

```text
/\|_-.()[]{}<>^ovx#*@+=~'
```

Use sparingly:

```text
%&$MW
```

Avoid as the main shape language:

```text
Unicode box drawing, emoji, full-width symbols, dense ANSI-art shading
```

## Animation Rules

Idle:

- 2-3 frames for normal enemies.
- 3-4 frames for elites.
- Change posture subtly: ears, weapon angle, body bob, cloak edge, eye blink.
- Timing target: 0.18-0.30 seconds per frame.

Attack:

- Fast anticipation and release, 2-4 frames.
- Movement should lean toward the player or board, but the anchor should remain stable.
- Timing target: 0.06-0.12 seconds per frame.

Hurt:

- 1-2 frames plus color flash is enough.
- Collapse or offset the torso slightly; do not redraw a completely different silhouette.

Death:

- Optional for Phase 2.
- Can dissolve into fewer characters, e.g. body lines break into `.` `*` `'`.

## Color Direction

ASCII should not be pure white by default. Use restrained monochrome with one optional accent.

Suggested palette:

- Act 1 forest: green body, amber eye/accent.
- Act 2 volcanic: ember body, pale yellow or cyan accent.
- Act 3 undead/demon: violet, bone white, or cold silver accent.
- Bosses: one stronger accent color, but keep the silhouette mostly single-color.

Rules:

- Do not use rainbow per-character coloring.
- Do not make enemy ASCII as saturated as gems.
- Color should support enemy type, not replace silhouette readability.
- Hit/poison/burn/shield flashes can temporarily override color.

## Sample Detail Levels

T1 Wolf, current direction:

```text
 /\___/\
( o   o )
 \  ^  /
 /|###|\
  /   \
```

T2 Wolf, more detailed but still compact:

```text
  /\_____/\
 /  o   o  \
|     ^     |
 \  \___/  /
  /|#####|\
 /_|     |_\
```

T3 Wolf boss, likely too large for the current normal portrait slot:

```text
    /\_________/\
   /  o     o    \
  /      ^        \
 |    \_____/      |
 |   /|#####|\     |
  \_/ |     | \___/
      /_/ \_\
```

## Implementation Notes

- `EnemyHUDUI` should eventually render ASCII from enemy art data instead of hardcoded strings.
- Candidate data shape:
  - enemy id
  - portrait mode: sprite or ascii
  - idle frames
  - attack frames
  - hurt frames
  - death frames
  - frame timing
  - base color and accent color
- Keep enemy behavior data separate from ASCII art data unless a ScriptableObject reference is already the cleanest local pattern.
- HUD must not own authoritative combat state; it only projects the current enemy art and event feedback.
- The ASCII renderer should use fixed-size rects and equal-length frame budgets to avoid layout movement.

## Font And Licensing

Internally authored ASCII art has no third-party sprite copyright issue, but the font still matters.

- Current prototype: Noto Sans KR with `<mspace>` compensation.
- Production recommendation: use a commercially usable monospaced font with Korean UI compatibility elsewhere in the project.
- Any imported font must have its license recorded in the relevant third-party notice file.
- Prefer OFL or similarly permissive font licenses.

## Acceptance Checklist

Before replacing a sprite enemy with ASCII:

- The enemy is readable in the current Unity Simulator portrait layout.
- HP, shield, intent, status, and board cells remain readable.
- All animation frames share the same visual anchor and do not jitter.
- The silhouette is distinguishable from other enemies in the same Act.
- The ASCII color does not compete with gem colors.
- The art source is internal or has clear commercial-use rights.
- Font license is recorded if a new font is used.

## Decision

Proceed with ASCII enemy exploration for Phase 2, starting with one normal enemy and one elite enemy at T1/T2 detail. If both remain readable in the Simulator, migrate the prototype from hardcoded HUD strings into enemy art data and expand the style guide per Act.
