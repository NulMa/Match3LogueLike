from __future__ import annotations

import json
import shutil
import time
from dataclasses import dataclass
from pathlib import Path

import build_production_pack as pack


ROOT = Path(__file__).resolve().parent
ORIGINALS_DIR = ROOT / "originals"
BACKUP_ROOT = ORIGINALS_DIR / "RevisionBackups"
MANIFEST = ROOT / "requested_revisions_20260606_manifest.json"


@dataclass(frozen=True)
class RevisionSpec:
    enemy_id: str
    seed: int
    detail: str


REVISIONS: list[RevisionSpec] = [
    RevisionSpec(
        "dark_knight",
        606061001,
        "Design revision: dark knight girl with pale sky-blue skin, no horns, no horned headpiece, no crown horns. Black iron armor motifs, icy blue cape, heavy greatblade, visible black hair, cold distant eyes, narrow unsmiling mouth, emotionally detached expression. Keep a compact grounded stance and a clear feminine chibi face.",
    ),
    RevisionSpec(
        "demon_king",
        606061002,
        "Design revision: demon queen boss with long white hair, pale skin, red eyes, red-and-black point color palette, royal black cape with red lining, small red-black demon tail, sigil shield. Confident dangerous monarch expression, glossy red eyes, compact battle stance. Avoid gold as a major accent.",
    ),
    RevisionSpec(
        "ghost",
        606061003,
        "Design revision: gentle ghost girl with no horns and no horn-like hair ornaments. White skin with semi-transparent ghostly body, faint blue-cyan translucency on dress edges, flowing white hair wisps, soft glow, one small spirit lantern. Kind sad eyes, faint shy smile, light floating pose.",
    ),
    RevisionSpec(
        "goblin",
        606061004,
        "Design revision: goblin rogue girl with vivid green skin, black messy hair, large sideways pointed goblin ears, sharp slanted eyes, visible small fangs, ragged warm-brown poncho, rope belt, one small curved dagger held low. Mischievous predatory grin and low ready pose.",
    ),
    RevisionSpec(
        "kobold",
        606061005,
        "Design revision: kobold miner-raider girl with khaki and olive accent palette, no horns, no horn hair ornaments, subtle scale patches on cheeks, shoulders, and tail. Rust-brown hair, thin pointed tail, scrappy leather wraps, one small pickaxe instead of a spear. Defiant eyes and quick forward stance.",
    ),
    RevisionSpec(
        "lava_dragon",
        606061006,
        "Design revision: lava dragon queen girl with visible molten lava identity. Obsidian-black skin accents, molten orange cracks, broad dark wings, horn crown, long tail, mouth open in a dumb drooling expression with glowing lava dripping from the mouth like saliva. Silly vacant eyes but still a boss silhouette.",
    ),
    RevisionSpec(
        "lava_slime",
        606061007,
        "Design revision: lava slime girl whose skin and hair are entirely soft wobbling molten lava material. Translucent orange-red jelly body, glossy liquid hair, black basalt flecks embedded in the slime, molten skirt shape, bubble crown. Playful bouncing pose and soft silly smile.",
    ),
    RevisionSpec(
        "lizardman",
        606061008,
        "Design revision: lizard lancer girl with no horns and no horn-like ornaments. Olive hair, sleepy half-lidded eyes, scale cheek markings, crest-fin hair accents, thin tail, short spear and round shield. Khaki olive palette, guarded relaxed stance.",
    ),
    RevisionSpec(
        "ogre",
        606061009,
        "Design revision: ogre bruiser girl with lower-saturation moss green skin, sharp intimidating eyes, large visible fangs, slightly muscular inverted-triangle upper body within chibi proportions, sturdy arms, thick side ponytail, patchwork skirt, one oversized wooden club. Fierce confident expression.",
    ),
    RevisionSpec(
        "possessed_armor",
        606061010,
        "Design revision: possessed armor spirit girl. Keep the cold steel armor pieces, pauldron, floating gauntlet, and mirror shield, but make the inner body semi-transparent with blue-violet ghost skin and visible spirit glow. Anxious haunted eyes, defensive posture, face visible through the spirit body.",
    ),
    RevisionSpec(
        "skeleton",
        606061011,
        "Design revision: skeleton enemy girl less human and less clean. Grayish bone skin tone, rough uneven bone motifs, shabby improvised armor, scratched gray shield, small sword, skull hair ornament, cyan eye glow. Crude defensive gear, dusty and worn, not pure white, still a readable chibi face.",
    ),
    RevisionSpec(
        "wraith",
        606061012,
        "Design revision: wraith girl with no horns and no horn-like ornaments. Violet hood, pale bangs, smoky lower hem, shadow sleeve motifs, glowing drain orb, cold distant eyes, narrow spell-draining pose. Make the silhouette hooded and smoky, not demonic.",
    ),
    RevisionSpec(
        "zombie",
        606061013,
        "Design revision: zombie girl dirtier and dumber-looking. Very pale green-gray skin, messy bob hair, stained ragged dress, stitched cheek marks, bandaged arm, heavy dark circles under the eyes, vacant unfocused eyes, slack silly mouth, weak slouching pose. Cute but grimy undead mood, no gore.",
    ),
]


def enemy_lookup() -> dict[str, pack.EnemySpec]:
    return {enemy.enemy_id: enemy for enemy in pack.ENEMIES}


def backup_targets(specs: list[RevisionSpec]) -> Path:
    timestamp = time.strftime("%Y%m%d_%H%M%S")
    backup_dir = BACKUP_ROOT / timestamp
    backup_dir.mkdir(parents=True, exist_ok=False)
    for spec in specs:
        source = ORIGINALS_DIR / f"{spec.enemy_id}.png"
        if source.exists():
            shutil.copy2(source, backup_dir / source.name)
    return backup_dir


def revised_enemy(base: pack.EnemySpec, revision: RevisionSpec) -> pack.EnemySpec:
    return pack.EnemySpec(
        base.enemy_id,
        base.name,
        base.korean_name,
        base.act,
        base.rank,
        revision.seed,
        revision.detail,
    )


def main() -> None:
    use_lora = pack.validate_object_info()
    base_by_id = enemy_lookup()
    backup_dir = backup_targets(REVISIONS)
    results: list[dict] = []

    for index, revision in enumerate(REVISIONS, start=1):
        base = base_by_id[revision.enemy_id]
        enemy = revised_enemy(base, revision)
        print(f"[{index}/{len(REVISIONS)}] queued {enemy.enemy_id}", flush=True)
        prompt_id = pack.post_prompt(pack.build_workflow(enemy, use_lora))
        saved = pack.wait_and_copy(prompt_id, enemy)
        print(f"[{index}/{len(REVISIONS)}] saved {saved}", flush=True)
        results.append(
            {
                "enemyId": enemy.enemy_id,
                "name": enemy.name,
                "seed": enemy.seed,
                "prompt": pack.positive_prompt(enemy),
                "output": str(saved),
            }
        )

    MANIFEST.write_text(
        json.dumps(
            {
                "generatedAt": time.strftime("%Y-%m-%d %H:%M:%S"),
                "backupDir": str(backup_dir),
                "modelStack": {
                    "unet": pack.UNET,
                    "clip": pack.CLIP,
                    "vae": pack.VAE,
                    "lora": pack.LORA if use_lora else None,
                    "loraStrength": pack.LORA_STRENGTH if use_lora else None,
                    "steps": 9,
                    "cfg": 1.0,
                    "sampler": "euler",
                    "scheduler": "simple",
                },
                "results": results,
            },
            ensure_ascii=False,
            indent=2,
        ),
        encoding="utf-8",
    )
    print(MANIFEST, flush=True)


if __name__ == "__main__":
    main()
