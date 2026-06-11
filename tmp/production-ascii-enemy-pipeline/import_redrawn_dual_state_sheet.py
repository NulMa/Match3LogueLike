from __future__ import annotations

import argparse
from pathlib import Path

from PIL import Image

from import_redrawn_pose_sheet import ROOT, import_sheet


def split_dual_sheet(enemy_id: str, sheet_path: Path) -> None:
    if not sheet_path.exists():
        raise FileNotFoundError(sheet_path)

    sheet = Image.open(sheet_path).convert("RGB")
    half_height = sheet.height // 2
    temp_dir = ROOT / "redrawn_pose_import_tmp"
    temp_dir.mkdir(parents=True, exist_ok=True)

    rows = {
        "attack": sheet.crop((0, 0, sheet.width, half_height)),
        "death": sheet.crop((0, half_height, sheet.width, sheet.height)),
    }
    for state, image in rows.items():
        temp_path = temp_dir / f"{enemy_id}_{state}_row.png"
        image.save(temp_path)
        import_sheet(enemy_id, state, temp_path, 4)
        temp_path.unlink()

    if temp_dir.exists() and not any(temp_dir.iterdir()):
        temp_dir.rmdir()


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--enemy-id", required=True)
    parser.add_argument("--sheet", type=Path, required=True)
    args = parser.parse_args()

    sheet = args.sheet if args.sheet.is_absolute() else ROOT / args.sheet
    split_dual_sheet(args.enemy_id, sheet)
    print(f"{args.enemy_id}\tattack/death\tredrawn pose dual sheet")


if __name__ == "__main__":
    main()
