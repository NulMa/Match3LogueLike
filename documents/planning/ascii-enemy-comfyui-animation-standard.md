# ASCII Enemy ComfyUI Animation Standard

Date: 2026-06-10
Status: Production standard before regenerating enemy animation sources.

## Goal

Regenerate enemy ASCII animation source frames from:

```text
tmp/production-ascii-enemy-pipeline/originals
```

The new pass must preserve each original character's identity while improving animation staging. The result should combine:

- The composition and action readability seen in `animation_sources/dark_knight/attack`.
- The required local ComfyUI production path used by the current ComfyUI setup.
- Stronger pose design than the current `animation_sources/treant/attack` pass.

## Source Policy

- `originals/<enemy_id>.png` is the identity source for that enemy.
- The output must keep the original character's main silhouette, outfit, species marks, palette, weapon, and role.
- Do not replace the character with a new interpretation that merely shares a name or loose concept.
- Do not use Imagegen output as production animation art.
- Imagegen output may be used only as a staging reference when explicitly labeled as non-production.
- ComfyUI output is the required production source for regenerated animation frames.

## Canvas Standard

Use one consistent frame size for the regenerated production pass:

```text
768 x 512 per frame
```

Reasons:

- Attack and defeat poses often need horizontal room for weapon arcs, lunges, wings, tails, spell bursts, and retreat motion.
- A wider frame reduces the pressure to shrink the character or crop the action.
- Mixing `512x512` and `768x512` would complicate ASCII conversion, UI fit, and review comparison.

Rules:

- Every frame for every state in this pass uses `768x512`.
- No character, weapon, wing, tail, projectile, shadow, or impact effect may be cropped by the frame.
- Contact sheets must keep frame boundaries clean. One frame must never intrude into another frame's region.
- Keep the neutral character readable near the center, but use the extra horizontal room for action poses.
- The frame may include simple action effects, but avoid large effects that hide the body or break ASCII readability.

Sheet dimensions:

| Sheet Type | Layout | Size |
|---|---|---:|
| Single-state 4-frame sheet | 4 columns x 1 row | `3072x512` |
| Dual attack/defeat sheet | 4 columns x 2 rows | `3072x1024` |

## State Design

Use 4 frames per state unless a later runtime decision changes the animation system.

Idle:

| Frame | Purpose |
|---:|---|
| `0` | Neutral identity pose. |
| `1` | Subtle breathing, float, sway, or equipment motion. |
| `2` | Opposite or peak idle motion. |
| `3` | Return pose with small secondary motion. |

Attack:

| Frame | Purpose |
|---:|---|
| `0` | Readable neutral or ready pose. |
| `1` | Clear anticipation: wind-up, draw, brace, crouch, hover, or charge. |
| `2` | Main action with the largest silhouette change. |
| `3` | Recovery, follow-through, landing, fade, or return pose. |

Defeat:

| Frame | Purpose |
|---:|---|
| `0` | Readable neutral or just-hit pose. |
| `1` | Shock, retreat, droop, fizzle, wobble, or start of collapse. |
| `2` | Largest defeat pose: sit, fly away, vanish, puddle, slump, tantrum, or stagger. |
| `3` | Final cute defeated pose, fade tail, dust trail, or recovery tail. |

`death` remains the runtime state name, but the art direction is cute defeat, not gore or grim death.

## Pose And Acting Rules

- Each enemy needs character-specific acting based on body type, weapon, and personality.
- Do not solve animation by only shifting the original image, zigzagging placement, or moving the whole body between frames.
- Do not use simple warps as final attack or defeat animation.
- Attack must show a readable action idea: slash, thrust, slam, cast, swoop, breath, splash, root slap, grab, or similar.
- Defeat must show a readable reaction idea: run away, fizzle, sulk, sit, vanish, puddle, droop, rattle, or similar.
- Idle can be subtle, but it still must animate character-specific parts such as cloak, tail, wings, staff, hair, antlers, flames, leaves, or aura.
- Maintain stable identity marks across all frames.
- Keep perspective and scale consistent across states for the same enemy.

## ASCII Size Impact

The previous runtime export size:

```text
200 columns x 88 rows
```

was tuned around the existing `1024x448` animation source canvas. It is not valid as-is for `768x512` frames.

For a `768x512` frame, the image aspect ratio is `1.5`. If width stays near `200` columns, rows must be recalculated near `128-134` rows depending on font cell aspect and mobile HUD fit.

Initial review candidates:

| Candidate | Notes |
|---|---|
| `192x128` | Matches `1.5` exactly and keeps powers-of-two-ish review dimensions. |
| `180x120` | Same ratio with lower runtime and UI pressure. |
| `200x132` | Keeps existing width but may be too tall for the current portrait HUD. |

Do not export final Unity JSON for the regenerated pass until:

- ASCII columns/rows are selected for the `768x512` source ratio.
- `EnemyHUDUI` portrait size and offsets are checked with the new aspect ratio.
- Mobile portrait Game View confirms HP, intent, board, and buttons do not overlap the portrait.

## Required Pipeline Shape

Target production folder flow:

```text
originals/<enemy_id>.png
  -> comfyui_animation_sources/<enemy_id>/<state>/
  -> animation_sources/<enemy_id>/<state>/frames/
  -> ascii_variants/<enemy_id>/<state>_<columns>x<rows>/
  -> Assets/Resources/EnemyAsciiArt/<enemy_id>[_state].json
```

The exact intermediate folder name can change during implementation, but the source manifest must record:

- `id`
- `state`
- `sourceReference`
- `generator`: `comfyui`
- `workflow`
- `frameSize`: `[768, 512]`
- `frameCount`
- `motionType`
- `motionConcept`
- `identityPreserved`: true only after visual review
- `approvalStatus`
- frame paths

## Persistent ComfyUI Launcher

Use the project launcher instead of starting ComfyUI ad hoc for every sprite-generation session:

```powershell
.\.agents\scripts\start-comfyui-persistent.ps1 -Wait
```

Default profile:

```text
--disable-auto-launch --disable-dynamic-vram
```

This is the current stable startup profile for the local `C:\Unity\ComfyUI` install. The launcher:

- Starts ComfyUI hidden, without opening a browser window.
- Reuses an already-running server at `http://127.0.0.1:8188`.
- Writes logs under `tmp/production-ascii-enemy-pipeline/logs`.
- Supports `-StatusOnly`, `-ForceRestart`, and `-Stop`.

Server startup and model warmup are separate steps.

Server-only startup keeps ComfyUI available, but it does not guarantee that Z-Image, the text encoder, LoRA, or VAE are already loaded:

```powershell
.\.agents\scripts\start-comfyui-persistent.ps1 -Wait
```

Z-Image warmup intentionally pays the first model-load cost before production frame generation:

```powershell
.\.agents\scripts\start-comfyui-persistent.ps1 -WarmupZImage -WarmupSeconds 2400
```

`-WarmupSeconds` is a maximum wait limit, not a target duration. On this machine the first warmup can still take many minutes because the Z-Image stack is large and the RTX 2080 SUPER has 8GB VRAM. Do not start warmup or frame generation without explicitly confirming that the operator is ready to wait.

Do not use the experimental launcher profiles for production unless they are revalidated. Prior tests with `experimental-lowvram` and `experimental-cpuvae` hit access violations in this environment.

## Known Conflicts To Resolve Before Regeneration

Existing files and docs contain older assumptions. These must be treated as historical or updated before production export.

| Area | Current Assumption | Conflict |
|---|---|---|
| `documents/planning/comfyui-ascii-enemy-pipeline.md` | Single image generation at `512x512`, ASCII `200x100`. | New standard is animated `768x512` frames and recalculated ASCII dimensions. |
| `build_idle_animation_sources.py` | `CANVAS_WIDTH = 1024`, `CANVAS_HEIGHT = 448`. | New production frame size is `768x512`. |
| `import_redrawn_pose_sheet.py` | Splits sheets, extracts subject, then recenters into `1024x448`. | This would discard the authored `768x512` staging and must be changed or bypassed. |
| `import_redrawn_dual_state_sheet.py` | Assumes 4 columns x 2 rows but delegates to the old importer. | Needs `3072x1024` validation and no old-canvas recentering. |
| `build_enemy_animation_sources.py` | Deterministic transforms/overlays from the source PNG. | Rejected for final attack/defeat because it cannot provide proper acting. |
| `drawn_pose_sources/` | Contains non-ComfyUI hand-drawn or script-drawn candidates. | Do not use as production source unless explicitly reviewed and reclassified. |
| `imagegen/` and Imagegen-derived sheets | Useful for composition comparison. | Not production source under the current requirement. |
| Existing `animation_sources/*` manifests | Mixed methods: ComfyUI, deterministic transforms, unapproved Imagegen previews, drawn-pose candidates. | Must be audited per enemy/state before export. |

## Downstream Decisions Not Required Before Frame Regeneration

These items affect ASCII export and Unity display, not the ComfyUI animation-frame generation itself. Do not block frame regeneration on them, but revisit them before exporting final runtime JSON.

| Area | Current Assumption | Decision Needed Later |
|---|---|---|
| `documents/planning/ascii-enemy-idle-animation-source-plan.md` | Runtime export size is `200x88`. | Recalculate or confirm ASCII size after reviewing `768x512` source frames. |
| `export_ascii_animation_clip_resources.py` | Defaults to `200x88`. | Keep as a historical/default preview value or change defaults after a new ASCII size is selected. |
| `EnemyHUDUI` scene settings | Portrait size and offset were tuned for the existing ASCII output. | Verify HUD fit after choosing columns/rows for `768x512` frames. |

## Reference Examples

`animation_sources/dark_knight/attack`:

- Good reference for staging, silhouette change, and action readability.
- Not production-approved because the source policy says it was made with Imagegen.

`animation_sources/treant/attack`:

- Good reference for using the intended ComfyUI path.
- Not sufficient as animation direction because the action staging is weak.

## Acceptance Checklist

Before a regenerated enemy/state can replace the current runtime JSON:

- The source manifest says `generator: comfyui`.
- Frame size is `768x512`.
- The source image is `originals/<enemy_id>.png`.
- Character identity is visibly preserved from the original.
- Pose acting is state-specific and not just whole-image movement.
- No frame crops character, weapon, tail, wings, projectile, or effect.
- Contact sheet boundaries are clean.
- ASCII size has been recalculated for `768x512`.
- Unity HUD fit has been checked before final export.
- Imagegen-derived or unapproved preview assets are not used as production frames.
