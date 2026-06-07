from __future__ import annotations

import importlib.util
import json
import shutil
import sys
import time
import urllib.request
import uuid
from pathlib import Path


SERVER = "127.0.0.1:8188"
ROOT = Path(__file__).resolve().parent
OLD_DIR = ROOT / "originals" / "Old"
BACKUP_ROOT = ROOT / "originals" / "Old_regen_backups"
MANIFEST = OLD_DIR / "humanized_regen_manifest_sd15.json"

CKPT = "counterfeitV30_v30_fp16.safetensors"
LORA = "simple_chibi_artstyle_v1_sd15.safetensors"
LORA_STRENGTH = 0.58


def load_z_specs():
    source = ROOT / "regenerate_old_humanized_sprites.py"
    spec = importlib.util.spec_from_file_location("humanized_z_specs", source)
    if spec is None or spec.loader is None:
        raise RuntimeError(f"Could not load {source}")
    module = importlib.util.module_from_spec(spec)
    sys.modules[spec.name] = module
    spec.loader.exec_module(module)
    return module


Z = load_z_specs()

BASE_PROMPT = (
    "masterpiece, best quality, ultra-detailed illustration, beautiful detailed eyes, chibi, full body, "
    "one single adult human female enemy character, centered, three-quarter front view, compact mobile RPG sprite, "
    "clearly human female face and body, expressive eyes, soft cheeks, modest fantasy outfit, readable silhouette, "
    "monster identity expressed through costume, mask, texture, hair, wings, tail, armor motifs, or magical material, "
    "not a pure creature body. Species skin colors are softened into low-saturation bright human skin tints. "
    "Undead, ghost, wraith, and spirit characters may have pale translucent skin, but the human face remains clear. "
    "plain white background, no text, no watermark"
)

NEGATIVE_PROMPT = (
    "EasyNegative, badhandv4, pure monster, animal-only mascot, creature body, no human face, skull head replacing face, "
    "empty skull face, male, masculine body, beard, old man, realistic, photorealistic, 3d render, western comic style, "
    "neon green skin, saturated blue skin, harsh zombie green skin, corpse-green skin, monster face, extra characters, "
    "floating object, floating icon, too many accessories, random props, cropped body, close-up portrait, off-center, "
    "bad anatomy, extra arms, extra legs, malformed hands, gore, blood, horror corpse, sexualized, revealing outfit, "
    "text, logo, watermark, signature, frame, border, lowres, blurry"
)


def post_prompt(prompt: dict) -> str:
    data = json.dumps({"prompt": prompt, "client_id": str(uuid.uuid4())}).encode("utf-8")
    req = urllib.request.Request(f"http://{SERVER}/prompt", data=data, headers={"Content-Type": "application/json"})
    with urllib.request.urlopen(req, timeout=30) as res:
        return json.loads(res.read().decode("utf-8"))["prompt_id"]


def get_json(path: str, timeout: int = 30) -> dict:
    with urllib.request.urlopen(f"http://{SERVER}/{path}", timeout=timeout) as res:
        return json.loads(res.read().decode("utf-8"))


def workflow(spec) -> dict:
    positive = f"{BASE_PROMPT}, {spec.detail}"
    return {
        "1": {"class_type": "CheckpointLoaderSimple", "inputs": {"ckpt_name": CKPT}},
        "2": {"class_type": "CLIPSetLastLayer", "inputs": {"clip": ["1", 1], "stop_at_clip_layer": -2}},
        "3": {"class_type": "LoraLoader", "inputs": {"model": ["1", 0], "clip": ["2", 0], "lora_name": LORA, "strength_model": LORA_STRENGTH, "strength_clip": LORA_STRENGTH}},
        "4": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["3", 1], "text": positive}},
        "5": {"class_type": "CLIPTextEncode", "inputs": {"clip": ["3", 1], "text": NEGATIVE_PROMPT}},
        "6": {"class_type": "EmptyLatentImage", "inputs": {"width": 512, "height": 512, "batch_size": 1}},
        "7": {
            "class_type": "KSampler",
            "inputs": {
                "model": ["3", 0],
                "positive": ["4", 0],
                "negative": ["5", 0],
                "latent_image": ["6", 0],
                "seed": spec.seed,
                "steps": 26,
                "cfg": 6.4,
                "sampler_name": "euler_ancestral",
                "scheduler": "normal",
                "denoise": 1.0,
            },
        },
        "8": {"class_type": "VAEDecode", "inputs": {"samples": ["7", 0], "vae": ["1", 2]}},
        "9": {"class_type": "SaveImage", "inputs": {"images": ["8", 0], "filename_prefix": f"match3_old_regen_sd15/{spec.enemy_id}_humanized"}},
    }


def wait_for_images(prompt_id: str) -> list[dict]:
    start = time.time()
    while True:
        history = get_json(f"history/{prompt_id}")
        if prompt_id in history:
            item = history[prompt_id]
            status = item.get("status", {})
            if not status.get("completed", False):
                raise RuntimeError(json.dumps(status, ensure_ascii=False, indent=2))
            images: list[dict] = []
            for node_output in item.get("outputs", {}).values():
                images.extend(node_output.get("images", []))
            return images
        if time.time() - start > 180:
            raise TimeoutError(prompt_id)
        time.sleep(1.0)


def validate_object_info() -> None:
    info = get_json("object_info", timeout=60)
    missing: list[str] = []
    if CKPT not in info["CheckpointLoaderSimple"]["input"]["required"]["ckpt_name"][0]:
        missing.append(CKPT)
    if LORA not in info["LoraLoader"]["input"]["required"]["lora_name"][0]:
        missing.append(LORA)
    if missing:
        raise RuntimeError("Missing ComfyUI models: " + ", ".join(missing))


def backup_existing() -> Path:
    timestamp = time.strftime("%Y%m%d_%H%M%S")
    backup_dir = BACKUP_ROOT / f"{timestamp}_sd15"
    backup_dir.mkdir(parents=True, exist_ok=False)
    for spec in Z.SPECS:
        source = OLD_DIR / f"{spec.enemy_id}.png"
        if source.exists():
            shutil.copy2(source, backup_dir / source.name)
    return backup_dir


def main() -> None:
    validate_object_info()
    backup_dir = backup_existing()
    results: list[dict] = []
    for index, spec in enumerate(Z.SPECS, start=1):
        print(f"[{index}/{len(Z.SPECS)}] queue {spec.enemy_id}", flush=True)
        prompt_id = post_prompt(workflow(spec))
        images = wait_for_images(prompt_id)
        if not images:
            raise RuntimeError(f"No image output for {spec.enemy_id}")
        image = images[-1]
        source = Path("C:/Unity/ComfyUI/output") / image["subfolder"] / image["filename"]
        target = OLD_DIR / f"{spec.enemy_id}.png"
        if not source.exists():
            raise FileNotFoundError(source)
        shutil.copy2(source, target)
        print(f"  saved {target}", flush=True)
        results.append({"enemyId": spec.enemy_id, "seed": spec.seed, "source": str(source), "target": str(target)})
    MANIFEST.write_text(
        json.dumps(
            {
                "generatedAt": time.strftime("%Y-%m-%d %H:%M:%S"),
                "backupDir": str(backup_dir),
                "preservedDir": str(OLD_DIR / "keep"),
                "modelStack": {
                    "checkpoint": CKPT,
                    "lora": LORA,
                    "loraStrength": LORA_STRENGTH,
                    "clipSkip": -2,
                    "steps": 26,
                    "cfg": 6.4,
                    "sampler": "euler_ancestral",
                    "scheduler": "normal",
                },
                "results": results,
            },
            ensure_ascii=False,
            indent=2,
        ),
        encoding="utf-8",
    )
    print(MANIFEST, flush=True)


if __name__ == "__main__":
    main()
