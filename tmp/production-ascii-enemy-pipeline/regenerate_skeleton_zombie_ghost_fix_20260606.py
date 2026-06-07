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
MANIFEST = ROOT / "skeleton_zombie_ghost_fix_20260606_manifest.json"

BASE_PROMPT = (
    "A polished flat-color anime mobile RPG female fantasy enemy sprite, one single chibi girl, "
    "full body, centered composition, three-quarter front view, oversized head, compact body, "
    "expressive anime face, readable silhouette at small game size. "
    "Use a clean plain head and hair silhouette with no head accessories and no pointed decorations. "
    "Monster identity comes from skin color, eye color, body material, outfit wear, armor, aura, or props. "
    "Simple animation-ready pose, modest fantasy outfit."
)

STYLE_PROMPT = (
    "Flat color, clean cel-shaded anime color blocks, subtle dark edge shapes, limited palette, "
    "high contrast, plain white background, no scenery, no text, no watermark."
)

NEGATIVE_PROMPT = (
    pack.NEGATIVE_PROMPT
    + ", horns, horn, horned, antlers, antler, headpiece, crown, tiara, helmet, skull horns, "
    + "head spikes, spiked hood, pointed hood tips, horn-shaped hair, head protrusions, "
    + "decorations on top of head, extra head accessories"
)


@dataclass(frozen=True)
class FixSpec:
    enemy_id: str
    seed: int
    detail: str


SPECS: list[FixSpec] = [
    FixSpec(
        "skeleton",
        606061601,
        "Rough skeleton-themed girl with a plain smooth skull-like head shape and simple short gray-white hair, grayish bone skin tone, uneven bone motifs, shabby improvised armor, scratched gray shield, small sword, cyan eye glow, dusty worn defensive gear, less clean and less human, compact guarded pose.",
    ),
    FixSpec(
        "zombie",
        606061602,
        "Dirty vacant zombie girl with plain messy bob hair, very pale green-gray skin, stained ragged dress, stitched cheek marks, bandaged arm, heavy dark circles under the eyes, unfocused eyes, slack silly mouth, weak slouching pose, grimy but no gore.",
    ),
    FixSpec(
        "ghost",
        606061603,
        "Gentle transparent spirit girl with smooth flowing pale sky-blue hair, pale sky-blue translucent body, see-through arms and legs, transparent dress edges, soft cyan glow, faint visible body silhouette, sad shy eyes, light floating pose. The body should feel semi-transparent rather than solid white.",
    ),
]


def positive_prompt(spec: FixSpec) -> str:
    return f"{BASE_PROMPT} {spec.detail} {STYLE_PROMPT}"


def backup_targets(specs: list[FixSpec]) -> Path:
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

    original_base = pack.BASE_PROMPT
    original_style = pack.STYLE_PROMPT
    original_negative = pack.NEGATIVE_PROMPT
    pack.BASE_PROMPT = BASE_PROMPT
    pack.STYLE_PROMPT = STYLE_PROMPT
    pack.NEGATIVE_PROMPT = NEGATIVE_PROMPT
    try:
        for index, spec in enumerate(SPECS, start=1):
            base = base_by_id[spec.enemy_id]
            enemy = pack.EnemySpec(base.enemy_id, base.name, base.korean_name, base.act, base.rank, spec.seed, spec.detail)
            print(f"[{index}/{len(SPECS)}] queued {enemy.enemy_id}", flush=True)
            prompt_id = pack.post_prompt(pack.build_workflow(enemy, use_lora))
            saved = pack.wait_and_copy(prompt_id, enemy)
            print(f"[{index}/{len(SPECS)}] saved {saved}", flush=True)
            results.append({"enemyId": enemy.enemy_id, "seed": spec.seed, "prompt": positive_prompt(spec), "output": str(saved)})
    finally:
        pack.BASE_PROMPT = original_base
        pack.STYLE_PROMPT = original_style
        pack.NEGATIVE_PROMPT = original_negative

    MANIFEST.write_text(
        json.dumps({"generatedAt": time.strftime("%Y-%m-%d %H:%M:%S"), "backupDir": str(backup_dir), "results": results}, ensure_ascii=False, indent=2),
        encoding="utf-8",
    )
    print(MANIFEST, flush=True)


if __name__ == "__main__":
    main()
