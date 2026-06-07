from __future__ import annotations

import json
from pathlib import Path

from PIL import Image

import build_ascii_improved as ascii_builder


ROOT = Path(__file__).resolve().parent
ORIGINALS_DIR = ROOT / "originals"
UNITY_RESOURCE_DIR = ROOT.parents[1] / "Assets" / "Resources" / "EnemyAsciiArt"
COLUMNS = 160
ROWS = 80
FRAME_SECONDS = 0.24


def is_source_png(path: Path) -> bool:
    name = path.stem.lower()
    if path.suffix.lower() != ".png":
        return False
    return "candidate" not in name and "contact_sheet" not in name


def source_id(path: Path) -> str:
    stem = path.stem
    marker = "_backup_"
    if marker in stem:
        return stem.split(marker, 1)[0]
    return stem


def source_paths() -> list[Path]:
    paths = [path for path in sorted(ORIGINALS_DIR.glob("*.png")) if is_source_png(path)]
    keep_dir = ORIGINALS_DIR / "Keep"
    if keep_dir.exists():
        paths.extend(path for path in sorted(keep_dir.glob("*.png")) if is_source_png(path))
    return paths


def build_entry(enemy_id: str, source: Path) -> dict:
    image = ascii_builder.fit_on_white(Image.open(source), COLUMNS, ROWS)
    chars, _codes, colors = ascii_builder.build_cells(image, COLUMNS, ROWS, True)
    packed_colors = ["".join(row) for row in colors]
    return {
        "id": enemy_id,
        "columns": COLUMNS,
        "rows": ROWS,
        "frameSeconds": FRAME_SECONDS,
        "chars": chars,
        "colors": packed_colors,
        "source": source.relative_to(ROOT).as_posix(),
    }


def main() -> None:
    UNITY_RESOURCE_DIR.mkdir(parents=True, exist_ok=True)
    by_id: dict[str, Path] = {}
    for path in source_paths():
        enemy_id = source_id(path)
        current = by_id.get(enemy_id)
        if current is None or ("_backup_" in current.stem and "_backup_" not in path.stem):
            by_id[enemy_id] = path

    for enemy_id, source in sorted(by_id.items()):
        entry = build_entry(enemy_id, source)
        out_path = UNITY_RESOURCE_DIR / f"{enemy_id}.json"
        out_path.write_text(json.dumps(entry, ensure_ascii=False, separators=(",", ":")), encoding="utf-8")
        print(f"{enemy_id}\t{source.relative_to(ROOT).as_posix()}\t{out_path}")

    print(f"exported: {len(by_id)}")


if __name__ == "__main__":
    main()
