from __future__ import annotations

import generate_wolf_comfyui_animations as base


base.OUT_BASE = base.ROOT / "comfyui_animation_sources" / base.ENEMY_ID / "pose_v3"
base.GEN_WIDTH = 576
base.GEN_HEIGHT = 384
base.LOW_MEMORY_GEN_WIDTH = 512
base.LOW_MEMORY_GEN_HEIGHT = 320
base.FREE_MEMORY_AFTER_FRAME = False

base.NEGATIVE = (
    base.NEGATIVE
    + ", multiple characters, two characters, three characters, duplicate character, duplicate poses, pose sheet, sprite sheet, "
    "turnaround sheet, character lineup, reference sheet, comparison sheet, black silhouette copy, shadow clone, grey clone, "
    "thumbnail grid, panels, comic panel, four poses in one image, contact sheet, extra body, extra head, extra sword, "
    "standing still during attack, neutral pose during defeat, weak action, unclear pose, huge portrait head, cropped feet"
)

base.BASE_PROMPT = (
    "Create exactly one single full-body chibi wolf scout enemy character in the image, no duplicates and no extra silhouettes. "
    "Plain white background. Keep the same character identity in every frame: large dark wolf ears with pale inner fur, silver gray hair, "
    "golden eyes, black rogue outfit with gold trim, one short blue sword, fluffy gray tail, black boots. Do not redesign the character. "
    "Use a clean mobile game sprite style, flat color, cel shaded, readable body outline, clear separation between sword, tail, ears, arms, and legs. "
    "The image is one animation keyframe only, not a sheet, not a lineup, not a reference page. "
)

base.STATE_PROMPTS = {
    "idle": {
        "motionType": "wolf_alert_idle_pose_v3",
        "motionConcept": "one-character idle loop with stable ready stance, ear twitch, breathing, and tail sway",
        "frames": [
            "Idle frame 0. One character centered. Feet planted, sword angled down to screen-left, tail raised behind to screen-right, ears alert, calm ready expression.",
            "Idle frame 1. One character only. Same stance and same outfit, shoulders slightly raised as if breathing in, ears a little higher, tail lifted a little more, sword still down.",
            "Idle frame 2. One character only. Same camera and size, body dips slightly as if breathing out, tail sways behind to the other side, ears tilt outward, sword still visible.",
            "Idle frame 3. One character only. Return toward the first ready pose, small ear twitch, tail halfway back, no attack and no defeat.",
        ],
    },
    "attack": {
        "motionType": "wolf_blade_dash_pose_v3",
        "motionConcept": "one-character dash slash with clear ready, crouch, lunge impact, and low recovery",
        "frames": [
            "Attack frame 0. One character on the left side of the frame. Ready stance, knees bent, sword low behind her to screen-left, tail lifted, eyes focused.",
            "Attack frame 1. One character only. Deep crouching wind-up: body low near the ground, torso twisted back, sword pulled far behind her shoulder, ears swept backward, tail stretched for balance.",
            "Attack frame 2. One character only. Fast lunge slash toward screen-right: body stretched forward, one foot off the ground, sword extended in a long bright diagonal slash arc, hair and tail streaming backward.",
            "Attack frame 3. One character only. Low landing recovery on screen-right, one knee bent near the ground, sword extended down after the slash, tail and hair overshooting forward.",
        ],
    },
    "death": {
        "motionType": "wolf_cute_defeat_pose_v3",
        "motionConcept": "one-character cute defeat with hit stun, knockback, seated collapse, and sulking end pose",
        "frames": [
            "Defeat frame 0. One character only. Hit stun pose, body leaning backward sharply, ears straight up, tail puffed, sword slipping downward, surprised face.",
            "Defeat frame 1. One character only. Knocked backward off balance, one foot lifted, arms flailing, sword nearly dropped, ears flattened, tail curled tight.",
            "Defeat frame 2. One character only. Seated collapse on the ground, knees up, sword lying beside her, ears drooping, tail wrapped around body, cute pout.",
            "Defeat frame 3. One character only. Final sulking defeated pose, sitting low and turned partly away, sword dragged behind or lying on ground, ears down, tail trailing.",
        ],
    },
}


def generation_sizes_for_frame(state: str, index: int) -> list[tuple[int, int]]:
    return [(base.GEN_WIDTH, base.GEN_HEIGHT), (base.LOW_MEMORY_GEN_WIDTH, base.LOW_MEMORY_GEN_HEIGHT)]


base.generation_sizes_for_frame = generation_sizes_for_frame


if __name__ == "__main__":
    base.main()
