from __future__ import annotations

import argparse
import shutil
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont


ROOT = Path(__file__).resolve().parent
GENERATED_ROOT = Path.home() / ".codex" / "generated_images"
CANVAS = (768, 512)
SAFE = (700, 448)


def latest_generated_png() -> Path:
    candidates = list(GENERATED_ROOT.rglob("*.png"))
    if not candidates:
        raise FileNotFoundError(GENERATED_ROOT)
    return max(candidates, key=lambda path: path.stat().st_mtime)


def load_font() -> ImageFont.ImageFont:
    try:
        return ImageFont.truetype("arial.ttf", 22)
    except OSError:
        return ImageFont.load_default()


def fit(crop: Image.Image) -> Image.Image:
    bg = Image.new("RGBA", crop.size, (255, 255, 255, 255))
    bg.alpha_composite(crop.convert("RGBA"))
    rgb = bg.convert("RGB")
    scale = min(SAFE[0] / rgb.width, SAFE[1] / rgb.height)
    resized = rgb.resize(
        (max(1, round(rgb.width * scale)), max(1, round(rgb.height * scale))),
        Image.Resampling.LANCZOS,
    )
    frame = Image.new("RGB", CANVAS, (255, 255, 255))
    frame.paste(resized, ((CANVAS[0] - resized.width) // 2, (CANVAS[1] - resized.height) // 2))
    return frame


def process(monster: str) -> None:
    dst = ROOT / monster
    dst.mkdir(parents=True, exist_ok=True)
    latest = latest_generated_png()
    raw = dst / f"{monster}_idle_imagegen_raw_sheet.png"
    shutil.copy2(latest, raw)

    img = Image.open(raw).convert("RGBA")
    width, height = img.size
    font = load_font()
    pose = Image.new("RGB", (CANVAS[0] * 4, CANVAS[1]), (255, 255, 255))
    contact = Image.new("RGB", (CANVAS[0] * 4, CANVAS[1]), (245, 245, 245))
    draw = ImageDraw.Draw(contact)

    for index in range(4):
        crop = img.crop((round(index * width / 4), 0, round((index + 1) * width / 4), height))
        frame = fit(crop)
        x = index * CANVAS[0]
        pose.paste(frame, (x, 0))
        contact.paste(frame, (x, 0))
        draw.rectangle((x, 0, x + CANVAS[0] - 1, CANVAS[1] - 1), outline=(180, 180, 180), width=2)
        draw.text((x + 14, 12), f"{monster} idle {index}", fill=(30, 30, 30), font=font)

    pose_path = dst / f"{monster}_idle_clean_pose.png"
    contact_path = dst / f"{monster}_idle_clean_contact.png"
    pose.save(pose_path)
    contact.save(contact_path)
    print(raw)
    print(pose_path)
    print(contact_path)


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("monster")
    args = parser.parse_args()
    process(args.monster)


if __name__ == "__main__":
    main()
