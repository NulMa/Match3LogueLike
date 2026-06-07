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
MANIFEST = ROOT / "no_horn_fixes_20260606_manifest.json"

NO_HORN_NEGATIVE = (
    pack.NEGATIVE_PROMPT
    + ", horns, horn, antlers, antler, horned headpiece, horn ornaments, horn-like hair, "
    + "spikes on head, protrusions from head, demon horns, animal horns, crown horns"
)

NO_HORN_BASE_PROMPT = (
    "A polished flat-color anime mobile RPG female fantasy enemy character design, one single chibi girl, "
    "full body, centered composition, three-quarter front view, cute fantasy battle unit, oversized head, "
    "small compact body, clearly feminine anime face, visible stylized hair, large glossy eyes, soft cheeks, "
    "small mouth, readable silhouette at small game size. "
    "Absolutely smooth head silhouette with no horns and no antlers. "
    "Species identity must be expressed only through skin color, ears, scales, outfit, weapon, armor, robe, aura, "
    "tail, wings away from the head, or magical materials. "
    "Do not use horns, antlers, horned headpieces, or horn-shaped hair ornaments for any character."
)


@dataclass(frozen=True)
class FixSpec:
    enemy_id: str
    seed: int
    detail: str


FIXES: list[FixSpec] = [
    FixSpec(
        "dark_knight",
        606061201,
        "Strict no-horn revision: hornless dark knight girl with a smooth head silhouette, plain black hair, no head protrusions, no horn ornaments, no antlers, no crown horns. Pale sky-blue skin, cold unsmiling eyes, detached expression, black iron armor motifs, icy blue cape, heavy greatblade, compact grounded stance.",
    ),
    FixSpec(
        "ghost",
        606061202,
        "Strict no-horn revision: hornless gentle ghost girl with smooth flowing white hair only, no head protrusions, no horn ornaments, no antlers, no animal ears. White semi-transparent skin, faint blue-cyan translucent dress edges, soft glow, tiny spirit lantern, sad shy eyes, light floating pose.",
    ),
    FixSpec(
        "kobold",
        606061203,
        "Strict no-horn revision: hornless kobold miner-raider girl with smooth rust-brown hair and scale-pattern hood, no head protrusions, no horn ornaments, no antlers. Khaki and olive accents, subtle scale patches on cheeks shoulders and tail, one small pickaxe instead of a spear, defiant sharp eyes.",
    ),
    FixSpec(
        "lizardman",
        606061204,
        "Strict no-horn revision: hornless lizard lancer girl with smooth olive hair and small crest-fin hair accents only, no head protrusions, no horn ornaments, no antlers. Sleepy half-lidded eyes, scale cheek markings, thin tail, short spear, round shield, khaki olive palette.",
    ),
    FixSpec(
        "wraith",
        606061205,
        "Strict no-horn revision: hornless wraith girl with a plain violet hood and pale bangs, smooth hood silhouette, no head protrusions, no horn ornaments, no antlers, not demonic. Smoky lower hem, shadow sleeve motifs, glowing drain orb, cold distant eyes, narrow spell-draining pose.",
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
    pack.BASE_PROMPT = NO_HORN_BASE_PROMPT
    pack.NEGATIVE_PROMPT = NO_HORN_NEGATIVE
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
        results.append(
            {
                "enemyId": enemy.enemy_id,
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
