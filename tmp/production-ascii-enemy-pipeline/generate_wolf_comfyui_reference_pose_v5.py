from __future__ import annotations

import generate_wolf_comfyui_reference_pose_v4 as v4
import generate_wolf_comfyui_animations as base


# v5 keeps the original wolf art as the design reference. The pose guide is the
# only source allowed to pull frame 0 away from the default standing sprite.
base.OUT_BASE = base.ROOT / "comfyui_animation_sources" / base.ENEMY_ID / "reference_pose_v5"
base.GEN_WIDTH = 448
base.GEN_HEIGHT = 288
base.LOW_MEMORY_GEN_WIDTH = 384
base.LOW_MEMORY_GEN_HEIGHT = 256

v4.DESIGN_SOURCE = base.ROOT / "originals" / "wolf.png"
v4.DESIGN_INPUT_NAME = "match3_wolf_reference_pose_v5_original_design.png"
v4.GUIDE_INPUT_PREFIX = "match3_wolf_reference_pose_v5"
v4.POSE_GUIDE_ROOT = base.OUT_BASE / "_pose_guides"
v4.DESIGN_REVIEW_PATH = base.OUT_BASE / "_reference_inputs" / v4.DESIGN_INPUT_NAME


if __name__ == "__main__":
    v4.prepare_inputs()
    base.main()
