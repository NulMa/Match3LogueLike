# ASCII Enemy Animation Source Plan

Date: 2026-06-08
Status: Runtime import pass is wired. Idle/attack/death Unity JSON resources exist for the current 26-enemy set.

## Purpose

Enemy ASCII animation should be authored from image-stage frames first, then converted to ASCII. Do not animate by shifting ASCII text rows directly.

This pass creates 4-frame animation source clips for the current top-level PNG files in:

```text
tmp/production-ascii-enemy-pipeline/originals
```

Animation sources are stored separately from originals:

```text
tmp/production-ascii-enemy-pipeline/animation_sources/<enemy_id>/<state>/
```

The Unity-ready ASCII JSON resources are exported to:

```text
Assets/Resources/EnemyAsciiArt/<enemy_id>.json
```

Current export size for all states:

```text
200 columns x 88 rows, 4 frames
```

Frame timing:

| State | Frame Seconds | Runtime Resource Name |
|---|---:|---|
| `idle` | `0.24` | `Assets/Resources/EnemyAsciiArt/<enemy_id>.json` |
| `attack` | `0.14` | `Assets/Resources/EnemyAsciiArt/<enemy_id>_attack.json` |
| `death` | `0.22` | `Assets/Resources/EnemyAsciiArt/<enemy_id>_death.json` |

The `death` state name is kept for future combat wiring, but the art direction is cute defeat, not actual death: crying, running away, sulking, or getting frustrated.

Attack and death clips must be authored as image-stage pose frames before ASCII conversion. Each frame should be a newly posed image, not ASCII text movement and not a simple warp of the single original PNG. The required read is visible silhouette change across frames: wind-up, jump, lunge, slam, fly-away, vanish, sit, stagger, or puddle. Small sweat/tear marks alone are not considered a valid defeat animation.

## Runtime Wiring Status

Implemented on 2026-06-12:

- `EnemyAnimationRequestedEvent` is the runtime contract between Combat and UI.
- `CombatManager` emits `Attack` when entering enemy turn, waits for the configured impact delay, then applies the existing `EnemyActionData` payload.
- After payload resolution, Combat emits `Idle` when combat continues or `Death` when the enemy is no longer alive.
- `EnemyHUDUI` resolves resources by enemy id and state:
  - `idle`: `Assets/Resources/EnemyAsciiArt/<enemy_id>.json`
  - `attack`: `Assets/Resources/EnemyAsciiArt/<enemy_id>_attack.json`
  - `death`: `Assets/Resources/EnemyAsciiArt/<enemy_id>_death.json`
- Attack clips play once and return to idle unless `HoldLastFrame` is requested.
- Death/cute-defeat clips play once and hold the final frame.
- Missing state resources fall back to the current idle/current portrait instead of throwing.

Current runtime timing constants:

| Timing | Value | Owner |
|---|---:|---|
| Enemy attack impact delay | `0.28s` | `CombatManager` |
| Enemy attack frame seconds | `0.07s` | `CombatManager` event override |
| Enemy death frame seconds | `0.10s` | `CombatManager` event override |

These are code constants for the current pass. Move them to data/config only if multiple enemy-specific timings become necessary.

## Runtime Combat Wiring Requirement

The runtime must not treat enemy ASCII animation as a passive portrait-only loop once attack clips exist.

- When the player presses End Turn, combat transitions into the enemy turn.
- Enemy turn must play the enemy's `attack` ASCII animation before or during the enemy action.
- The enemy action logic must fire at the animation's readable hit/activation moment, not as an unrelated instant effect.
- After the action resolves, the portrait may return to `idle`; when the enemy is defeated, play `death`/cute defeat before final cleanup when practical.
- Required implementation shape: combat emits an enemy action animation request, UI/VFX plays `Assets/Resources/EnemyAsciiArt/<enemy_id>_attack.json`, then combat applies the queued `EnemyActionData` payload at the agreed timing.
- Fallback behavior is allowed only when an attack resource is missing: execute the action immediately and keep idle portrait playback.

## Folder Roles

| Folder | Role |
|---|---|
| `originals/` | Stable representative source image per enemy. Do not place generated animation frames here. |
| `animation_sources/` | PNG animation source frames and contact sheets. These are reusable for any ASCII size. |
| `ascii_variants/` | ASCII previews/manifests for a specific size such as `idle_200x88`. |
| `imagegen/` | Historical comparison/audit artifacts only. This is not the default production source for `originals/` or animation frames. |
| `Assets/Resources/EnemyAsciiArt/` | Runtime JSON resources loaded by Unity. |

## Build Commands

Create or refresh image-stage idle PNG frames:

```powershell
C:\Users\admin\.cache\codex-runtimes\codex-primary-runtime\dependencies\python\python.exe tmp\production-ascii-enemy-pipeline\build_idle_animation_sources.py
```

Import an approved 4-frame horizontal redrawn pose sheet for one state:

```powershell
C:\Users\admin\.cache\codex-runtimes\codex-primary-runtime\dependencies\python\python.exe tmp\production-ascii-enemy-pipeline\import_redrawn_pose_sheet.py --enemy-id wolf --state attack --sheet path\to\wolf_attack_sheet.png --frame-count 4
```

Import an approved 4x2 sheet where row 1 is `attack` and row 2 is cute `death`:

```powershell
C:\Users\admin\.cache\codex-runtimes\codex-primary-runtime\dependencies\python\python.exe tmp\production-ascii-enemy-pipeline\import_redrawn_dual_state_sheet.py --enemy-id wolf --sheet path\to\wolf_attack_death_sheet.png
```

`build_enemy_animation_sources.py` is a rejected placeholder/prototype path for attack/death. Do not use its output as final animation art.

Export all idle animations to Unity ASCII JSON at 200x88:

```powershell
C:\Users\admin\.cache\codex-runtimes\codex-primary-runtime\dependencies\python\python.exe tmp\production-ascii-enemy-pipeline\export_idle_ascii_animation_resources.py --columns 200 --rows 88
```

Export `attack` and `death` animations to Unity ASCII JSON at 200x88:

```powershell
C:\Users\admin\.cache\codex-runtimes\codex-primary-runtime\dependencies\python\python.exe tmp\production-ascii-enemy-pipeline\export_ascii_animation_clip_resources.py --columns 200 --rows 88 --states attack death
```

To test another ASCII size, change only `--columns` and `--rows`. The PNG animation sources do not need to be regenerated.

Build the standalone HTML animation viewer:

```powershell
C:\Users\admin\.cache\codex-runtimes\codex-primary-runtime\dependencies\python\python.exe tmp\production-ascii-enemy-pipeline\build_ascii_animation_viewer.py
```

Build the standalone all-clips HTML animation viewer:

```powershell
C:\Users\admin\.cache\codex-runtimes\codex-primary-runtime\dependencies\python\python.exe tmp\production-ascii-enemy-pipeline\build_ascii_animation_clip_viewer.py
```

Viewer output:

```text
tmp/production-ascii-enemy-pipeline/ascii_enemy_idle_animation_viewer.html
tmp/production-ascii-enemy-pipeline/ascii_enemy_animation_viewer.html
```

## Attack Concepts

Attack clips are character-specific and require newly posed image frames. They should preserve the original character identity, but they may change stance, limb position, expression, facing angle, held-equipment pose, wings, tail, cloak, magic effect, or body silhouette as needed for the action.

Attack pose timing:

| Frame | Purpose |
|---:|---|
| `0` | Source pose / readable neutral. |
| `1` | Large wind-up, jump, draw, hover, or brace pose. |
| `2` | Main action with the largest silhouette change. |
| `3` | Recovery, fade, or return pose. |

| Enemy | Attack Type | Concept |
|---|---|---|
| `dark_knight` | `greatsword_shadow_cleave` | Held blade and cloak drive a dark crescent slash. |
| `demon_king` | `royal_hex_burst` | Minimal royal pose with a hex pressure burst. |
| `dragon_knight` | `spear_flame_thrust` | Spear thrust with a short flame tongue. |
| `dragon_sorcerer` | `staff_orb_cast` | Staff orb releases a compact magic pulse. |
| `drake` | `ember_wing_dive` | Wing dive with a small ember puff. |
| `fire_bat` | `bat_swoop` | Swoops with wing trails, no weapon overlay. |
| `fire_golem` | `lava_ground_slam` | Heavy ground slam with lava cracks. |
| `forest_lord` | `vine_sweep` | Leaf and vine sweep from the antler/forest theme. |
| `ghost` | `haunt_wave` | Pale haunting wave instead of a physical hit. |
| `goblin` | `knife_jab` | Short knife jab with a small flash. |
| `goblin_archer` | `bow_arrow_release` | Bow draw/release with a tiny arrow streak. |
| `kobold` | `axe_hop_chop` | Hop forward with the axe hand. |
| `lava_dragon` | `lava_breath` | Short cone of lava embers. |
| `lava_slime` | `lava_splash` | Pop upward and splash molten droplets. |
| `lich` | `cold_staff_bolt` | Staff fires a cold angular bolt. |
| `lizardman` | `shield_spear_thrust` | Shield brace into spear thrust. |
| `mushroom_monster` | `spore_puff` | Cap bob with spore cloud. |
| `ogre` | `hammer_slam` | Hammer wind-up and dust impact. |
| `possessed_armor` | `spirit_shield_burst` | Shield snap with blue spirit burst. |
| `shaman` | `ritual_totem_cast` | Headdress/staff ritual pulse. |
| `skeleton` | `bone_sword_rattle` | Shield-up bony sword swipe. |
| `treant` | `root_branch_slap` | Root and branch slap while staying grounded. |
| `wolf` | `wolf_blade_pounce` | Existing blade and tail follow-through. |
| `wolf_pack_leader` | `leader_command_slash` | Commanding blade slash with stronger arc emphasis. |
| `wraith` | `wraith_wisp_lash` | Cloak/wisp crescent lash. |
| `zombie` | `clumsy_grab` | Stumble forward with harmless grab reach. |

## Death Concepts

The `death` clip is authored as cute defeat:

Death pose timing:

| Frame | Purpose |
|---:|---|
| `0` | Source pose / readable neutral. |
| `1` | Shock, jump, retreat, droop, or fizzle start. |
| `2` | Largest defeat pose: fly away, vanish upward, sit, puddle, stagger, or tantrum. |
| `3` | Recovery tail, fade, offscreen retreat, or final cute defeated pose. |

| Enemy | Defeat Type | Concept |
|---|---|---|
| `dark_knight` | `kneel_sulk` | Armor drops into a gloomy kneel. |
| `demon_king` | `royal_tantrum` | Refuses defeat with tiny angry marks. |
| `dragon_knight` | `proud_frustration` | Stomps in frustration but stays upright. |
| `dragon_sorcerer` | `magic_fizzle_sulk` | Staff magic fizzles while posture droops. |
| `drake` | `tiny_cry_flutter` | Flutters lower and cries with ember tears. |
| `fire_bat` | `panicked_flyaway` | Squeaks, sweats, and flies away. |
| `fire_golem` | `ember_fizzle_sulk` | Embers fizzle as it pouts. |
| `forest_lord` | `leafy_cry` | Leaves droop while crying softly. |
| `ghost` | `ghost_vanish_cry` | Sobs and fades upward into wisps. |
| `goblin` | `comic_runaway` | Panics and runs away with dust and sweat. |
| `goblin_archer` | `archer_retreat` | Backs away while clutching the bow. |
| `kobold` | `kobold_scurry` | Squeaks and scurries backward. |
| `lava_dragon` | `proud_lava_tantrum` | Huffs angrily as lava sparks fizzle. |
| `lava_slime` | `slime_cry_puddle` | Melts into a harmless crying puddle. |
| `lich` | `lich_spell_fizzle` | Staff magic fizzles in embarrassment. |
| `lizardman` | `shield_angry_stomp` | Stomps behind the shield. |
| `mushroom_monster` | `mushroom_tear_spores` | Cries and sheds sad spores. |
| `ogre` | `ogre_sad_sit` | Lowers hammer and sits into a pout. |
| `possessed_armor` | `spirit_popout_sulk` | Spirit pops out as armor glow dims. |
| `shaman` | `shaman_ritual_fumble` | Fumbles ritual and cries under headdress. |
| `skeleton` | `bone_rattle_sulk` | Rattles apart slightly, then holds together sadly. |
| `treant` | `treant_leaf_weep` | Droops branches and shakes off sad leaves. |
| `wolf` | `wolf_retreat_sweat` | Jumps back and retreats with sweat and dust. |
| `wolf_pack_leader` | `leader_angry_pout` | Angry proud pout. |
| `wraith` | `wraith_vanish_sulk` | Fades into a sulky wisp. |
| `zombie` | `zombie_dizzy_stagger` | Staggers with a harmless dizzy mark. |

## Enemy Idle Concepts

| Enemy | Motion Type | Animated Parts | Concept |
|---|---|---|---|
| `dark_knight` | `cloak_breath` | cloak, hair, sword | Armor holds steady while hair and cloak shadow drift with a slow breath. |
| `demon_king` | `robe_float` | robe, hair, aura | Pale ruler floats in place; robe hem and long hair lift slightly. |
| `dragon_knight` | `weapon_fire_bob` | staff, flame, tail | Spear flame and tail accents sway while the fighter breathes. |
| `dragon_sorcerer` | `staff_tail_sway` | staff, orb, tail, wings | Staff orb, wings, and tail shift in a magical idle loop. |
| `drake` | `wing_flame_flutter` | wings, flame, tail | Small wing flutter with ember hands pulsing during a hover breath. |
| `fire_bat` | `wing_flutter` | wings, hair, tail | Bat wings flutter while orange hair and tail bounce. |
| `fire_golem` | `heavy_ember_breath` | gauntlets, embers, horns | Heavy stone body dips; lava cracks and gauntlets pulse subtly. |
| `forest_lord` | `antler_leaf_sway` | antlers, hair, leaves | Antlers, hair, and leaf ornaments sway like a light forest breeze. |
| `ghost` | `float_fade` | body, wisp tail, aura | Transparent body floats up and down with a soft fade pulse. |
| `goblin` | `crouch_breath` | hair, knife, ears | Small knife fighter crouches and breathes with a slight hair sway. |
| `goblin_archer` | `bow_ready_breath` | bow, hair, ears | Archer keeps the bow ready while hair and bow arm settle between breaths. |
| `kobold` | `tail_bounce` | tail, hood, axe | Hooded kobold breathes with a small tail and axe-hand bounce. |
| `lava_dragon` | `wing_tail_breath` | wings, tail, lava core | Dark lava dragon breathes; wings and tail silhouette sway. |
| `lava_slime` | `slime_squish` | body, lava glow, droplets | Lava slime squashes and stretches with a warm internal pulse. |
| `lich` | `staff_robe_float` | staff, robe, hair | Staff and robe float while the lich holds a cold casting pose. |
| `lizardman` | `spear_tail_breath` | spear, tail, shield | Spear guard pose with tail and shoulder breathing movement. |
| `mushroom_monster` | `cap_spore_bob` | cap, glow eyes, robe | Mushroom cap bobs and tiny spore-like edges pulse outward. |
| `ogre` | `hammer_heavy_breath` | hammer, hair, arms | Stocky hammer wielder has a heavy chest breath and weapon-hand dip. |
| `possessed_armor` | `spirit_armor_pulse` | shield, hair, spirit glow | Blue spirit armor breathes with a shield and hair glow pulse. |
| `shaman` | `headdress_sway` | headdress, staff, hair | Skull headdress, antlers, and staff ornaments sway during a ritual idle. |
| `skeleton` | `bone_rattle` | shield, sword, bones | Bones rattle with a tiny shield and sword hand bob. |
| `treant` | `moss_leaf_sway` | moss, branches, leaves | Moss cloak and branch edges sway while the trunk body stays rooted. |
| `wolf` | `tail_breath` | tail, ears, hair | Wolf scout breathes with tail silhouette sway. |
| `wolf_pack_leader` | `tail_ear_command_idle` | tail, ears, hair | Pack leader keeps a command pose while ears, hair, and tail sway. |
| `wraith` | `cloak_wisp_float` | cloak, hood, wisp | Hood and cloak float with a small spectral bob. |
| `zombie` | `slump_sway` | hair, arms, torn clothes | Slumped body sways unevenly with a limp breathing motion. |

## Validation Notes

Current artifact set:

- 26 idle source manifests.
- 26 attack source manifests.
- 26 death/cute-defeat source manifests.
- 26 idle ASCII variant manifests.
- 52 additional attack/death ASCII variant manifests.
- 26 idle Unity JSON resources.
- 52 additional attack/death Unity JSON resources.
- Every JSON resource in this pass is `200x88`, `frameCount = 4`.
- No `░` background characters are present in `frameChars`.

Review contact sheet:

```text
tmp/production-ascii-enemy-pipeline/animation_sources/idle_animation_sources_contact_sheet.png
tmp/production-ascii-enemy-pipeline/animation_sources/attack_animation_sources_contact_sheet.png
tmp/production-ascii-enemy-pipeline/animation_sources/death_animation_sources_contact_sheet.png
```

Review per-enemy contact sheets:

```text
tmp/production-ascii-enemy-pipeline/animation_sources/<enemy_id>/attack/<enemy_id>_attack_contact.png
tmp/production-ascii-enemy-pipeline/animation_sources/<enemy_id>/death/<enemy_id>_death_contact.png
```

## Known Limitations

Idle currently uses deterministic image-stage transforms from the source PNGs. That is acceptable only for subtle idle motion.

Attack, hurt, and cute defeat states require bespoke redrawn image frames before ASCII conversion. Do not approve deterministic source-image warps or ASCII-level shifts as final combat animation.
