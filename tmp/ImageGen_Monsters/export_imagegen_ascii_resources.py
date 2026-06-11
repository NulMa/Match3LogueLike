from __future__ import annotations

import argparse
import json
import sys
from pathlib import Path

from PIL import Image


ROOT = Path(__file__).resolve().parent
PROJECT_ROOT = ROOT.parents[1]
PIPELINE_ROOT = PROJECT_ROOT / "tmp" / "production-ascii-enemy-pipeline"
UNITY_RESOURCE_DIR = PROJECT_ROOT / "Assets" / "Resources" / "EnemyAsciiArt"
PREVIEW_ROOT = ROOT / "_ascii_previews"
STATES = ("idle", "attack", "death")
FRAME_SECONDS = {
    "idle": 0.24,
    "attack": 0.14,
    "death": 0.22,
}

sys.path.insert(0, str(PIPELINE_ROOT))
import build_ascii_improved as ascii_builder  # noqa: E402


def resource_name(enemy_id: str, state: str) -> str:
    return enemy_id if state == "idle" else f"{enemy_id}_{state}"


def split_pose_sheet(path: Path) -> list[Image.Image]:
    image = Image.open(path).convert("RGBA")
    if image.size != (3072, 512):
        raise ValueError(f"{path} must be 3072x512, got {image.size[0]}x{image.size[1]}")

    frame_width = image.width // 4
    return [
        image.crop((index * frame_width, 0, (index + 1) * frame_width, image.height))
        for index in range(4)
    ]


def build_resource(enemy_id: str, state: str, source: Path, columns: int, rows: int) -> dict:
    frame_chars: list[str] = []
    frame_colors: list[str] = []

    for frame in split_pose_sheet(source):
        fitted = ascii_builder.fit_on_white(frame, columns, rows)
        chars, _codes, colors = ascii_builder.build_cells(fitted, columns, rows, True)
        frame_chars.extend(chars)
        frame_colors.extend("".join(row) for row in colors)

    relative_source = source.relative_to(PROJECT_ROOT).as_posix()
    return {
        "columns": columns,
        "rows": rows,
        "state": state,
        "frameSeconds": FRAME_SECONDS[state],
        "frameCount": 4,
        "sourceReference": relative_source,
        "motionType": f"imagegen_clean_{state}",
        "motion": f"imagegen clean {enemy_id} {state} animation converted to runtime ASCII",
        "frameSources": [f"{relative_source}#frame{index}" for index in range(4)],
        "chars": frame_chars[:rows],
        "colors": frame_colors[:rows],
        "frameChars": frame_chars,
        "frameColors": frame_colors,
    }


def validate_resource(enemy_id: str, state: str, resource: dict, columns: int, rows: int) -> None:
    frame_count = resource["frameCount"]
    if len(resource["frameChars"]) != rows * frame_count:
        raise ValueError(f"{enemy_id} {state}: frameChars row count mismatch")
    if len(resource["frameColors"]) != rows * frame_count:
        raise ValueError(f"{enemy_id} {state}: frameColors row count mismatch")
    if any(len(row) != columns for row in resource["frameChars"]):
        raise ValueError(f"{enemy_id} {state}: frameChars width mismatch")
    if any(len(row) != columns * 6 for row in resource["frameColors"]):
        raise ValueError(f"{enemy_id} {state}: frameColors width mismatch")
    if any("\u2591" in row for row in resource["frameChars"]):
        raise ValueError(f"{enemy_id} {state}: background shade character found")


def write_preview(enemy_id: str, state: str, resource: dict, columns: int, rows: int) -> None:
    out_dir = PREVIEW_ROOT / enemy_id / f"{state}_{columns}x{rows}"
    out_dir.mkdir(parents=True, exist_ok=True)

    parts: list[str] = []
    frame_chars = resource["frameChars"]
    for frame_index in range(resource["frameCount"]):
        start = frame_index * rows
        end = start + rows
        parts.append(
            f"--- frame {frame_index} {enemy_id} {state} {columns}x{rows} ---\n"
            + "\n".join(frame_chars[start:end])
        )

    (out_dir / f"{enemy_id}_{state}_{columns}x{rows}_preview.txt").write_text(
        "\n\n".join(parts) + "\n",
        encoding="utf-8",
    )
    (out_dir / f"{enemy_id}_{state}_{columns}x{rows}_manifest.json").write_text(
        json.dumps(
            {
                "id": enemy_id,
                "state": state,
                "columns": columns,
                "rows": rows,
                "sourceReference": resource["sourceReference"],
                "unityResource": f"Assets/Resources/EnemyAsciiArt/{resource_name(enemy_id, state)}.json",
            },
            ensure_ascii=False,
            indent=2,
        ),
        encoding="utf-8",
    )


def export_all(columns: int, rows: int) -> int:
    UNITY_RESOURCE_DIR.mkdir(parents=True, exist_ok=True)
    exported = 0

    enemy_dirs = sorted(path for path in ROOT.iterdir() if path.is_dir() and not path.name.startswith("_"))
    for enemy_dir in enemy_dirs:
        enemy_id = enemy_dir.name
        for state in STATES:
            source = enemy_dir / f"{enemy_id}_{state}_clean_pose.png"
            if not source.exists():
                raise FileNotFoundError(source)

            resource = build_resource(enemy_id, state, source, columns, rows)
            validate_resource(enemy_id, state, resource, columns, rows)
            out_path = UNITY_RESOURCE_DIR / f"{resource_name(enemy_id, state)}.json"
            out_path.write_text(json.dumps(resource, ensure_ascii=False, separators=(",", ":")), encoding="utf-8")
            write_preview(enemy_id, state, resource, columns, rows)
            print(f"{enemy_id}\t{state}\t{columns}x{rows}\t{out_path}")
            exported += 1

    return exported


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--columns", type=int, default=200)
    parser.add_argument("--rows", type=int, default=88)
    args = parser.parse_args()

    exported = export_all(args.columns, args.rows)
    print(f"exported: {exported}")


if __name__ == "__main__":
    main()
