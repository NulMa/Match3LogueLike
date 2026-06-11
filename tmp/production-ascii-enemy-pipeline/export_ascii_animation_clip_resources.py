from __future__ import annotations

import argparse
import json
import sys
from pathlib import Path

from PIL import Image


ROOT = Path(__file__).resolve().parent
UNITY_RESOURCE_DIR = ROOT.parents[1] / "Assets" / "Resources" / "EnemyAsciiArt"
ASCII_VARIANTS_DIR = ROOT / "ascii_variants"
FRAME_SECONDS_BY_STATE = {
    "idle": 0.24,
    "attack": 0.14,
    "death": 0.22,
}

sys.path.insert(0, str(ROOT))
import build_ascii_improved as ascii_builder  # noqa: E402


def source_manifest_paths(enemy_id: str | None, states: set[str]) -> list[Path]:
    paths = sorted((ROOT / "animation_sources").glob("*/*/*_source_manifest.json"))
    selected: list[Path] = []
    for path in paths:
        if enemy_id and path.parent.parent.name != enemy_id:
            continue
        state = path.parent.name
        if state in states:
            selected.append(path)
    return selected


def resource_name(enemy_id: str, state: str) -> str:
    if state == "idle":
        return enemy_id
    return f"{enemy_id}_{state}"


def build_resource(manifest_path: Path, columns: int, rows: int) -> dict:
    manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
    state = manifest["state"]
    frame_paths = [ROOT / frame for frame in manifest["frames"]]
    frame_chars: list[str] = []
    frame_colors: list[str] = []
    for frame_path in frame_paths:
        image = ascii_builder.fit_on_white(Image.open(frame_path), columns, rows)
        chars, _codes, colors = ascii_builder.build_cells(image, columns, rows, True)
        frame_chars.extend(chars)
        frame_colors.extend("".join(row) for row in colors)

    return {
        "columns": columns,
        "rows": rows,
        "state": state,
        "frameSeconds": FRAME_SECONDS_BY_STATE.get(state, 0.24),
        "frameCount": len(frame_paths),
        "sourceReference": manifest.get("generatedReference") or manifest.get("sourceReference", ""),
        "motionType": manifest["motionType"],
        "motion": manifest["motionConcept"],
        "frameSources": manifest["frames"],
        "chars": frame_chars[:rows],
        "colors": frame_colors[:rows],
        "frameChars": frame_chars,
        "frameColors": frame_colors,
    }


def write_preview(enemy_id: str, state: str, resource: dict, columns: int, rows: int) -> None:
    out_dir = ASCII_VARIANTS_DIR / enemy_id / f"{state}_{columns}x{rows}"
    out_dir.mkdir(parents=True, exist_ok=True)
    parts: list[str] = []
    frame_chars = resource["frameChars"]
    for frame_index in range(resource["frameCount"]):
        start = frame_index * rows
        end = start + rows
        parts.append(f"--- frame {frame_index} {enemy_id} {state} {columns}x{rows} ---\n" + "\n".join(frame_chars[start:end]))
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
                "sourceManifest": f"animation_sources/{enemy_id}/{state}/{enemy_id}_{state}_source_manifest.json",
                "unityResource": f"Assets/Resources/EnemyAsciiArt/{resource_name(enemy_id, state)}.json",
            },
            ensure_ascii=False,
            indent=2,
        ),
        encoding="utf-8",
    )


def validate_resource(enemy_id: str, state: str, resource: dict, columns: int, rows: int) -> None:
    frame_count = resource["frameCount"]
    if len(resource["frameChars"]) != rows * frame_count:
        raise ValueError(f"{enemy_id} {state}: frameChars row count mismatch")
    if len(resource["frameColors"]) != rows * frame_count:
        raise ValueError(f"{enemy_id} {state}: frameColors row count mismatch")
    if any(len(row) != columns for row in resource["frameChars"]):
        raise ValueError(f"{enemy_id} {state}: char row width mismatch")
    if any(len(row) != columns * 6 for row in resource["frameColors"]):
        raise ValueError(f"{enemy_id} {state}: color row width mismatch")
    if any("\u2591" in row for row in resource["frameChars"]):
        raise ValueError(f"{enemy_id} {state}: background shade character found")


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--columns", type=int, default=200)
    parser.add_argument("--rows", type=int, default=88)
    parser.add_argument("--enemy-id")
    parser.add_argument("--states", nargs="+", choices=("idle", "attack", "death"), default=("attack", "death"))
    args = parser.parse_args()

    states = set(args.states)
    UNITY_RESOURCE_DIR.mkdir(parents=True, exist_ok=True)
    exported = 0
    for manifest_path in source_manifest_paths(args.enemy_id, states):
        enemy_id = manifest_path.parent.parent.name
        state = manifest_path.parent.name
        resource = build_resource(manifest_path, args.columns, args.rows)
        validate_resource(enemy_id, state, resource, args.columns, args.rows)
        out_path = UNITY_RESOURCE_DIR / f"{resource_name(enemy_id, state)}.json"
        out_path.write_text(json.dumps(resource, ensure_ascii=False, separators=(",", ":")), encoding="utf-8")
        write_preview(enemy_id, state, resource, args.columns, args.rows)
        print(f"{enemy_id}\t{state}\t{args.columns}x{args.rows}\t{out_path}")
        exported += 1
    print(f"exported: {exported}")


if __name__ == "__main__":
    main()
