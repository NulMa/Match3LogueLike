from __future__ import annotations

from pathlib import Path

import generate_wolf_comfyui_animations as base


base.OUT_BASE = base.ROOT / "comfyui_animation_sources" / base.ENEMY_ID / "pose_v2"
base.GEN_WIDTH = 576
base.GEN_HEIGHT = 384
base.LOW_MEMORY_GEN_WIDTH = 512
base.LOW_MEMORY_GEN_HEIGHT = 320
base.FREE_MEMORY_AFTER_FRAME = False

base.NEGATIVE = (
    base.NEGATIVE
    + ", standing still, same pose as previous frame, idle pose during attack, attack pose during defeat, "
    "portrait crop, only head and shoulders, tiny body, huge empty space, inconsistent costume, different face, "
    "extra sword, missing sword, unreadable action, weak silhouette, stiff doll pose"
)

base.BASE_PROMPT = (
    "Animation keyframe for a compact chibi wolf scout enemy in a mobile game. Keep the same character identity in every frame: "
    "large dark wolf ears with pale inner fur, silver gray hair, golden eyes, black rogue outfit with gold trim, short blue sword, "
    "fluffy gray tail, black boots. Do not redesign the character between frames. Use a plain white background and a full-body "
    "landscape game-sprite composition. The pose must read as a black silhouette first, with a clear action line and clear spacing "
    "between head, sword, tail, arms, and legs. Keep the character fully inside frame, no crop. Flat color, clean cel-shaded anime "
    "mobile game asset, limited palette, no scenery, no text. "
)

base.STATE_PROMPTS = {
    "idle": {
        "motionType": "wolf_alert_idle_pose_v2",
        "motionConcept": "small readable idle loop with stable identity, ears twitching, breathing, and tail sway",
        "frames": [
            "Frame 0 of 4 idle baseline. Full body centered, feet planted, sword angled down to screen-left, tail high to screen-right, ears alert. This is the exact reference pose for the loop.",
            "Frame 1 of 4 idle inhale. Keep the same stance and costume, but raise shoulders slightly, lift ears, move tail farther to screen-right, sword still angled down. Only small breathing motion.",
            "Frame 2 of 4 idle exhale. Same scale and camera, body dips lower by a small amount, tail swings to screen-left behind the body, ears tilt outward. Sword angle remains similar.",
            "Frame 3 of 4 idle return. Same baseline pose, tail halfway back to screen-right, ears uneven with a small twitch, body returning upward. No attack, no crouch, no defeat.",
        ],
    },
    "attack": {
        "motionType": "wolf_blade_dash_pose_v2",
        "motionConcept": "clear 4-beat dash slash: ready, deep wind-up, horizontal slash impact, low follow-through",
        "frames": [
            "Frame 0 of 4 attack ready. Full-body ready stance on the left half of the frame, knees bent, sword low behind her to screen-left, tail lifted for balance, eyes focused forward.",
            "Frame 1 of 4 attack anticipation. Extreme crouch and coil: body very low, one knee close to ground, torso twisted back, sword pulled far behind her head to screen-left, ears swept backward, tail stretched opposite. Huge silhouette change from idle.",
            "Frame 2 of 4 attack impact. Main action must dominate the silhouette: wolf scout lunges fast toward screen-right, body stretched horizontally, one foot off the ground, blue sword cuts a long bright diagonal slash arc across the front. Hair and tail stream backward. This frame must not look like standing.",
            "Frame 3 of 4 attack recovery. Low landing on screen-right, one hand near the ground, sword extended past the target to screen-right/down, tail and hair overshoot forward. Clear follow-through after a completed slash, not a ready pose.",
        ],
    },
    "death": {
        "motionType": "wolf_cute_defeat_pose_v2",
        "motionConcept": "clear cute defeat: hit stun, knockback, sitting collapse, tiny sulking retreat",
        "frames": [
            "Frame 0 of 4 defeat hit stun. She is struck and surprised: body leaning sharply backward, ears vertical, tail puffed, sword slipping downward, small star or impact mark allowed. This is not a neutral stance.",
            "Frame 1 of 4 defeat knockback. She tumbles backward diagonally toward screen-left, one foot in the air, arms flailing, sword almost dropped, ears flattened, tail curled tight. Strong off-balance silhouette.",
            "Frame 2 of 4 defeat collapse. She has fallen into a seated pout on the ground, knees up, sword lying beside her, ears drooping, tail wrapped around her body. Full body low in the frame.",
            "Frame 3 of 4 defeat end. Small sulking retreat pose: she turns partly away while sitting or crawling back, sword left on the ground or dragged behind, ears down, tail trailing. No gore, no dramatic death, cute defeated mood.",
        ],
    },
}


def generation_sizes_for_frame(state: str, index: int) -> list[tuple[int, int]]:
    return [(base.GEN_WIDTH, base.GEN_HEIGHT), (base.LOW_MEMORY_GEN_WIDTH, base.LOW_MEMORY_GEN_HEIGHT)]


base.generation_sizes_for_frame = generation_sizes_for_frame


if __name__ == "__main__":
    base.main()
