from __future__ import annotations

import argparse
import json
import shutil
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont


ROOT = Path(__file__).resolve().parent
PROJECT_ROOT = ROOT.parents[1]
GENERATED_ROOT = Path.home() / ".codex" / "generated_images"
STATES = ("idle", "attack", "death")
CANVAS = (768, 512)


def latest_generated_png() -> Path:
    candidates = list(GENERATED_ROOT.rglob("*.png"))
    if not candidates:
        raise FileNotFoundError(GENERATED_ROOT)
    return max(candidates, key=lambda path: path.stat().st_mtime)


def fitted_frame(crop: Image.Image) -> Image.Image:
    bg = Image.new("RGBA", crop.size, (255, 255, 255, 255))
    bg.alpha_composite(crop.convert("RGBA"))
    rgb = bg.convert("RGB")
    scale = min(CANVAS[0] / rgb.width, CANVAS[1] / rgb.height)
    resized = rgb.resize(
        (max(1, round(rgb.width * scale)), max(1, round(rgb.height * scale))),
        Image.Resampling.LANCZOS,
    )
    frame = Image.new("RGB", CANVAS, (255, 255, 255))
    frame.paste(resized, ((CANVAS[0] - resized.width) // 2, (CANVAS[1] - resized.height) // 2))
    return frame


def load_font() -> ImageFont.ImageFont:
    try:
        return ImageFont.truetype("arial.ttf", 22)
    except OSError:
        return ImageFont.load_default()


def process(monster: str) -> None:
    dst_dir = ROOT / monster
    dst_dir.mkdir(parents=True, exist_ok=True)

    latest = latest_generated_png()
    raw = dst_dir / f"{monster}_imagegen_raw_3state_sheet.png"
    shutil.copy2(latest, raw)

    img = Image.open(raw).convert("RGBA")
    width, height = img.size
    font = load_font()

    for row, state in enumerate(STATES):
        pose = Image.new("RGB", (CANVAS[0] * 4, CANVAS[1]), (255, 255, 255))
        contact = Image.new("RGB", (CANVAS[0] * 4, CANVAS[1]), (245, 245, 245))
        draw = ImageDraw.Draw(contact)

        for col in range(4):
            crop = img.crop(
                (
                    round(col * width / 4),
                    round(row * height / 3),
                    round((col + 1) * width / 4),
                    round((row + 1) * height / 3),
                )
            )
            frame = fitted_frame(crop)
            x = col * CANVAS[0]
            pose.paste(frame, (x, 0))
            contact.paste(frame, (x, 0))
            draw.rectangle((x, 0, x + CANVAS[0] - 1, CANVAS[1] - 1), outline=(180, 180, 180), width=2)
            draw.text((x + 14, 12), f"{monster} {state} {col}", fill=(30, 30, 30), font=font)

        pose.save(dst_dir / f"{monster}_{state}_clean_pose.png")
        contact.save(dst_dir / f"{monster}_{state}_clean_contact.png")

    manifest = {
        "id": monster,
        "sourceReference": f"tmp/production-ascii-enemy-pipeline/originals/{monster}.png",
        "rawImagegenSheet": str(raw.relative_to(PROJECT_ROOT)).replace("\\", "/"),
        "states": {
            state: {
                "cleanPose": f"tmp/ImageGen_Monsters/{monster}/{monster}_{state}_clean_pose.png",
                "cleanContact": f"tmp/ImageGen_Monsters/{monster}/{monster}_{state}_clean_contact.png",
                "frameCount": 4,
                "sheetSize": [3072, 512],
            }
            for state in STATES
        },
        "generator": "built-in image_gen",
        "approvalStatus": "imagegen_preview_needs_visual_review",
    }
    (dst_dir / f"{monster}_imagegen_manifest.json").write_text(
        json.dumps(manifest, ensure_ascii=False, indent=2),
        encoding="utf-8",
    )

    print(raw)
    for state in STATES:
        print(dst_dir / f"{monster}_{state}_clean_pose.png")
        print(dst_dir / f"{monster}_{state}_clean_contact.png")


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("monster")
    args = parser.parse_args()
    process(args.monster)


if __name__ == "__main__":
    main()
