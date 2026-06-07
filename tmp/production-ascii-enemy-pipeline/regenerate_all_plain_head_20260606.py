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
MANIFEST = ROOT / "all_plain_head_20260606_manifest.json"

PLAIN_HEAD_BASE_PROMPT = (
    "A polished flat-color anime mobile RPG female fantasy enemy sprite, one single chibi girl, "
    "full body, centered composition, three-quarter front view, oversized head, compact body, "
    "clearly feminine anime face, expressive eyes, soft cheeks, small mouth, readable silhouette at small game size. "
    "The head silhouette is smooth and plain: simple hair, simple ears when needed, no head accessories, no pointed decorations. "
    "Monster identity comes from skin color, eye color, outfit material, weapon, armor, aura, tail, body material, or wings placed behind the body away from the head. "
    "Simple animation-ready pose, modest fantasy outfit."
)

PLAIN_HEAD_STYLE = (
    "Flat color, clean cel-shaded anime color blocks, subtle dark edge shapes, limited palette, "
    "high contrast, plain white background, no scenery, no text, no watermark."
)

PLAIN_HEAD_NEGATIVE = (
    pack.NEGATIVE_PROMPT
    + ", horns, horn, horned, antlers, antler, headpiece, crown, tiara, helmet, head spikes, "
    + "spiked hood, pointed hood tips, horn-shaped hair, head protrusions, animal horns, bone horns, "
    + "decorations on top of head, extra head accessories"
)


@dataclass(frozen=True)
class PlainHeadSpec:
    enemy_id: str
    seed: int
    detail: str


SPECS: list[PlainHeadSpec] = [
    PlainHeadSpec(
        "dark_knight",
        606061501,
        "Plain black-haired cold knight girl, pale sky-blue skin, detached narrow eyes, unsmiling mouth, black iron armor motifs, icy blue cape, heavy greatblade held low, compact grounded stance. Smooth hair silhouette and clean forehead.",
    ),
    PlainHeadSpec(
        "demon_king",
        606061502,
        "Underworld queen boss girl, long white hair, pale skin, red eyes, red and black point color palette, royal black cape with red lining, small red-black tail, sigil shield, confident dangerous monarch expression. Smooth hair silhouette and clean forehead.",
    ),
    PlainHeadSpec(
        "ghost",
        606061503,
        "Gentle spirit girl, smooth flowing white hair, white semi-transparent skin, faint blue-cyan translucent dress edges, soft glow, tiny spirit lantern, sad shy eyes, light floating pose. Smooth hair silhouette and clean forehead.",
    ),
    PlainHeadSpec(
        "goblin",
        606061504,
        "Goblin rogue girl, vivid green skin, black messy hair, large sideways pointed ears, sharp slanted eyes, visible small fangs, ragged warm-brown poncho, rope belt, one small curved dagger held low, mischievous predatory grin.",
    ),
    PlainHeadSpec(
        "kobold",
        606061505,
        "Kobold miner-raider girl with smooth rust-brown hair under a rounded scale-pattern hood, khaki and olive accents, subtle scale patches on cheeks shoulders and tail, one small pickaxe instead of a spear, defiant sharp eyes.",
    ),
    PlainHeadSpec(
        "lava_dragon",
        606061506,
        "Lava-winged ruler girl with obsidian-black body accents, molten orange cracks across outfit and skin markings, broad dark wings behind the body far from the head, long tail, mouth open in a dumb vacant expression with glowing lava dripping from the mouth like saliva.",
    ),
    PlainHeadSpec(
        "lava_slime",
        606061507,
        "Lava slime girl whose skin and hair are entirely soft wobbling molten lava material, translucent orange-red jelly body, glossy liquid hair, black basalt flecks embedded in the slime, molten skirt shape, playful bouncing pose, silly smile.",
    ),
    PlainHeadSpec(
        "lizardman",
        606061508,
        "Lizard lancer girl with smooth olive hair, sleepy half-lidded eyes, scale cheek markings, thin tail, short spear, round shield, khaki olive palette, relaxed guarded stance. Species reads through scales and tail only.",
    ),
    PlainHeadSpec(
        "ogre",
        606061509,
        "Ogre bruiser girl with lower-saturation moss green skin, sharp intimidating eyes, large visible fangs, slightly muscular inverted-triangle upper body within chibi proportions, sturdy arms, thick side ponytail, patchwork skirt, one oversized wooden club, fierce confident expression.",
    ),
    PlainHeadSpec(
        "possessed_armor",
        606061510,
        "Possessed armor spirit girl: solid cold steel armor pieces outside, but the inner body is translucent blue-violet ghost material with see-through skin, glowing spirit core, ethereal transparent arms and face, mirror shield, anxious haunted eyes.",
    ),
    PlainHeadSpec(
        "skeleton",
        606061511,
        "Rough skeleton-themed girl, grayish bone skin tone, uneven bone motifs, shabby improvised armor, scratched gray shield, small sword, cyan eye glow, dusty worn defensive gear, less clean and less human, compact guarded pose.",
    ),
    PlainHeadSpec(
        "wraith",
        606061512,
        "Wraith girl with simple rounded violet cloak hood, pale bangs, smoky lower hem, shadow sleeve motifs, glowing drain orb, cold distant eyes, narrow spell-draining pose. Smooth rounded hood silhouette.",
    ),
    PlainHeadSpec(
        "zombie",
        606061513,
        "Dirty vacant zombie girl, very pale green-gray skin, messy bob hair, stained ragged dress, stitched cheek marks, bandaged arm, heavy dark circles under the eyes, unfocused eyes, slack silly mouth, weak slouching pose.",
    ),
]


def positive_prompt(spec: PlainHeadSpec) -> str:
    return f"{PLAIN_HEAD_BASE_PROMPT} {spec.detail} {PLAIN_HEAD_STYLE}"


def build_workflow(enemy: pack.EnemySpec, use_lora: bool) -> dict:
    original_positive = pack.positive_prompt
    original_negative = pack.NEGATIVE_PROMPT
    try:
        pack.positive_prompt = lambda _enemy: positive_prompt(next(spec for spec in SPECS if spec.enemy_id == _enemy.enemy_id))
        pack.NEGATIVE_PROMPT = PLAIN_HEAD_NEGATIVE
        return pack.build_workflow(enemy, use_lora)
    finally:
        pack.positive_prompt = original_positive
        pack.NEGATIVE_PROMPT = original_negative


def backup_targets(specs: list[PlainHeadSpec]) -> Path:
    timestamp = time.strftime("%Y%m%d_%H%M%S")
    backup_dir = BACKUP_ROOT / timestamp
    backup_dir.mkdir(parents=True, exist_ok=False)
    for spec in specs:
        source = ORIGINALS_DIR / f"{spec.enemy_id}.png"
        if source.exists():
            shutil.copy2(source, backup_dir / source.name)
    return backup_dir


def main() -> None:
    use_lora = pack.validate_object_info()
    base_by_id = {enemy.enemy_id: enemy for enemy in pack.ENEMIES}
    backup_dir = backup_targets(SPECS)
    results: list[dict] = []

    for index, spec in enumerate(SPECS, start=1):
        base = base_by_id[spec.enemy_id]
        enemy = pack.EnemySpec(base.enemy_id, base.name, base.korean_name, base.act, base.rank, spec.seed, spec.detail)
        print(f"[{index}/{len(SPECS)}] queued {enemy.enemy_id}", flush=True)
        prompt_id = pack.post_prompt(build_workflow(enemy, use_lora))
        saved = pack.wait_and_copy(prompt_id, enemy)
        print(f"[{index}/{len(SPECS)}] saved {saved}", flush=True)
        results.append({"enemyId": enemy.enemy_id, "seed": spec.seed, "prompt": positive_prompt(spec), "output": str(saved)})

    MANIFEST.write_text(
        json.dumps(
            {"generatedAt": time.strftime("%Y-%m-%d %H:%M:%S"), "backupDir": str(backup_dir), "results": results},
            ensure_ascii=False,
            indent=2,
        ),
        encoding="utf-8",
    )
    print(MANIFEST, flush=True)


if __name__ == "__main__":
    main()
