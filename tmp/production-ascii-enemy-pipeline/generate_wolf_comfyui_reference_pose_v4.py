from __future__ import annotations

import json
import shutil
from pathlib import Path

from PIL import Image, ImageDraw

import generate_wolf_comfyui_animations as base


ORIGINAL_WORKFLOW_FOR_FRAME = base.workflow_for_frame
ORIGINAL_WRITE_MANIFEST = base.write_manifest

base.OUT_BASE = base.ROOT / "comfyui_animation_sources" / base.ENEMY_ID / "reference_pose_v4"
base.GEN_WIDTH = 512
base.GEN_HEIGHT = 320
base.LOW_MEMORY_GEN_WIDTH = 448
base.LOW_MEMORY_GEN_HEIGHT = 288
base.FREE_MEMORY_AFTER_FRAME = False

DESIGN_SOURCE = base.ROOT / "comfyui_animation_sources" / base.ENEMY_ID / "pose_v3" / "idle" / "frames" / "wolf_idle_00.png"
DESIGN_INPUT_NAME = "match3_wolf_reference_pose_v4_design.png"
GUIDE_INPUT_PREFIX = "match3_wolf_reference_pose_v4"
POSE_GUIDE_ROOT = base.OUT_BASE / "_pose_guides"
DESIGN_REVIEW_PATH = base.OUT_BASE / "_design_reference" / DESIGN_INPUT_NAME


base.NEGATIVE = (
    base.NEGATIVE
    + ", changed skin tone, dark skin, gray skin, black face, shadowed face, changed hair color, changed eye color, "
    "changed costume, different sword, multiple characters, duplicate character, pose sheet, reference sheet, thumbnail grid, "
    "extra silhouette, shadow clone, copied guide drawing, colored stick figure, guide lines, skeleton lines, circles, labels, "
    "returning to frame zero, identical to first frame, same pose as previous frame, stiff pose"
)

base.BASE_PROMPT = (
    "Use image1 only as the character design reference: keep the same light peach skin tone, silver gray hair, golden eyes, "
    "large wolf ears, black outfit with gold trim, one blue sword, and gray tail. Use image2 only as the rough pose guide: "
    "follow the body direction, sword direction, tail direction, and low or high body placement from image2, but do not copy "
    "its guide colors, circles, or stick lines. Create exactly one full-body chibi wolf scout game-sprite keyframe on a plain "
    "white background. No duplicate characters, no pose sheet, no extra silhouettes. Keep a clean cel-shaded mobile game style. "
)

base.STATE_PROMPTS = {
    "idle": {
        "motionType": "wolf_reference_pose_idle_v4",
        "motionConcept": "four efficient idle keys: baseline, inhale, low exhale, rising offset; frame 3 is not identical to frame 0",
        "frames": [
            "Idle key 0. Baseline ready stance: standing centered, sword low to screen-left, tail raised to screen-right, ears up.",
            "Idle key 1. Inhale key: same design, body slightly taller, sword lifted a little, ears perked, tail higher. Not identical to key 0.",
            "Idle key 2. Exhale key: body slightly lower, shoulders down, tail swings behind to the other side, sword still visible. This is the largest idle offset.",
            "Idle key 3. Rising key before looping: body moving upward from key 2, tail halfway back, one ear tilted. Similar direction to key 0 but not the same drawing.",
        ],
    },
    "attack": {
        "motionType": "wolf_reference_pose_attack_v4",
        "motionConcept": "four non-loop attack keys: coiled start, extreme anticipation, slash impact, committed low follow-through",
        "frames": [
            "Attack key 0. Coiled start, not neutral idle: left side of frame, knees bent, sword low behind her, tail high for balance.",
            "Attack key 1. Extreme anticipation: body very low and compressed, torso twisted back, sword pulled far behind the shoulder, ears swept backward.",
            "Attack key 2. Impact: long forward dash slash to screen-right, body stretched, one foot off ground, blue sword extended with a clear slash streak. This is the biggest shape.",
            "Attack key 3. Follow-through end: low landing on screen-right, sword past the target and down, body still leaning forward. Do not return to key 0.",
        ],
    },
    "death": {
        "motionType": "wolf_reference_pose_defeat_v4",
        "motionConcept": "four non-loop defeat keys: hit recoil, airborne knockback, seated collapse, final sulk; never returns standing",
        "frames": [
            "Defeat key 0. Hit recoil: body leaning backward, surprised face, ears up, tail puffed, sword slipping down. Not an attack pose.",
            "Defeat key 1. Knockback: body off balance and moving backward, one foot lifted, sword falling away, ears flattened, tail curled.",
            "Defeat key 2. Collapse: seated on the ground, knees up, sword on the ground beside her, ears drooping, tail wrapped close.",
            "Defeat key 3. Final defeated end: sitting very low and sulking, head down, ears down, sword lying on the ground. Do not stand up.",
        ],
    },
}


def fit_to_input_canvas(source: Path, target: Path) -> None:
    image = Image.open(source).convert("RGB")
    canvas = Image.new("RGB", (base.GEN_WIDTH, base.GEN_HEIGHT), (255, 255, 255))
    scale = min(base.GEN_WIDTH / image.width, base.GEN_HEIGHT / image.height, 1.0)
    fitted = image.resize((round(image.width * scale), round(image.height * scale)))
    canvas.paste(fitted, ((base.GEN_WIDTH - fitted.width) // 2, (base.GEN_HEIGHT - fitted.height) // 2))
    target.parent.mkdir(parents=True, exist_ok=True)
    canvas.save(target)


def draw_pose_guide(state: str, index: int, target: Path) -> None:
    image = Image.new("RGB", (base.GEN_WIDTH, base.GEN_HEIGHT), (255, 255, 255))
    draw = ImageDraw.Draw(image)

    def line(points, fill, width=8):
        draw.line(points, fill=fill, width=width, joint="curve")

    def circle(x, y, r, fill):
        draw.ellipse((x - r, y - r, x + r, y + r), fill=fill)

    # Pose definitions are deliberately simple and single-character only.
    poses = {
        "idle": [
            ((250, 116), (252, 174), (222, 260), (286, 260), (150, 238), (338, 190), (346, 142)),
            ((250, 108), (252, 166), (222, 256), (286, 256), (164, 210), (352, 178), (354, 128)),
            ((250, 128), (252, 188), (214, 264), (294, 264), (158, 226), (346, 204), (130, 160)),
            ((250, 118), (252, 178), (218, 260), (290, 260), (154, 232), (348, 194), (308, 126)),
        ],
        "attack": [
            ((190, 122), (196, 184), (154, 264), (246, 262), (112, 238), (298, 182), (334, 126)),
            ((214, 154), (232, 210), (176, 282), (312, 268), (104, 206), (340, 216), (134, 90)),
            ((292, 126), (278, 186), (206, 258), (374, 252), (168, 214), (150, 178), (460, 132)),
            ((348, 150), (328, 214), (250, 280), (420, 270), (218, 230), (250, 190), (468, 240)),
        ],
        "death": [
            ((258, 124), (242, 188), (210, 266), (300, 262), (150, 238), (340, 218), (130, 230)),
            ((230, 132), (198, 188), (140, 242), (276, 268), (112, 218), (324, 224), (104, 198)),
            ((258, 188), (258, 232), (220, 276), (306, 276), (166, 270), (340, 238), (178, 246)),
            ((284, 202), (282, 246), (226, 282), (338, 282), (176, 284), (364, 258), (196, 274)),
        ],
    }
    head, body, foot_l, foot_r, sword_a, tail, sword_b = poses[state][index]

    # Tail behind body.
    line((body, tail), (160, 160, 160), 16)
    circle(*tail, 18, (190, 190, 190))

    # Body, limbs, head.
    line((head, body), (80, 120, 220), 10)
    line((body, foot_l), (220, 130, 60), 9)
    line((body, foot_r), (220, 130, 60), 9)
    line((body, sword_a), (220, 130, 60), 8)
    circle(*head, 28, (245, 205, 170))
    circle(head[0] - 18, head[1] - 32, 13, (80, 80, 90))
    circle(head[0] + 18, head[1] - 32, 13, (80, 80, 90))

    # Sword direction.
    line((sword_a, sword_b), (40, 165, 230), 10)
    circle(*sword_a, 8, (210, 160, 40))

    target.parent.mkdir(parents=True, exist_ok=True)
    image.save(target)


def prepare_inputs() -> None:
    if not DESIGN_SOURCE.exists():
        raise FileNotFoundError(DESIGN_SOURCE)
    fit_to_input_canvas(DESIGN_SOURCE, DESIGN_REVIEW_PATH)
    shutil.copy2(DESIGN_REVIEW_PATH, base.COMFY_INPUT / DESIGN_INPUT_NAME)
    for state in ("idle", "attack", "death"):
        for index in range(base.FRAME_COUNT):
            guide_path = POSE_GUIDE_ROOT / state / f"wolf_{state}_{index:02}_pose_guide.png"
            draw_pose_guide(state, index, guide_path)
            shutil.copy2(guide_path, base.COMFY_INPUT / guide_input_name(state, index))


def guide_input_name(state: str, index: int) -> str:
    return f"{GUIDE_INPUT_PREFIX}_{state}_{index:02}_guide.png"


def generation_sizes_for_frame(state: str, index: int) -> list[tuple[int, int]]:
    return [(base.GEN_WIDTH, base.GEN_HEIGHT), (base.LOW_MEMORY_GEN_WIDTH, base.LOW_MEMORY_GEN_HEIGHT)]


def workflow_for_frame(state: str, index: int, gen_width: int, gen_height: int) -> dict:
    workflow = ORIGINAL_WORKFLOW_FOR_FRAME(state, index, gen_width, gen_height)
    workflow["5"] = {"class_type": "LoadImage", "inputs": {"image": DESIGN_INPUT_NAME}}
    workflow["13"] = {"class_type": "LoadImage", "inputs": {"image": guide_input_name(state, index)}}
    workflow["6"]["inputs"]["auto_resize_images"] = False
    workflow["6"]["inputs"]["vae"] = ["4", 0]
    workflow["6"]["inputs"]["image1"] = ["5", 0]
    workflow["6"]["inputs"]["image2"] = ["13", 0]
    workflow["12"]["inputs"]["filename_prefix"] = f"match3_ascii_animation/reference_pose_v4/wolf_{state}_f{index:02}"
    return workflow


def write_manifest(state: str, frame_paths: list[Path], contact_path: Path, blockers: list[str] | None = None) -> Path:
    manifest_path = ORIGINAL_WRITE_MANIFEST(state, frame_paths, contact_path, blockers)
    manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
    manifest["sourceReference"] = DESIGN_REVIEW_PATH.relative_to(base.ROOT).as_posix()
    manifest["poseGuideRoot"] = (POSE_GUIDE_ROOT / state).relative_to(base.ROOT).as_posix()
    manifest["workflow"] = "Z-Image Turbo + zimage_flat_color_v2.1, image1 design reference + image2 rough pose guide, auto_resize_images=false"
    manifest["usesReferenceImage"] = True
    manifest["usesPoseGuide"] = True
    manifest["approvalStatus"] = "reference_pose_generated_needs_visual_review" if manifest["frameCountGenerated"] == base.FRAME_COUNT else manifest["approvalStatus"]
    manifest_path.write_text(json.dumps(manifest, ensure_ascii=False, indent=2), encoding="utf-8")
    return manifest_path


base.generation_sizes_for_frame = generation_sizes_for_frame
base.workflow_for_frame = workflow_for_frame
base.write_manifest = write_manifest


if __name__ == "__main__":
    prepare_inputs()
    base.main()
