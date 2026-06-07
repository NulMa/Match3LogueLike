from __future__ import annotations

import importlib.util
import json
import sys
from pathlib import Path


ROOT = Path(__file__).resolve().parent
PACK_PATH = ROOT / "build_production_pack.py"
API_WORKFLOW = ROOT / "fire_bat_api_workflow.json"
UI_WORKFLOW = ROOT / "fire_bat_ui_workflow.json"


def load_pack():
    spec = importlib.util.spec_from_file_location("production_pack", PACK_PATH)
    if spec is None or spec.loader is None:
        raise RuntimeError(f"Could not load {PACK_PATH}")
    module = importlib.util.module_from_spec(spec)
    sys.modules[spec.name] = module
    spec.loader.exec_module(module)
    return module


def main() -> None:
    pack = load_pack()
    enemy = next(enemy for enemy in pack.ENEMIES if enemy.enemy_id == "fire_bat")
    workflow = pack.build_workflow(enemy, use_lora=True)
    API_WORKFLOW.write_text(
        json.dumps(workflow, ensure_ascii=False, indent=2),
        encoding="utf-8",
    )
    positive = workflow["5"]["inputs"]["prompt"]
    negative = workflow["6"]["inputs"]["prompt"]
    ui_workflow = build_ui_workflow(positive, negative)
    UI_WORKFLOW.write_text(
        json.dumps(ui_workflow, ensure_ascii=False, indent=2),
        encoding="utf-8",
    )
    print(API_WORKFLOW)
    print(UI_WORKFLOW)


def build_ui_workflow(positive: str, negative: str) -> dict:
    links = [
        [1, 1, 0, 2, 0, "MODEL"],
        [2, 2, 0, 11, 0, "MODEL"],
        [3, 3, 0, 11, 1, "CLIP"],
        [4, 11, 0, 8, 0, "MODEL"],
        [5, 11, 1, 5, 0, "CLIP"],
        [6, 11, 1, 6, 0, "CLIP"],
        [7, 5, 0, 8, 1, "CONDITIONING"],
        [8, 6, 0, 8, 2, "CONDITIONING"],
        [9, 7, 0, 8, 3, "LATENT"],
        [10, 8, 0, 9, 0, "LATENT"],
        [11, 4, 0, 9, 1, "VAE"],
        [12, 9, 0, 10, 0, "IMAGE"],
    ]

    def node(
        node_id: int,
        node_type: str,
        pos: list[int],
        size: list[int],
        inputs: list[dict],
        outputs: list[dict],
        widgets: list,
        order: int,
    ) -> dict:
        return {
            "id": node_id,
            "type": node_type,
            "pos": pos,
            "size": size,
            "flags": {},
            "order": order,
            "mode": 0,
            "inputs": inputs,
            "outputs": outputs,
            "properties": {"Node name for S&R": node_type},
            "widgets_values": widgets,
        }

    return {
        "last_node_id": 11,
        "last_link_id": 12,
        "nodes": [
            node(1, "UNETLoader", [-900, -250], [320, 82], [], [{"name": "MODEL", "type": "MODEL", "links": [1], "slot_index": 0}], ["z_image_turbo_bf16.safetensors", "fp8_e4m3fn"], 0),
            node(2, "ModelSamplingFlux", [-520, -250], [320, 130], [{"name": "model", "type": "MODEL", "link": 1}], [{"name": "MODEL", "type": "MODEL", "links": [2], "slot_index": 0}], [1.15, 0.5, 512, 512], 1),
            node(3, "CLIPLoader", [-900, 20], [320, 106], [], [{"name": "CLIP", "type": "CLIP", "links": [3], "slot_index": 0}], ["qwen_3_4b.safetensors", "qwen_image", "default"], 2),
            node(4, "VAELoader", [170, 420], [320, 58], [], [{"name": "VAE", "type": "VAE", "links": [11], "slot_index": 0}], ["ae.safetensors"], 3),
            node(11, "LoraLoader", [-130, -140], [340, 126], [{"name": "model", "type": "MODEL", "link": 2}, {"name": "clip", "type": "CLIP", "link": 3}], [{"name": "MODEL", "type": "MODEL", "links": [4], "slot_index": 0}, {"name": "CLIP", "type": "CLIP", "links": [5, 6], "slot_index": 1}], ["zimage_flat_color_v2.1.safetensors", 0.5, 0.5], 4),
            node(5, "TextEncodeZImageOmni", [300, -360], [520, 220], [{"name": "clip", "type": "CLIP", "link": 5}], [{"name": "CONDITIONING", "type": "CONDITIONING", "links": [7], "slot_index": 0}], [positive, True], 5),
            node(6, "TextEncodeZImageOmni", [300, -80], [520, 180], [{"name": "clip", "type": "CLIP", "link": 6}], [{"name": "CONDITIONING", "type": "CONDITIONING", "links": [8], "slot_index": 0}], [negative, True], 6),
            node(7, "EmptyLatentImage", [300, 170], [320, 106], [], [{"name": "LATENT", "type": "LATENT", "links": [9], "slot_index": 0}], [512, 512, 1], 7),
            node(8, "KSampler", [900, -120], [340, 262], [{"name": "model", "type": "MODEL", "link": 4}, {"name": "positive", "type": "CONDITIONING", "link": 7}, {"name": "negative", "type": "CONDITIONING", "link": 8}, {"name": "latent_image", "type": "LATENT", "link": 9}], [{"name": "LATENT", "type": "LATENT", "links": [10], "slot_index": 0}], [606050112, "fixed", 9, 1.0, "euler", "simple", 1.0], 8),
            node(9, "VAEDecode", [1330, 70], [240, 82], [{"name": "samples", "type": "LATENT", "link": 10}, {"name": "vae", "type": "VAE", "link": 11}], [{"name": "IMAGE", "type": "IMAGE", "links": [12], "slot_index": 0}], [], 9),
            node(10, "SaveImage", [1640, 70], [320, 82], [{"name": "images", "type": "IMAGE", "link": 12}], [], ["match3_ascii_production/fire_bat"], 10),
        ],
        "links": links,
        "groups": [],
        "config": {},
        "extra": {"ds": {"scale": 0.75, "offset": [960, 420]}},
        "version": 0.4,
    }


if __name__ == "__main__":
    main()
