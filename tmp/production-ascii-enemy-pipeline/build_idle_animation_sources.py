from __future__ import annotations

import json
import math
from dataclasses import dataclass
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageEnhance, ImageFilter


ROOT = Path(__file__).resolve().parent
ORIGINALS_DIR = ROOT / "originals"
OUT_ROOT = ROOT / "animation_sources"
CANVAS_WIDTH = 1024
CANVAS_HEIGHT = 448
FRAME_COUNT = 4


@dataclass(frozen=True)
class MotionSpec:
    motion_type: str
    concept: str
    parts: tuple[str, ...]
    body_y: tuple[int, int, int, int] = (0, 5, 1, -4)
    layer_x: tuple[int, int, int, int] = (0, -10, 0, 10)
    layer_y: tuple[int, int, int, int] = (0, 4, 1, -2)
    scale_x: tuple[float, float, float, float] = (1.0, 1.0, 1.0, 1.0)
    scale_y: tuple[float, float, float, float] = (1.0, 1.0, 1.0, 1.0)
    opacity: tuple[float, float, float, float] = (1.0, 1.0, 1.0, 1.0)


MOTION_SPECS: dict[str, MotionSpec] = {
    "dark_knight": MotionSpec(
        "cloak_breath",
        "armor holds steady while hair and cloak shadow drift with a slow breath",
        ("cloak", "hair", "sword"),
        body_y=(0, 3, 1, -2),
        layer_x=(0, -8, 0, 8),
        layer_y=(0, 5, 1, -3),
    ),
    "demon_king": MotionSpec(
        "robe_float",
        "pale ruler floats in place; robe hem and long hair lift slightly",
        ("robe", "hair", "aura"),
        body_y=(0, -5, -1, 3),
        layer_x=(0, -6, 0, 6),
        layer_y=(0, -8, -2, 5),
        opacity=(0.96, 1.0, 0.98, 1.0),
    ),
    "dragon_knight": MotionSpec(
        "weapon_fire_bob",
        "spear flame and tail accents sway while the fighter breathes",
        ("staff", "flame", "tail"),
        body_y=(0, 4, 1, -3),
        layer_x=(0, -12, 0, 12),
        layer_y=(0, -5, 0, 4),
    ),
    "dragon_sorcerer": MotionSpec(
        "staff_tail_sway",
        "staff orb, wings, and tail shift in a magical idle loop",
        ("staff", "orb", "tail", "wings"),
        body_y=(0, -4, -1, 3),
        layer_x=(0, -14, 0, 14),
        layer_y=(0, -4, 0, 4),
    ),
    "drake": MotionSpec(
        "wing_flame_flutter",
        "small wing flutter with ember hands pulsing during a hover breath",
        ("wings", "flame", "tail"),
        body_y=(0, -7, -2, 4),
        layer_x=(0, -18, 0, 18),
        layer_y=(0, -8, -2, 5),
    ),
    "fire_bat": MotionSpec(
        "wing_flutter",
        "bat wings flutter while orange hair and tail bounce",
        ("wings", "hair", "tail"),
        body_y=(0, -8, -2, 5),
        layer_x=(0, -18, 0, 18),
        layer_y=(0, -8, -2, 5),
    ),
    "fire_golem": MotionSpec(
        "heavy_ember_breath",
        "heavy stone body dips; lava cracks and gauntlets pulse subtly",
        ("gauntlets", "embers", "horns"),
        body_y=(0, 6, 2, -3),
        layer_x=(0, -6, 0, 6),
        layer_y=(0, 2, 0, -2),
    ),
    "forest_lord": MotionSpec(
        "antler_leaf_sway",
        "antlers, hair, and leaf ornaments sway like a light forest breeze",
        ("antlers", "hair", "leaves"),
        body_y=(0, 3, 1, -2),
        layer_x=(0, -12, 0, 12),
        layer_y=(0, -4, 0, 4),
    ),
    "ghost": MotionSpec(
        "float_fade",
        "transparent body floats up and down with a soft fade pulse",
        ("body", "wisp_tail", "aura"),
        body_y=(0, -9, -3, 6),
        layer_x=(0, -4, 0, 4),
        layer_y=(0, -6, -1, 5),
        opacity=(0.86, 1.0, 0.92, 0.98),
    ),
    "goblin": MotionSpec(
        "crouch_breath",
        "small knife fighter crouches and breathes with a slight hair sway",
        ("hair", "knife", "ears"),
        body_y=(0, 5, 1, -3),
        layer_x=(0, -8, 0, 8),
        layer_y=(0, 3, 0, -2),
    ),
    "goblin_archer": MotionSpec(
        "bow_ready_breath",
        "archer keeps the bow ready while hair and bow arm settle between breaths",
        ("bow", "hair", "ears"),
        body_y=(0, 4, 1, -2),
        layer_x=(0, -8, 0, 8),
        layer_y=(0, 2, 0, -2),
    ),
    "kobold": MotionSpec(
        "tail_bounce",
        "hooded kobold breathes with a small tail and axe-hand bounce",
        ("tail", "hood", "axe"),
        body_y=(0, 5, 1, -3),
        layer_x=(0, -12, 0, 12),
        layer_y=(0, 3, 0, -2),
    ),
    "lava_dragon": MotionSpec(
        "wing_tail_breath",
        "dark lava dragon breathes; wings and tail silhouette sway",
        ("wings", "tail", "lava_core"),
        body_y=(0, 4, 1, -3),
        layer_x=(0, -16, 0, 16),
        layer_y=(0, -5, -1, 4),
    ),
    "lava_slime": MotionSpec(
        "slime_squish",
        "lava slime squashes and stretches with a warm internal pulse",
        ("body", "lava_glow", "droplets"),
        body_y=(0, 4, 1, -3),
        scale_x=(1.0, 1.04, 1.0, 0.98),
        scale_y=(1.0, 0.94, 1.0, 1.04),
        opacity=(0.98, 1.0, 0.99, 1.0),
    ),
    "lich": MotionSpec(
        "staff_robe_float",
        "staff and robe float while the lich holds a cold casting pose",
        ("staff", "robe", "hair"),
        body_y=(0, -5, -1, 3),
        layer_x=(0, -8, 0, 8),
        layer_y=(0, -7, -2, 4),
    ),
    "lizardman": MotionSpec(
        "spear_tail_breath",
        "spear guard pose with tail and shoulder breathing movement",
        ("spear", "tail", "shield"),
        body_y=(0, 4, 1, -3),
        layer_x=(0, -10, 0, 10),
        layer_y=(0, 3, 0, -2),
    ),
    "mushroom_monster": MotionSpec(
        "cap_spore_bob",
        "mushroom cap bobs and tiny spore-like edges pulse outward",
        ("cap", "glow_eyes", "robe"),
        body_y=(0, 5, 1, -3),
        layer_x=(0, -6, 0, 6),
        layer_y=(0, -7, -1, 4),
    ),
    "ogre": MotionSpec(
        "hammer_heavy_breath",
        "stocky hammer wielder has a heavy chest breath and weapon-hand dip",
        ("hammer", "hair", "arms"),
        body_y=(0, 6, 2, -3),
        layer_x=(0, -6, 0, 6),
        layer_y=(0, 4, 1, -2),
    ),
    "possessed_armor": MotionSpec(
        "spirit_armor_pulse",
        "blue spirit armor breathes with a shield and hair glow pulse",
        ("shield", "hair", "spirit_glow"),
        body_y=(0, -5, -1, 3),
        layer_x=(0, -8, 0, 8),
        layer_y=(0, -5, -1, 4),
        opacity=(0.95, 1.0, 0.97, 1.0),
    ),
    "shaman": MotionSpec(
        "headdress_sway",
        "skull headdress, antlers, and staff ornaments sway during a ritual idle",
        ("headdress", "staff", "hair"),
        body_y=(0, 3, 1, -2),
        layer_x=(0, -12, 0, 12),
        layer_y=(0, -4, 0, 4),
    ),
    "skeleton": MotionSpec(
        "bone_rattle",
        "bones rattle with a tiny shield and sword hand bob",
        ("shield", "sword", "bones"),
        body_y=(0, 5, 1, -3),
        layer_x=(0, -6, 0, 6),
        layer_y=(0, 3, 0, -2),
    ),
    "treant": MotionSpec(
        "moss_leaf_sway",
        "moss cloak and branch edges sway while the trunk body stays rooted",
        ("moss", "branches", "leaves"),
        body_y=(0, 3, 1, -2),
        layer_x=(0, -10, 0, 10),
        layer_y=(0, -5, -1, 4),
    ),
    "wolf": MotionSpec(
        "tail_breath",
        "wolf scout breathes with tail silhouette sway",
        ("tail", "ears", "hair"),
        body_y=(0, 7, 2, -5),
        layer_x=(0, -14, 0, 14),
        layer_y=(0, 4, 1, -2),
    ),
    "wolf_pack_leader": MotionSpec(
        "tail_ear_command_idle",
        "pack leader keeps a command pose while ears, hair, and tail sway",
        ("tail", "ears", "hair"),
        body_y=(0, 5, 1, -3),
        layer_x=(0, -14, 0, 14),
        layer_y=(0, 4, 1, -2),
    ),
    "wraith": MotionSpec(
        "cloak_wisp_float",
        "hood and cloak float with a small spectral bob",
        ("cloak", "hood", "wisp"),
        body_y=(0, -8, -2, 5),
        layer_x=(0, -8, 0, 8),
        layer_y=(0, -8, -2, 5),
        opacity=(0.9, 1.0, 0.94, 0.98),
    ),
    "zombie": MotionSpec(
        "slump_sway",
        "slumped body sways unevenly with a limp breathing motion",
        ("hair", "arms", "torn_clothes"),
        body_y=(0, 6, 2, -2),
        layer_x=(0, -6, 0, 7),
        layer_y=(0, 4, 1, -2),
    ),
}


def enemy_id_from_path(path: Path) -> str:
    stem = path.stem
    marker = "_backup_"
    if marker in stem:
        return stem.split(marker, 1)[0]
    return stem


def background_key(rgb: Image.Image) -> tuple[int, int, int]:
    width, height = rgb.size
    pixels = rgb.load()
    samples: list[tuple[int, int, int]] = []
    step_x = max(1, width // 80)
    step_y = max(1, height // 80)
    for x in range(0, width, step_x):
        samples.append(pixels[x, 0])
        samples.append(pixels[x, height - 1])
    for y in range(0, height, step_y):
        samples.append(pixels[0, y])
        samples.append(pixels[width - 1, y])
    return tuple(sorted(color[channel] for color in samples)[len(samples) // 2] for channel in range(3))


def extract_subject(path: Path) -> Image.Image:
    original = Image.open(path).convert("RGBA")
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

    alpha = alpha.filter(ImageFilter.MaxFilter(3)).filter(ImageFilter.GaussianBlur(0.8))
    original.putalpha(alpha)
    bbox = alpha.getbbox()
    if bbox is None:
        return original
    return original.crop(bbox)


def fit_subject(subject: Image.Image) -> Image.Image:
    max_width = CANVAS_WIDTH * 0.68
    max_height = CANVAS_HEIGHT * 0.94
    scale = min(max_width / subject.width, max_height / subject.height)
    return subject.resize((round(subject.width * scale), round(subject.height * scale)), Image.Resampling.LANCZOS)


def region_mask(subject: Image.Image, motion_type: str) -> Image.Image:
    width, height = subject.size
    alpha = subject.getchannel("A")
    mask = Image.new("L", (width, height), 0)
    draw = ImageDraw.Draw(mask)

    if "wing" in motion_type:
        draw.rectangle((0, 0, width * 0.36, height * 0.62), fill=190)
        draw.rectangle((width * 0.64, 0, width, height * 0.62), fill=190)
    elif "tail" in motion_type:
        draw.rectangle((width * 0.52, height * 0.38, width, height), fill=185)
        draw.rectangle((0, height * 0.42, width * 0.22, height), fill=130)
    elif "staff" in motion_type or "weapon" in motion_type or "hammer" in motion_type or "spear" in motion_type or "bow" in motion_type:
        draw.rectangle((0, 0, width * 0.34, height), fill=160)
        draw.rectangle((width * 0.66, 0, width, height), fill=160)
        draw.rectangle((0, 0, width, height * 0.22), fill=80)
    elif "float" in motion_type or "cloak" in motion_type or "robe" in motion_type or "wraith" in motion_type:
        draw.rectangle((0, height * 0.22, width, height), fill=170)
        draw.rectangle((0, 0, width * 0.20, height), fill=90)
        draw.rectangle((width * 0.80, 0, width, height), fill=90)
    elif "headdress" in motion_type or "antler" in motion_type or "mushroom" in motion_type or "cap" in motion_type:
        draw.rectangle((0, 0, width, height * 0.46), fill=185)
    else:
        draw.rectangle((0, 0, width, height), fill=90)

    mask = ImageChops.multiply(mask, alpha)
    return mask.filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.GaussianBlur(2.0))


def with_opacity(image: Image.Image, opacity: float) -> Image.Image:
    if opacity >= 0.999:
        return image
    result = image.copy()
    alpha = result.getchannel("A")
    alpha = ImageEnhance.Brightness(alpha).enhance(opacity)
    result.putalpha(alpha)
    return result


def scaled_about_bottom(image: Image.Image, scale_x: float, scale_y: float) -> Image.Image:
    if abs(scale_x - 1.0) < 0.001 and abs(scale_y - 1.0) < 0.001:
        return image
    width, height = image.size
    resized = image.resize((max(1, round(width * scale_x)), max(1, round(height * scale_y))), Image.Resampling.BICUBIC)
    canvas = Image.new("RGBA", image.size, (255, 255, 255, 0))
    canvas.alpha_composite(resized, ((width - resized.width) // 2, height - resized.height))
    return canvas


def render_frames(enemy_id: str, source_path: Path, spec: MotionSpec) -> dict:
    source = fit_subject(extract_subject(source_path))
    layer_mask = region_mask(source, spec.motion_type)
    layer = source.copy()
    layer.putalpha(ImageChops.multiply(source.getchannel("A"), layer_mask))
    base_x = (CANVAS_WIDTH - source.width) // 2
    base_y = (CANVAS_HEIGHT - source.height) // 2

    enemy_dir = OUT_ROOT / enemy_id / "idle"
    frames_dir = enemy_dir / "frames"
    frames_dir.mkdir(parents=True, exist_ok=True)

    frame_paths: list[Path] = []
    for index in range(FRAME_COUNT):
        canvas = Image.new("RGBA", (CANVAS_WIDTH, CANVAS_HEIGHT), (255, 255, 255, 255))
        body = scaled_about_bottom(source, spec.scale_x[index], spec.scale_y[index])
        accent = scaled_about_bottom(layer, spec.scale_x[index], spec.scale_y[index])
        y = base_y + spec.body_y[index]
        accent_x = base_x + spec.layer_x[index] + (source.width - accent.width) // 2
        accent_y = y + spec.layer_y[index] + (source.height - accent.height) // 2
        body_x = base_x + (source.width - body.width) // 2
        body_y = y + (source.height - body.height)

        # Accent is placed behind the source pose, so no holes appear even when it moves.
        canvas.alpha_composite(with_opacity(accent, spec.opacity[index]), (accent_x, accent_y))
        canvas.alpha_composite(with_opacity(body, spec.opacity[index]), (body_x, body_y))

        rgb = Image.new("RGB", canvas.size, (255, 255, 255))
        rgb.paste(canvas, mask=canvas.getchannel("A"))
        rgb = ImageEnhance.Contrast(rgb).enhance(1.04)
        out_path = frames_dir / f"{enemy_id}_idle_{index:02}.png"
        rgb.save(out_path)
        frame_paths.append(out_path)

    reference_path = enemy_dir / f"{enemy_id}_idle_reference.png"
    source.copy().save(reference_path)
    contact_path = enemy_dir / f"{enemy_id}_idle_contact.png"
    write_contact(contact_path, frame_paths)

    manifest = {
        "id": enemy_id,
        "sourceReference": source_path.relative_to(ROOT).as_posix(),
        "generatedReference": reference_path.relative_to(ROOT).as_posix(),
        "contactSheet": contact_path.relative_to(ROOT).as_posix(),
        "state": "idle",
        "frameCount": FRAME_COUNT,
        "motionType": spec.motion_type,
        "motionConcept": spec.concept,
        "animatedParts": list(spec.parts),
        "method": "image-stage layered transforms from the source PNG; no ASCII-level frame shifting",
        "frames": [path.relative_to(ROOT).as_posix() for path in frame_paths],
    }
    (enemy_dir / f"{enemy_id}_idle_source_manifest.json").write_text(
        json.dumps(manifest, ensure_ascii=False, indent=2),
        encoding="utf-8",
    )
    return manifest


def write_contact(path: Path, frame_paths: list[Path]) -> None:
    frames = [Image.open(frame).convert("RGB") for frame in frame_paths]
    width, height = frames[0].size
    contact = Image.new("RGB", (width * len(frames), height + 32), (245, 245, 245))
    draw = ImageDraw.Draw(contact)
    for index, frame in enumerate(frames):
        x = width * index
        contact.paste(frame, (x, 32))
        draw.text((x + 10, 8), f"frame {index}", fill=(0, 0, 0))
    contact.save(path)


def source_paths() -> list[Path]:
    return sorted(path for path in ORIGINALS_DIR.glob("*.png") if path.is_file())


def write_index(manifests: list[dict]) -> None:
    index_path = OUT_ROOT / "idle_animation_sources_index.json"
    index_path.write_text(
        json.dumps(
            {
                "sourceDirectory": "originals",
                "frameCount": FRAME_COUNT,
                "canvas": {"width": CANVAS_WIDTH, "height": CANVAS_HEIGHT},
                "enemies": manifests,
            },
            ensure_ascii=False,
            indent=2,
        ),
        encoding="utf-8",
    )


def main() -> None:
    OUT_ROOT.mkdir(parents=True, exist_ok=True)
    manifests: list[dict] = []
    for source_path in source_paths():
        enemy_id = enemy_id_from_path(source_path)
        spec = MOTION_SPECS.get(enemy_id)
        if spec is None:
            spec = MotionSpec(
                "generic_breath",
                "simple breathing bob with slight outer silhouette sway",
                ("body", "outer_silhouette"),
            )
        manifests.append(render_frames(enemy_id, source_path, spec))
        print(f"{enemy_id}\t{spec.motion_type}\t{source_path.name}")
    write_index(manifests)
    print(f"wrote {len(manifests)} animation source sets")


if __name__ == "__main__":
    main()
