from __future__ import annotations

import argparse
import json
import shutil
from pathlib import Path

from PIL import Image, ImageEnhance

from build_idle_animation_sources import CANVAS_HEIGHT, CANVAS_WIDTH, OUT_ROOT, ROOT, background_key, fit_subject, write_contact


def import_sheet(enemy_id: str, state: str, sheet_path: Path, frame_count: int) -> dict:
    if not sheet_path.exists():
        raise FileNotFoundError(sheet_path)

    clip_dir = OUT_ROOT / enemy_id / state
    frames_dir = clip_dir / "frames"
    frames_dir.mkdir(parents=True, exist_ok=True)

    copied_sheet = clip_dir / f"{enemy_id}_{state}_redrawn_pose_sheet.png"
    shutil.copy2(sheet_path, copied_sheet)

    sheet = Image.open(sheet_path).convert("RGB")
    frame_width = sheet.width // frame_count
    frame_paths: list[Path] = []
    for index in range(frame_count):
        left = index * frame_width
        right = sheet.width if index == frame_count - 1 else (index + 1) * frame_width
        panel = sheet.crop((left, 0, right, sheet.height))
        subject = fit_subject(extract_subject_from_image(panel))
        canvas = Image.new("RGBA", (CANVAS_WIDTH, CANVAS_HEIGHT), (255, 255, 255, 255))
        canvas.alpha_composite(subject, ((CANVAS_WIDTH - subject.width) // 2, (CANVAS_HEIGHT - subject.height) // 2))
        rgb = Image.new("RGB", canvas.size, (255, 255, 255))
        rgb.paste(canvas, mask=canvas.getchannel("A"))
        rgb = ImageEnhance.Contrast(rgb).enhance(1.04)
        out_path = frames_dir / f"{enemy_id}_{state}_{index:02}.png"
        rgb.save(out_path)
        frame_paths.append(out_path)

    contact_path = clip_dir / f"{enemy_id}_{state}_contact.png"
    write_contact(contact_path, frame_paths)
    manifest = {
        "id": enemy_id,
        "sourceReference": f"originals/{enemy_id}.png",
        "redrawnPoseSheet": copied_sheet.relative_to(ROOT).as_posix(),
        "contactSheet": contact_path.relative_to(ROOT).as_posix(),
        "state": state,
        "frameCount": frame_count,
        "motionType": f"redrawn_pose_{state}",
        "motionConcept": f"{state} animation with newly drawn image-stage poses per frame from the original character reference",
        "animatedParts": ["full_body", "pose", "expression", "equipment"],
        "method": "redrawn pose sheet imported and split into frames; no source-image warping and no ASCII-level frame shifting",
        "frames": [path.relative_to(ROOT).as_posix() for path in frame_paths],
    }
    (clip_dir / f"{enemy_id}_{state}_source_manifest.json").write_text(
        json.dumps(manifest, ensure_ascii=False, indent=2),
        encoding="utf-8",
    )
    return manifest


def extract_subject_from_image(image: Image.Image) -> Image.Image:
    original = image.convert("RGBA")
    rgb = original.convert("RGB")
    key = background_key(rgb)
    width, height = rgb.size
    pixels = rgb.load()
    alpha = Image.new("L", (width, height), 0)
    alpha_pixels = alpha.load()

    for y in range(height):
        for x in range(width):
            r, g, b = pixels[x, y]
            distance = abs(r - key[0]) + abs(g - key[1]) + abs(b - key[2])
            luminance = 0.2126 * r + 0.7152 * g + 0.0722 * b
            saturation = max(r, g, b) - min(r, g, b)
            if luminance > 246 and saturation < 22 and distance < 60:
                alpha_pixels[x, y] = 0
            elif luminance > 252 and saturation < 28:
                alpha_pixels[x, y] = 0
            else:
                alpha_pixels[x, y] = 255

    original.putalpha(alpha)
    bbox = alpha.getbbox()
    if bbox is None:
        return original
    return original.crop(bbox)


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--enemy-id", required=True)
    parser.add_argument("--state", choices=("idle", "attack", "death"), required=True)
    parser.add_argument("--sheet", type=Path, required=True)
    parser.add_argument("--frame-count", type=int, default=4)
    args = parser.parse_args()

    sheet = args.sheet if args.sheet.is_absolute() else ROOT / args.sheet
    manifest = import_sheet(args.enemy_id, args.state, sheet, args.frame_count)
    print(f"{manifest['id']}\t{manifest['state']}\t{manifest['motionType']}")
    print(manifest["contactSheet"])


if __name__ == "__main__":
    main()
