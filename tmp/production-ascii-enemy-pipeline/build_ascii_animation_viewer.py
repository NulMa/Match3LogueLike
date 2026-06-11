from __future__ import annotations

import argparse
from pathlib import Path

from build_ascii_animation_clip_viewer import DEFAULT_OUTPUT as CLIP_VIEWER_OUTPUT
from build_ascii_animation_clip_viewer import html_document, load_pack


ROOT = Path(__file__).resolve().parent
DEFAULT_OUTPUT = ROOT / "ascii_enemy_idle_animation_viewer.html"


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", type=Path, default=DEFAULT_OUTPUT)
    args = parser.parse_args()
    pack = load_pack()
    args.out.write_text(html_document(pack), encoding="utf-8")
    print(args.out)
    print(f"enemies: {pack['enemyCount']}")
    print(f"clips: {pack['clipCount']}")
    if args.out != CLIP_VIEWER_OUTPUT:
        print(f"all-clips default: {CLIP_VIEWER_OUTPUT}")


if __name__ == "__main__":
    main()
