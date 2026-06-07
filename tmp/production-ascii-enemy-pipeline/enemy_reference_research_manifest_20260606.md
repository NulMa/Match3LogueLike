# Enemy Reference Research Manifest - 2026-06-06

Scope: sprite concept generation for the production ASCII enemy pipeline.

## Ground Rules Applied

- External images and search results were used only for transferable design language: silhouette, materials, pose, expression, and role readability.
- No external reference image was copied, traced, cropped, or stored as production source art.
- Final generated ComfyUI PNGs are under `tmp/production-ascii-enemy-pipeline/originals`.
- `image_gen` model outputs are under `tmp/production-ascii-enemy-pipeline/imagegen`.
- User exclusion for the first pass: do not newly generate `goblin_archer` or `mushroom_monster` in the ComfyUI pass.

## Reference Threads

- Goblin / goblin archer / kobold / wolf scouts: small weapons, oversized ears, low ready poses, ragged scout gear, wary or smug expressions.
- Treant / shaman / forest lord: separate small guardian, ritual caster, and regal ruler through hood, staff/mask, antler crown, and posture.
- Fire / lava / dragon enemies: separate bat, slime, drake, sorcerer, golem, knight, and dragon ruler by wings, jelly material, robe, gauntlets, lance, and crown.
- Undead enemies: separate skeleton, zombie, ghost, wraith, possessed armor, lich, dark knight, and demon king by bone motifs, bandage/stitches, translucency, smoky hem, armor pieces, crown/staff, greatblade, and royal cape.

## Duplicate-Element Checks

- Goblin uses dagger and rogue stance; Goblin Archer uses bow, hood, and quiver.
- Treant uses moss/bark guardian traits; Shaman uses ritual staff, lifted mask, and charms; Forest Lord uses antler crown and monarch posture.
- Wolf uses a dagger scout pose; Wolf Pack Leader uses cloak, fur mantle, and claw gauntlets.
- Drake uses small wings and claw pose; Dragon Knight uses lance and armor motifs; Lava Dragon uses crown, broad wing silhouette, and ruler pose.
- Ghost is soft and translucent; Wraith is hooded, smoky, and narrow; Lich is crowned/staff mage; Skeleton keeps a human face with bone armor motifs.

## ComfyUI Pass

Command:

```powershell
C:\Unity\ComfyUI\.venv\Scripts\python.exe tmp\production-ascii-enemy-pipeline\build_production_pack.py --images-only --skip-id=goblin_archer --skip-id=mushroom_monster
```

Saved originals:

- `tmp/production-ascii-enemy-pipeline/originals/goblin.png`
- `tmp/production-ascii-enemy-pipeline/originals/wolf.png`
- `tmp/production-ascii-enemy-pipeline/originals/treant.png`
- `tmp/production-ascii-enemy-pipeline/originals/kobold.png`
- `tmp/production-ascii-enemy-pipeline/originals/ogre.png`
- `tmp/production-ascii-enemy-pipeline/originals/wolf_pack_leader.png`
- `tmp/production-ascii-enemy-pipeline/originals/shaman.png`
- `tmp/production-ascii-enemy-pipeline/originals/forest_lord.png`
- `tmp/production-ascii-enemy-pipeline/originals/lizardman.png`
- `tmp/production-ascii-enemy-pipeline/originals/fire_bat.png`
- `tmp/production-ascii-enemy-pipeline/originals/lava_slime.png`
- `tmp/production-ascii-enemy-pipeline/originals/drake.png`
- `tmp/production-ascii-enemy-pipeline/originals/dragon_sorcerer.png`
- `tmp/production-ascii-enemy-pipeline/originals/fire_golem.png`
- `tmp/production-ascii-enemy-pipeline/originals/dragon_knight.png`
- `tmp/production-ascii-enemy-pipeline/originals/lava_dragon.png`
- `tmp/production-ascii-enemy-pipeline/originals/skeleton.png`
- `tmp/production-ascii-enemy-pipeline/originals/zombie.png`
- `tmp/production-ascii-enemy-pipeline/originals/ghost.png`
- `tmp/production-ascii-enemy-pipeline/originals/wraith.png`
- `tmp/production-ascii-enemy-pipeline/originals/possessed_armor.png`
- `tmp/production-ascii-enemy-pipeline/originals/lich.png`
- `tmp/production-ascii-enemy-pipeline/originals/dark_knight.png`
- `tmp/production-ascii-enemy-pipeline/originals/demon_king.png`

Existing preserved first-pass file:

- `tmp/production-ascii-enemy-pipeline/originals/goblin_archer.png`

Intentionally absent from first-pass final originals:

- `mushroom_monster`

## Imagegen Pass

Saved `image_gen` outputs:

- `tmp/production-ascii-enemy-pipeline/imagegen/goblin.png`
- `tmp/production-ascii-enemy-pipeline/imagegen/goblin_archer.png`
- `tmp/production-ascii-enemy-pipeline/imagegen/mushroom_monster.png`
- `tmp/production-ascii-enemy-pipeline/imagegen/wolf.png`
- `tmp/production-ascii-enemy-pipeline/imagegen/treant.png`
- `tmp/production-ascii-enemy-pipeline/imagegen/kobold.png`
- `tmp/production-ascii-enemy-pipeline/imagegen/ogre.png`
- `tmp/production-ascii-enemy-pipeline/imagegen/wolf_pack_leader.png`
- `tmp/production-ascii-enemy-pipeline/imagegen/shaman.png`
- `tmp/production-ascii-enemy-pipeline/imagegen/forest_lord.png`

Remaining `image_gen` outputs blocked by repeated tool rate limits:

- `lizardman`
- `fire_bat`
- `lava_slime`
- `drake`
- `dragon_sorcerer`
- `fire_golem`
- `dragon_knight`
- `lava_dragon`
- `skeleton`
- `zombie`
- `ghost`
- `wraith`
- `possessed_armor`
- `lich`
- `dark_knight`
- `demon_king`

## Verification Artifacts

- ComfyUI contact sheet: `tmp/production-ascii-enemy-pipeline/originals_contact_sheet.png`
- Imagegen contact sheet: `tmp/production-ascii-enemy-pipeline/imagegen_contact_sheet.png`

## Notes

- The ComfyUI pass is more sprite-like and smaller-readability friendly.
- The `image_gen` pass is visually richer and more attractive, but several outputs are more detailed than ideal for direct ASCII conversion without simplification.
- `image_gen` rate limiting persisted after short and long cooldowns; generation resumed after a 5-minute cooldown for `forest_lord`, then stopped to avoid leaving ambiguous partially copied files.
