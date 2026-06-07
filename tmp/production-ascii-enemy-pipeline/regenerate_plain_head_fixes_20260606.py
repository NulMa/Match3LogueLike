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
MANIFEST = ROOT / "plain_head_fixes_20260606_manifest.json"

PLAIN_HEAD_BASE_PROMPT = (
    "A polished flat-color anime mobile RPG female fantasy enemy character design, one single chibi girl, "
    "full body, centered composition, three-quarter front view, cute fantasy battle unit, oversized head, "
    "small compact body, clearly feminine anime face, visible stylized hair, large glossy eyes, soft cheeks, "
    "small mouth, readable silhouette at small game size. "
    "Use a clean plain head and hair silhouette with no head accessories. "
    "Species identity is expressed through skin color, ears, scales, outfit, weapon, armor, robe, aura, tail, "
    "wings away from the head, or magical materials."
)

PLAIN_HEAD_NEGATIVE = (
    pack.NEGATIVE_PROMPT
    + ", horns, horned, antlers, antlered, head horns, crown horns, horn ornaments, "
    + "horn-like hair, head spikes, spiked head, head protrusions, demon headgear"
)


@dataclass(frozen=True)
class FixSpec:
    enemy_id: str
    seed: int
    detail: str


FIXES: list[FixSpec] = [
    FixSpec(
        "dark_knight",
        606061301,
        "Plain-head dark knight girl with black straight hair, clean hair silhouette, no helmet, no head accessories. Pale sky-blue skin, cold unsmiling eyes, detached expression, black iron armor motifs, icy blue cape, heavy greatblade, compact grounded stance.",
    ),
    FixSpec(
        "ghost",
        606061302,
        "Plain-head gentle ghost girl with smooth flowing white hair and a clean hair silhouette. White semi-transparent skin, faint blue-cyan translucent dress edges, soft glow, tiny spirit lantern, sad shy eyes, light floating pose.",
    ),
    FixSpec(
        "kobold",
        606061303,
        "Plain-head kobold miner-raider girl with smooth rust-brown hair under a simple scale-pattern hood. Khaki and olive accents, subtle scale patches on cheeks shoulders and tail, one small pickaxe instead of a spear, defiant sharp eyes.",
    ),
    FixSpec(
        "lizardman",
        606061304,
        "Plain-head lizard lancer girl with smooth olive hair and a small soft crest-fin hair clip only. Sleepy half-lidded eyes, scale cheek markings, thin tail, short spear, round shield, khaki olive palette, relaxed guarded stance.",
    ),
    FixSpec(
        "wraith",
        606061305,
        "Plain-hood wraith girl with a simple rounded violet hood and pale bangs, clean hood silhouette, no head accessories. Smoky lower hem, shadow sleeve motifs, glowing drain orb, cold distant eyes, narrow spell-draining pose.",
    ),
]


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
    pack.BASE_PROMPT = PLAIN_HEAD_BASE_PROMPT
    pack.NEGATIVE_PROMPT = PLAIN_HEAD_NEGATIVE
    use_lora = pack.validate_object_info()
    base_by_id = {enemy.enemy_id: enemy for enemy in pack.ENEMIES}
    backup_dir = backup_targets(FIXES)
    results: list[dict] = []

    for index, fix in enumerate(FIXES, start=1):
        base = base_by_id[fix.enemy_id]
        enemy = pack.EnemySpec(base.enemy_id, base.name, base.korean_name, base.act, base.rank, fix.seed, fix.detail)
        print(f"[{index}/{len(FIXES)}] queued {enemy.enemy_id}", flush=True)
        prompt_id = pack.post_prompt(pack.build_workflow(enemy, use_lora))
        saved = pack.wait_and_copy(prompt_id, enemy)
        print(f"[{index}/{len(FIXES)}] saved {saved}", flush=True)
        results.append({"enemyId": enemy.enemy_id, "seed": enemy.seed, "prompt": pack.positive_prompt(enemy), "output": str(saved)})

    MANIFEST.write_text(
        json.dumps({"generatedAt": time.strftime("%Y-%m-%d %H:%M:%S"), "backupDir": str(backup_dir), "results": results}, ensure_ascii=False, indent=2),
        encoding="utf-8",
    )
    print(MANIFEST, flush=True)


if __name__ == "__main__":
    main()
