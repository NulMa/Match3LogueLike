from __future__ import annotations

import generate_wolf_comfyui_animations as base


# v6 is a restart after the direct image1+image2 reference path produced blurred
# guide artifacts. Keep the original wolf.png as the identity source recorded in
# the manifest, but drive acting with stricter single-frame prompts.
base.OUT_BASE = base.ROOT / "comfyui_animation_sources" / base.ENEMY_ID / "pose_v6"
base.GEN_WIDTH = 576
base.GEN_HEIGHT = 384
base.LOW_MEMORY_GEN_WIDTH = 512
base.LOW_MEMORY_GEN_HEIGHT = 320
base.FREE_MEMORY_AFTER_FRAME = False

base.NEGATIVE = (
    base.NEGATIVE
    + ", changed skin tone, dark skin, tan skin, gray face, shadowed face, changed eye color, changed hair color, "
    "missing peach face, missing silver hair, missing yellow eyes, missing black outfit, missing gold trim, "
    "missing blue sword, missing large wolf ears, missing fluffy gray tail, full animal body, realistic wolf, "
    "multiple characters, two characters, duplicate character, duplicate poses, pose sheet, sprite sheet, "
    "turnaround sheet, character lineup, reference sheet, comparison sheet, black silhouette copy, shadow clone, "
    "thumbnail grid, panels, comic panel, four poses in one image, contact sheet, extra body, extra head, extra sword, "
    "same pose as previous frame, returning to first frame, loop end identical to start, stiff standing pose, "
    "standing still during attack, neutral pose during defeat, weak action, unclear pose, huge portrait head, cropped feet"
)

base.BASE_PROMPT = (
    "Create exactly one single full-body chibi wolf scout enemy sprite keyframe on a plain white background. "
    "Preserve the original wolf.png design identity exactly: light peach face and hands, large golden yellow eyes, "
    "silver gray layered bob hair with a curled forelock and black hairpin accents, huge dark navy-black triangular wolf ears "
    "with pale gray inner fur, compact black rogue battle outfit with small gold trim and belts, one short blue-steel sword "
    "with gold guard, black boots, and one large fluffy gray tail. Keep the same cute confident wolf-girl species and palette; "
    "do not redesign her into a different costume, a pure animal, or a dark-skinned variant. "
    "Use clean flat cel shading, crisp readable game-sprite shapes, generous padding, no scenery, no text, no extra character. "
)

base.STATE_PROMPTS = {
    "idle": {
        "motionType": "wolf_alert_idle_pose_v6",
        "motionConcept": "four efficient idle keys with visible breathing, ear twitch, tail sway, and no identical end frame",
        "frames": [
            "Idle frame 0 of 4. Alert ready key: centered full body, knees slightly bent, sword angled down-left, free hand open, tail curled high to screen-right, ears tall and symmetric.",
            "Idle frame 1 of 4. Inhale key: body rises a little taller, shoulders lift, sword hand comes closer to the chest, ears perk higher, tail lifts and expands behind her.",
            "Idle frame 2 of 4. Exhale key: body dips lower, head tilts forward with focused eyes, tail sways across behind to the opposite side, hair forelock bounces down, sword still visible.",
            "Idle frame 3 of 4. Recovery key before loop: body rises halfway from frame 2, one ear tilts outward, tail is midway back and not identical to frame 0, sword returns low.",
        ],
    },
    "attack": {
        "motionType": "wolf_blade_pounce_pose_v6",
        "motionConcept": "non-loop four-key pounce slash: coiled start, extreme crouch, slash impact, low follow-through",
        "frames": [
            "Attack frame 0 of 4. Coiled start, not default standing: character placed left of center, body leaning forward, knees bent, sword low behind her to screen-left, tail high for balance, eyes narrowed.",
            "Attack frame 1 of 4. Extreme anticipation: body very low and compressed near the ground, torso twisted backward, sword pulled far behind the shoulder, ears swept back, tail stretched opposite the sword.",
            "Attack frame 2 of 4. Main impact: explosive lunge to screen-right, body stretched horizontally, one foot off the ground, blue sword cutting a wide bright diagonal slash arc, hair and tail streaming backward. This is the largest silhouette change.",
            "Attack frame 3 of 4. Committed follow-through end: character lands on the right side in a low crouch, sword extended past the target and angled down, tail overshoots forward, body still leaning. Do not return to frame 0.",
        ],
    },
    "death": {
        "motionType": "wolf_cute_defeat_pose_v6",
        "motionConcept": "non-loop cute defeat: hit recoil, knockback, seated collapse, final sulk; never returns standing",
        "frames": [
            "Defeat frame 0 of 4. Just-hit recoil, not neutral: body leaning backward, surprised small open mouth, ears sharply up, tail puffed round, sword slipping downward but still in hand.",
            "Defeat frame 1 of 4. Knockback key: body tipped farther backward with one boot lifted, arms flailing, sword almost dropped, ears flattened unevenly, tail curling inward for balance.",
            "Defeat frame 2 of 4. Collapse key: seated on the ground with knees up, sword lying beside her hand, ears drooping, tail wrapped partly around the body, cute pout, no gore.",
            "Defeat frame 3 of 4. Final defeated end: sitting very low and turned slightly away, head bowed, ears down, sword on the ground in front, tail trailing behind. Do not stand up and do not match frame 0.",
        ],
    },
}


def generation_sizes_for_frame(state: str, index: int) -> list[tuple[int, int]]:
    return [(base.GEN_WIDTH, base.GEN_HEIGHT), (base.LOW_MEMORY_GEN_WIDTH, base.LOW_MEMORY_GEN_HEIGHT)]


base.generation_sizes_for_frame = generation_sizes_for_frame


if __name__ == "__main__":
    base.main()
