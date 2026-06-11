from __future__ import annotations

import json
from pathlib import Path

from PIL import Image, ImageDraw

from import_redrawn_pose_sheet import ROOT, import_sheet


SOURCE_ROOT = ROOT / "drawn_pose_sources" / "wolf"
SCALE = 4
SIZE = 512


COLORS = {
    "line": (45, 48, 54),
    "skin": (245, 221, 198),
    "hair": (176, 187, 198),
    "hair_dark": (116, 127, 140),
    "ear": (145, 156, 169),
    "ear_inner": (235, 194, 188),
    "fur": (210, 215, 220),
    "leather": (103, 72, 48),
    "leather_dark": (66, 48, 38),
    "cloth": (55, 68, 76),
    "accent": (224, 180, 67),
    "boot": (58, 44, 38),
    "blade": (214, 226, 232),
    "shadow": (220, 224, 228),
    "tear": (92, 176, 230),
    "blush": (231, 135, 128),
}


POSES = {
    "idle": [
        {"name": "alert", "cx": 254, "cy": 238, "head": (0, -84), "body": 0, "tail": "right", "ears": "up", "arm": "low", "legs": "stand", "face": "focus"},
        {"name": "inhale", "cx": 252, "cy": 232, "head": (0, -90), "body": -4, "tail": "left", "ears": "wide", "arm": "low", "legs": "stand", "face": "focus"},
        {"name": "crouch", "cx": 254, "cy": 246, "head": (-4, -78), "body": 6, "tail": "mid", "ears": "up", "arm": "guard", "legs": "crouch", "face": "focus"},
        {"name": "exhale", "cx": 256, "cy": 236, "head": (4, -86), "body": 3, "tail": "right_high", "ears": "forward", "arm": "low", "legs": "stand", "face": "focus"},
    ],
    "attack": [
        {"name": "ready", "cx": 244, "cy": 248, "head": (-12, -78), "body": 15, "tail": "back", "ears": "forward", "arm": "guard", "legs": "crouch", "face": "angry"},
        {"name": "windup", "cx": 230, "cy": 250, "head": (-20, -72), "body": -20, "tail": "left_high", "ears": "forward", "arm": "windup", "legs": "deep_crouch", "face": "angry"},
        {"name": "pounce", "cx": 282, "cy": 220, "head": (26, -78), "body": 30, "tail": "back_straight", "ears": "forward", "arm": "slash", "legs": "air", "face": "angry"},
        {"name": "land", "cx": 284, "cy": 252, "head": (8, -76), "body": 10, "tail": "right_low", "ears": "wide", "arm": "follow", "legs": "land", "face": "focus"},
    ],
    "death": [
        {"name": "flinch", "cx": 252, "cy": 238, "head": (0, -86), "body": -6, "tail": "up_shock", "ears": "up", "arm": "drop", "legs": "stand", "face": "shock"},
        {"name": "stumble", "cx": 236, "cy": 254, "head": (-12, -70), "body": -18, "tail": "tucked", "ears": "droop", "arm": "drop", "legs": "stumble", "face": "pout"},
        {"name": "sit", "cx": 254, "cy": 292, "head": (0, -82), "body": 0, "tail": "tucked", "ears": "droop", "arm": "lap", "legs": "sit", "face": "cry"},
        {"name": "retreat", "cx": 286, "cy": 258, "head": (18, -74), "body": 22, "tail": "tucked_back", "ears": "droop", "arm": "wipe", "legs": "run", "face": "cry"},
    ],
}


def s(value: float) -> int:
    return round(value * SCALE)


def pts(points: list[tuple[float, float]]) -> list[tuple[int, int]]:
    return [(s(x), s(y)) for x, y in points]


def ellipse(draw: ImageDraw.ImageDraw, box: tuple[float, float, float, float], fill, outline=None, width: int = 2) -> None:
    draw.ellipse(tuple(s(v) for v in box), fill=fill, outline=outline, width=s(width))


def line(draw: ImageDraw.ImageDraw, points: list[tuple[float, float]], fill, width: int, joint: str = "curve") -> None:
    draw.line(pts(points), fill=fill, width=s(width), joint=joint)


def polygon(draw: ImageDraw.ImageDraw, points: list[tuple[float, float]], fill, outline=None) -> None:
    draw.polygon(pts(points), fill=fill, outline=outline)


def limb(draw: ImageDraw.ImageDraw, points: list[tuple[float, float]], color, width: int = 18) -> None:
    line(draw, points, COLORS["line"], width + 5)
    line(draw, points, color, width)
    for x, y in points:
        ellipse(draw, (x - width / 2, y - width / 2, x + width / 2, y + width / 2), color)


def draw_tail(draw: ImageDraw.ImageDraw, cx: float, cy: float, kind: str) -> None:
    tails = {
        "right": [(cx + 36, cy - 20), (cx + 92, cy - 44), (cx + 118, cy - 18)],
        "left": [(cx + 34, cy - 18), (cx + 80, cy - 58), (cx + 40, cy - 86)],
        "mid": [(cx + 30, cy - 12), (cx + 88, cy - 24), (cx + 112, cy + 16)],
        "right_high": [(cx + 34, cy - 18), (cx + 96, cy - 70), (cx + 126, cy - 36)],
        "back": [(cx + 30, cy - 8), (cx - 18, cy - 42), (cx - 70, cy - 32)],
        "left_high": [(cx + 20, cy - 8), (cx - 38, cy - 76), (cx - 94, cy - 58)],
        "back_straight": [(cx + 18, cy - 8), (cx - 54, cy - 62), (cx - 126, cy - 42)],
        "right_low": [(cx + 26, cy - 8), (cx + 86, cy - 4), (cx + 114, cy + 38)],
        "up_shock": [(cx + 30, cy - 22), (cx + 88, cy - 88), (cx + 92, cy - 144)],
        "tucked": [(cx + 22, cy - 4), (cx + 52, cy + 30), (cx + 24, cy + 62)],
        "tucked_back": [(cx - 20, cy - 4), (cx - 78, cy + 18), (cx - 86, cy + 56)],
    }
    points = tails[kind]
    line(draw, points, COLORS["line"], 31)
    line(draw, points, COLORS["hair_dark"], 24)
    line(draw, points, COLORS["hair"], 14)


def draw_ears(draw: ImageDraw.ImageDraw, hx: float, hy: float, kind: str) -> None:
    if kind == "droop":
        left = [(hx - 38, hy - 26), (hx - 78, hy - 16), (hx - 48, hy + 4)]
        right = [(hx + 38, hy - 26), (hx + 70, hy - 10), (hx + 44, hy + 4)]
    elif kind == "wide":
        left = [(hx - 38, hy - 32), (hx - 88, hy - 54), (hx - 50, hy + 0)]
        right = [(hx + 38, hy - 32), (hx + 88, hy - 54), (hx + 50, hy + 0)]
    elif kind == "forward":
        left = [(hx - 36, hy - 34), (hx - 72, hy - 76), (hx - 44, hy + 0)]
        right = [(hx + 36, hy - 34), (hx + 78, hy - 78), (hx + 46, hy + 0)]
    else:
        left = [(hx - 34, hy - 34), (hx - 60, hy - 90), (hx - 40, hy + 0)]
        right = [(hx + 34, hy - 34), (hx + 60, hy - 90), (hx + 40, hy + 0)]
    for ear in (left, right):
        polygon(draw, ear, COLORS["line"])
        inner = [(x * 0.84 + hx * 0.16, y * 0.84 + hy * 0.16) for x, y in ear]
        polygon(draw, inner, COLORS["ear_inner"])


def draw_face(draw: ImageDraw.ImageDraw, hx: float, hy: float, kind: str) -> None:
    eye_y = hy + 2
    if kind == "shock":
        ellipse(draw, (hx - 28, eye_y - 10, hx - 12, eye_y + 10), (255, 245, 210), COLORS["line"], 2)
        ellipse(draw, (hx + 12, eye_y - 10, hx + 28, eye_y + 10), (255, 245, 210), COLORS["line"], 2)
        ellipse(draw, (hx - 22, eye_y - 4, hx - 16, eye_y + 4), COLORS["line"])
        ellipse(draw, (hx + 16, eye_y - 4, hx + 22, eye_y + 4), COLORS["line"])
        ellipse(draw, (hx - 5, hy + 24, hx + 5, hy + 34), COLORS["line"])
    elif kind == "cry":
        line(draw, [(hx - 30, eye_y), (hx - 14, eye_y + 2)], COLORS["line"], 3)
        line(draw, [(hx + 14, eye_y + 2), (hx + 30, eye_y)], COLORS["line"], 3)
        line(draw, [(hx - 18, eye_y + 8), (hx - 22, eye_y + 24)], COLORS["tear"], 4)
        line(draw, [(hx + 20, eye_y + 8), (hx + 24, eye_y + 23)], COLORS["tear"], 4)
        line(draw, [(hx - 8, hy + 32), (hx, hy + 26), (hx + 8, hy + 32)], COLORS["line"], 3)
    else:
        left_eye = (hx - 30, eye_y - 7, hx - 12, eye_y + 9)
        right_eye = (hx + 12, eye_y - 7, hx + 30, eye_y + 9)
        ellipse(draw, left_eye, COLORS["accent"], COLORS["line"], 2)
        ellipse(draw, right_eye, COLORS["accent"], COLORS["line"], 2)
        ellipse(draw, (hx - 21, eye_y - 2, hx - 14, eye_y + 5), COLORS["line"])
        ellipse(draw, (hx + 14, eye_y - 2, hx + 21, eye_y + 5), COLORS["line"])
        if kind == "angry":
            line(draw, [(hx - 34, eye_y - 16), (hx - 12, eye_y - 10)], COLORS["line"], 3)
            line(draw, [(hx + 12, eye_y - 10), (hx + 34, eye_y - 16)], COLORS["line"], 3)
        elif kind == "pout":
            line(draw, [(hx - 8, hy + 30), (hx + 8, hy + 30)], COLORS["line"], 3)
        else:
            line(draw, [(hx - 8, hy + 28), (hx, hy + 34), (hx + 8, hy + 28)], COLORS["line"], 3)
    ellipse(draw, (hx - 44, hy + 14, hx - 30, hy + 26), COLORS["blush"])
    ellipse(draw, (hx + 30, hy + 14, hx + 44, hy + 26), COLORS["blush"])


def draw_dagger(draw: ImageDraw.ImageDraw, hand: tuple[float, float], angle: tuple[float, float]) -> None:
    hx, hy = hand
    ax, ay = angle
    tip = (hx + ax * 54, hy + ay * 54)
    side = (-ay * 9, ax * 9)
    polygon(draw, [(hx + side[0], hy + side[1]), tip, (hx - side[0], hy - side[1])], COLORS["blade"], COLORS["line"])
    line(draw, [(hx - ax * 12, hy - ay * 12), (hx + ax * 9, hy + ay * 9)], COLORS["leather_dark"], 8)


def arm_points(cx: float, cy: float, head_x: float, pose: dict) -> tuple[list[tuple[float, float]], list[tuple[float, float]], tuple[float, float], tuple[float, float]]:
    shoulder_l = (cx - 34, cy - 76)
    shoulder_r = (cx + 34, cy - 76)
    mode = pose["arm"]
    if mode == "windup":
        right = [shoulder_r, (cx - 12, cy - 106), (cx - 78, cy - 112)]
        dagger = (-0.8, -0.3)
        left = [shoulder_l, (cx - 58, cy - 70), (cx - 76, cy - 36)]
    elif mode == "slash":
        right = [shoulder_r, (cx + 86, cy - 112), (cx + 154, cy - 86)]
        dagger = (1.0, -0.15)
        left = [shoulder_l, (cx - 58, cy - 78), (cx - 74, cy - 42)]
    elif mode == "follow":
        right = [shoulder_r, (cx + 70, cy - 48), (cx + 112, cy - 24)]
        dagger = (0.7, 0.35)
        left = [shoulder_l, (cx - 54, cy - 60), (cx - 66, cy - 20)]
    elif mode == "drop":
        right = [shoulder_r, (cx + 48, cy - 34), (cx + 42, cy + 6)]
        dagger = (0.2, 0.95)
        left = [shoulder_l, (cx - 52, cy - 42), (cx - 70, cy - 8)]
    elif mode == "lap":
        right = [shoulder_r, (cx + 26, cy - 8), (cx + 4, cy + 22)]
        dagger = (0.8, 0.2)
        left = [shoulder_l, (cx - 24, cy - 8), (cx - 6, cy + 22)]
    elif mode == "wipe":
        right = [shoulder_r, (head_x + 34, cy - 116), (head_x + 20, cy - 92)]
        dagger = (0.2, 0.8)
        left = [shoulder_l, (cx - 46, cy - 22), (cx - 48, cy + 20)]
    elif mode == "guard":
        right = [shoulder_r, (cx + 52, cy - 62), (cx + 62, cy - 18)]
        dagger = (0.7, -0.45)
        left = [shoulder_l, (cx - 56, cy - 60), (cx - 72, cy - 20)]
    else:
        right = [shoulder_r, (cx + 44, cy - 44), (cx + 50, cy - 6)]
        dagger = (0.35, -0.9)
        left = [shoulder_l, (cx - 46, cy - 48), (cx - 54, cy - 8)]
    return left, right, right[-1], dagger


def leg_points(cx: float, cy: float, mode: str) -> tuple[list[tuple[float, float]], list[tuple[float, float]]]:
    hip_l = (cx - 24, cy - 10)
    hip_r = (cx + 24, cy - 10)
    if mode == "crouch":
        return [hip_l, (cx - 60, cy + 42), (cx - 86, cy + 86)], [hip_r, (cx + 56, cy + 36), (cx + 82, cy + 74)]
    if mode == "deep_crouch":
        return [hip_l, (cx - 72, cy + 36), (cx - 114, cy + 68)], [hip_r, (cx + 44, cy + 40), (cx + 92, cy + 58)]
    if mode == "air":
        return [hip_l, (cx - 66, cy + 20), (cx - 108, cy + 4)], [hip_r, (cx + 54, cy + 30), (cx + 104, cy + 72)]
    if mode == "land":
        return [hip_l, (cx - 54, cy + 34), (cx - 82, cy + 76)], [hip_r, (cx + 64, cy + 28), (cx + 116, cy + 52)]
    if mode == "stumble":
        return [hip_l, (cx - 54, cy + 34), (cx - 82, cy + 78)], [hip_r, (cx + 36, cy + 42), (cx + 58, cy + 92)]
    if mode == "sit":
        return [hip_l, (cx - 64, cy + 38), (cx - 118, cy + 42)], [hip_r, (cx + 58, cy + 40), (cx + 112, cy + 42)]
    if mode == "run":
        return [hip_l, (cx - 58, cy + 28), (cx - 112, cy + 54)], [hip_r, (cx + 54, cy + 34), (cx + 96, cy + 86)]
    return [hip_l, (cx - 44, cy + 38), (cx - 58, cy + 92)], [hip_r, (cx + 42, cy + 38), (cx + 58, cy + 92)]


def draw_frame(pose: dict) -> Image.Image:
    img = Image.new("RGB", (SIZE * SCALE, SIZE * SCALE), (255, 255, 255))
    draw = ImageDraw.Draw(img)
    cx = pose["cx"]
    cy = pose["cy"]
    hx = cx + pose["head"][0]
    hy = cy + pose["head"][1]

    ellipse(draw, (cx - 120, cy + 82, cx + 120, cy + 116), (232, 235, 238))
    draw_tail(draw, cx, cy, pose["tail"])

    left_leg, right_leg = leg_points(cx, cy, pose["legs"])
    limb(draw, left_leg, COLORS["cloth"], 18)
    limb(draw, right_leg, COLORS["cloth"], 18)
    ellipse(draw, (left_leg[-1][0] - 22, left_leg[-1][1] - 8, left_leg[-1][0] + 28, left_leg[-1][1] + 16), COLORS["boot"], COLORS["line"])
    ellipse(draw, (right_leg[-1][0] - 22, right_leg[-1][1] - 8, right_leg[-1][0] + 28, right_leg[-1][1] + 16), COLORS["boot"], COLORS["line"])

    body_poly = [(cx - 56, cy - 96), (cx + 52, cy - 92), (cx + 66 + pose["body"], cy - 18), (cx + 30, cy + 24), (cx - 34, cy + 24), (cx - 64 + pose["body"] * 0.3, cy - 18)]
    polygon(draw, body_poly, COLORS["line"])
    polygon(draw, [(x * 0.92 + cx * 0.08, y * 0.92 + cy * 0.08) for x, y in body_poly], COLORS["leather"])
    polygon(draw, [(cx - 46, cy - 92), (cx + 42, cy - 88), (cx + 28, cy - 54), (cx - 36, cy - 54)], COLORS["fur"], COLORS["line"])
    line(draw, [(cx - 54, cy - 18), (cx + 50, cy - 18)], COLORS["accent"], 6)

    left_arm, right_arm, hand, dagger_angle = arm_points(cx, cy, hx, pose)
    limb(draw, left_arm, COLORS["skin"], 15)
    limb(draw, right_arm, COLORS["skin"], 15)
    draw_dagger(draw, hand, dagger_angle)

    draw_ears(draw, hx, hy, pose["ears"])
    ellipse(draw, (hx - 56, hy - 54, hx + 56, hy + 58), COLORS["line"])
    ellipse(draw, (hx - 50, hy - 48, hx + 50, hy + 54), COLORS["skin"])
    polygon(draw, [(hx - 54, hy - 42), (hx - 24, hy - 72), (hx + 4, hy - 48), (hx + 34, hy - 70), (hx + 58, hy - 34), (hx + 34, hy - 14), (hx - 42, hy - 10)], COLORS["hair_dark"])
    polygon(draw, [(hx - 48, hy - 42), (hx - 16, hy - 66), (hx + 10, hy - 42), (hx + 36, hy - 60), (hx + 50, hy - 28), (hx + 28, hy - 8), (hx - 38, hy - 6)], COLORS["hair"])
    draw_face(draw, hx, hy, pose["face"])

    if pose["legs"] == "air":
        line(draw, [(cx - 112, cy + 94), (cx - 152, cy + 104)], (206, 210, 214), 7)
        line(draw, [(cx - 86, cy + 112), (cx - 132, cy + 126)], (206, 210, 214), 6)
    if pose["face"] == "shock":
        line(draw, [(hx + 62, hy - 48), (hx + 78, hy - 78)], COLORS["accent"], 4)
        line(draw, [(hx + 78, hy - 38), (hx + 102, hy - 56)], COLORS["accent"], 4)

    return img.resize((SIZE, SIZE), Image.Resampling.LANCZOS)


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


def compose_sheet(state: str, frame_paths: list[Path]) -> Path:
    frames = [Image.open(path).convert("RGB") for path in frame_paths]
    sheet = Image.new("RGB", (SIZE * len(frames), SIZE), (255, 255, 255))
    for index, frame in enumerate(frames):
        sheet.paste(frame, (SIZE * index, 0))
    out_path = SOURCE_ROOT / state / f"wolf_{state}_drawn_pose_sheet.png"
    sheet.save(out_path)
    return out_path


def patch_manifest(state: str) -> None:
    path = ROOT / "animation_sources" / "wolf" / state / f"wolf_{state}_source_manifest.json"
    data = json.loads(path.read_text(encoding="utf-8"))
    data["motionType"] = f"drawn_pose_{state}"
    concepts = {
        "idle": "hand-drawn wolf scout idle with ears, tail, head, and breathing pose changes",
        "attack": "hand-drawn wolf scout dagger pounce with ready, wind-up, leap slash, and landing poses",
        "death": "hand-drawn cute defeat with flinch, stumble, sitting pout, and sulky retreat poses",
    }
    data["motionConcept"] = concepts[state]
    data["animatedParts"] = ["full_body", "head", "ears", "tail", "arms", "legs", "dagger", "expression"]
    data["method"] = "hand-drawn raster pose frames created before ASCII conversion; no source-image warping and no ASCII-level frame shifting"
    data["approvalStatus"] = "wolf_drawn_pose_candidate"
    path.write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")


def main() -> None:
    SOURCE_ROOT.mkdir(parents=True, exist_ok=True)
    all_entries: dict[str, list[str]] = {}
    for state, poses in POSES.items():
        raw_dir = SOURCE_ROOT / state / "raw"
        raw_dir.mkdir(parents=True, exist_ok=True)
        frame_paths: list[Path] = []
        for index, pose in enumerate(poses):
            frame = draw_frame(pose)
            out_path = raw_dir / f"wolf_{state}_{index:02}_drawn.png"
            frame.save(out_path)
            frame_paths.append(out_path)
        write_contact(SOURCE_ROOT / state / f"wolf_{state}_drawn_contact.png", frame_paths)
        sheet_path = compose_sheet(state, frame_paths)
        import_sheet("wolf", state, sheet_path, 4)
        patch_manifest(state)
        all_entries[state] = [path.relative_to(ROOT).as_posix() for path in frame_paths]
        print(f"wolf\t{state}\t{sheet_path}")

    (SOURCE_ROOT / "wolf_drawn_pose_manifest.json").write_text(
        json.dumps(
            {
                "id": "wolf",
                "sourceReference": "originals/wolf.png",
                "method": "new hand-drawn raster pose frames based on the wolf character concept and palette",
                "states": all_entries,
            },
            ensure_ascii=False,
            indent=2,
        )
        + "\n",
        encoding="utf-8",
    )


if __name__ == "__main__":
    main()
