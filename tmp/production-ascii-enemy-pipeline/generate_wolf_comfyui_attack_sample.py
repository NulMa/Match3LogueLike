from __future__ import annotations

import json
import shutil
import time
import urllib.error
import urllib.parse
import urllib.request
from pathlib import Path


ROOT = Path(__file__).resolve().parent
REPO_ROOT = ROOT.parents[1]
COMFY_ROOT = Path(r"C:\Unity\ComfyUI")
COMFY_INPUT = COMFY_ROOT / "input"
COMFY_URL = "http://127.0.0.1:8188"

SOURCE = ROOT / "originals" / "wolf.png"
INPUT_NAME = "match3_wolf_reference.png"
INPUT_PATH = COMFY_INPUT / INPUT_NAME
OUT_ROOT = ROOT / "comfyui_animation_sources" / "wolf" / "attack"
FRAMES_DIR = OUT_ROOT / "frames"
FRAME_WIDTH = 768
FRAME_HEIGHT = 512
GEN_WIDTH = 512
GEN_HEIGHT = 512
FRAME_COUNT = 4
USE_REFERENCE_IMAGE = False

NEGATIVE = (
    "different character, wrong species, pure animal, wolf beast, animal-only mascot, no human girl features, "
    "missing sword, missing large wolf ears, missing fluffy tail, wrong hair color, black hair, blue hair, "
    "different outfit, realistic proportions, photorealistic, 3d render, western comic, heavy sketch lines, "
    "messy brush strokes, noisy texture, complex background, scenery, extra characters, duplicate character, "
    "cropped body, cropped sword, cropped tail, cropped ears, close-up portrait, off-frame weapon, "
    "bad anatomy, broken limbs, extra arms, extra legs, malformed hands, distorted face, asymmetrical eyes, "
    "overly sexualized outfit, gore, blood, text, logo, watermark, signature, frame border, low resolution, blurry"
)

BASE_PROMPT = (
    "Use the attached reference image as the exact identity source. Preserve the same chibi wolf-girl character: "
    "huge dark wolf ears with pale inner fur, silver gray layered hair with curled forelock, golden yellow eyes, "
    "small confident mouth, black battle outfit with gold accents, short sword with blue blade in hand, fluffy gray tail, "
    "black boots and compact fantasy rogue silhouette. Produce one single full-body game animation frame on a plain white background. "
    "Square generation frame, character and sword fully inside the frame with generous padding; this sample will be placed onto a 768x512 landscape review frame after generation. "
    "Flat color, clean cel-shaded anime mobile game asset, crisp readable silhouette, limited palette, no scenery, no text. "
)

FRAME_PROMPTS = [
    (
        "Frame 0 of 4, readable neutral ready pose. The wolf scout faces three-quarter front, sword held low to screen-left, "
        "tail curved behind her to screen-right, ears alert, balanced stance. Keep very close to the reference pose."
    ),
    (
        "Frame 1 of 4, strong anticipation. She crouches and twists her torso back, sword pulled farther behind her to screen-left, "
        "tail sweeps opposite for balance, ears tilt with focus, knees bent before a pounce. The pose must clearly prepare a slash."
    ),
    (
        "Frame 2 of 4, main action. She lunges diagonally across the frame with the blue sword slashing in a wide horizontal arc, "
        "hair and tail follow through, one foot lifted, small simple slash streak near the blade. This is the largest silhouette change."
    ),
    (
        "Frame 3 of 4, recovery. She lands low after the slash, sword extended down and slightly forward, tail settling behind, "
        "hair still moving, confident expression returning. Keep identity and outfit consistent."
    ),
]


def request_json(path: str, payload: dict | None = None, timeout: int = 10) -> dict:
    data = None
    headers = {}
    if payload is not None:
        data = json.dumps(payload).encode("utf-8")
        headers["Content-Type"] = "application/json"
    request = urllib.request.Request(COMFY_URL + path, data=data, headers=headers)
    with urllib.request.urlopen(request, timeout=timeout) as response:
        return json.loads(response.read().decode("utf-8"))


def wait_for_server() -> None:
    for _ in range(60):
        try:
            request_json("/system_stats", timeout=5)
            return
        except (urllib.error.URLError, TimeoutError):
            time.sleep(1)
    raise RuntimeError("ComfyUI server is not responding")


def workflow_for_frame(index: int) -> dict:
    seed = 606100100 + index
    positive = BASE_PROMPT + FRAME_PROMPTS[index]
    workflow = {
        "1": {
            "class_type": "UNETLoader",
            "inputs": {"unet_name": "z_image_turbo_bf16.safetensors", "weight_dtype": "fp8_e4m3fn"},
        },
        "2": {
            "class_type": "ModelSamplingFlux",
            "inputs": {"model": ["1", 0], "max_shift": 1.15, "base_shift": 0.5, "width": GEN_WIDTH, "height": GEN_HEIGHT},
        },
        "3": {
            "class_type": "CLIPLoader",
            "inputs": {"clip_name": "qwen_3_4b.safetensors", "type": "qwen_image", "device": "default"},
        },
        "4": {"class_type": "VAELoader", "inputs": {"vae_name": "ae.safetensors"}},
        "6": {
            "class_type": "TextEncodeZImageOmni",
            "inputs": {
                "clip": ["11", 1],
                "prompt": positive,
                "auto_resize_images": True,
            },
        },
        "7": {
            "class_type": "TextEncodeZImageOmni",
            "inputs": {
                "clip": ["11", 1],
                "prompt": NEGATIVE,
                "auto_resize_images": True,
            },
        },
        "8": {"class_type": "EmptyLatentImage", "inputs": {"width": GEN_WIDTH, "height": GEN_HEIGHT, "batch_size": 1}},
        "9": {
            "class_type": "KSampler",
            "inputs": {
                "model": ["11", 0],
                "seed": seed,
                "steps": 7,
                "cfg": 1.0,
                "sampler_name": "euler",
                "scheduler": "simple",
                "positive": ["6", 0],
                "negative": ["7", 0],
                "latent_image": ["8", 0],
                "denoise": 1.0,
            },
        },
        "10": {"class_type": "VAEDecode", "inputs": {"samples": ["9", 0], "vae": ["4", 0]}},
        "11": {
            "class_type": "LoraLoader",
            "inputs": {
                "model": ["2", 0],
                "clip": ["3", 0],
                "lora_name": "zimage_flat_color_v2.1.safetensors",
                "strength_model": 0.5,
                "strength_clip": 0.5,
            },
        },
        "12": {
            "class_type": "SaveImage",
            "inputs": {"images": ["10", 0], "filename_prefix": f"match3_ascii_animation/wolf_attack_sample_f{index:02}"},
        },
    }
    if USE_REFERENCE_IMAGE:
        workflow["5"] = {
            "class_type": "LoadImage",
            "inputs": {"image": INPUT_NAME},
        }
        workflow["6"]["inputs"]["vae"] = ["4", 0]
        workflow["6"]["inputs"]["image1"] = ["5", 0]
    return workflow


def submit_and_wait(workflow: dict) -> list[dict]:
    response = request_json("/prompt", {"prompt": workflow}, timeout=20)
    prompt_id = response["prompt_id"]
    for _ in range(1200):
        try:
            history = request_json(f"/history/{prompt_id}", timeout=30)
        except (urllib.error.URLError, TimeoutError):
            time.sleep(2)
            continue
        if prompt_id in history:
            entry = history[prompt_id]
            if entry.get("status", {}).get("completed") is False:
                raise RuntimeError(json.dumps(entry.get("status"), ensure_ascii=False))
            images: list[dict] = []
            for output in entry.get("outputs", {}).values():
                images.extend(output.get("images", []))
            if images:
                return images
        time.sleep(1)
    raise RuntimeError(f"Timed out waiting for prompt {prompt_id}")


def download_image(info: dict, out_path: Path) -> None:
    query = urllib.parse.urlencode(
        {"filename": info["filename"], "subfolder": info.get("subfolder", ""), "type": info.get("type", "output")}
    )
    with urllib.request.urlopen(COMFY_URL + "/view?" + query, timeout=60) as response:
        out_path.write_bytes(response.read())


def normalize_to_frame(path: Path) -> None:
    from PIL import Image

    image = Image.open(path).convert("RGB")
    if image.size != (FRAME_WIDTH, FRAME_HEIGHT):
        canvas = Image.new("RGB", (FRAME_WIDTH, FRAME_HEIGHT), (255, 255, 255))
        scale = min(FRAME_WIDTH / image.width, FRAME_HEIGHT / image.height, 1.0)
        fitted = image.resize((round(image.width * scale), round(image.height * scale)))
        canvas.paste(fitted, ((FRAME_WIDTH - fitted.width) // 2, (FRAME_HEIGHT - fitted.height) // 2))
        canvas.save(path)


def write_contact(frame_paths: list[Path]) -> Path:
    from PIL import Image, ImageDraw

    contact = Image.new("RGB", (FRAME_WIDTH * len(frame_paths), FRAME_HEIGHT), (255, 255, 255))
    draw = ImageDraw.Draw(contact)
    for index, path in enumerate(frame_paths):
        image = Image.open(path).convert("RGB")
        if image.size != (FRAME_WIDTH, FRAME_HEIGHT):
            image = image.resize((FRAME_WIDTH, FRAME_HEIGHT))
        left = index * FRAME_WIDTH
        contact.paste(image, (left, 0))
        draw.rectangle((left, 0, left + FRAME_WIDTH - 1, FRAME_HEIGHT - 1), outline=(210, 210, 210), width=2)
        draw.text((left + 10, 10), f"frame {index}", fill=(60, 60, 60))
    out_path = OUT_ROOT / "wolf_attack_comfyui_contact.png"
    contact.save(out_path)
    return out_path


def main() -> None:
    if not SOURCE.exists():
        raise FileNotFoundError(SOURCE)
    COMFY_INPUT.mkdir(parents=True, exist_ok=True)
    OUT_ROOT.mkdir(parents=True, exist_ok=True)
    FRAMES_DIR.mkdir(parents=True, exist_ok=True)
    shutil.copy2(SOURCE, INPUT_PATH)
    wait_for_server()

    workflow_dir = OUT_ROOT / "workflows"
    workflow_dir.mkdir(parents=True, exist_ok=True)
    frame_paths: list[Path] = []
    for index in range(FRAME_COUNT):
        out_path = FRAMES_DIR / f"wolf_attack_{index:02}.png"
        raw_path = FRAMES_DIR / f"wolf_attack_{index:02}_raw.png"
        if out_path.exists():
            frame_paths.append(out_path)
            print(f"frame {index}: reuse {out_path}")
            continue
        if raw_path.exists():
            shutil.copy2(raw_path, out_path)
            normalize_to_frame(out_path)
            frame_paths.append(out_path)
            print(f"frame {index}: normalized existing raw {out_path}")
            continue
        workflow = workflow_for_frame(index)
        (workflow_dir / f"wolf_attack_frame_{index:02}_api_workflow.json").write_text(
            json.dumps(workflow, ensure_ascii=False, indent=2),
            encoding="utf-8",
        )
        images = submit_and_wait(workflow)
        download_image(images[0], out_path)
        normalize_to_frame(out_path)
        frame_paths.append(out_path)
        print(f"frame {index}: {out_path}")

    contact_path = write_contact(frame_paths)
    manifest = {
        "id": "wolf",
        "state": "attack",
        "sourceReference": "originals/wolf.png",
        "generator": "comfyui",
        "workflow": "Z-Image Turbo + zimage_flat_color_v2.1, TextEncodeZImageOmni text-only identity prompt sample",
        "usesReferenceImage": USE_REFERENCE_IMAGE,
        "frameSize": [FRAME_WIDTH, FRAME_HEIGHT],
        "comfyGenerationSize": [GEN_WIDTH, GEN_HEIGHT],
        "frameCount": FRAME_COUNT,
        "motionType": "wolf_blade_pounce",
        "motionConcept": "wolf scout crouches, pounces, slashes with the blue blade, and lands in recovery",
        "identityPreserved": False,
        "approvalStatus": "sample_text_only_needs_visual_review",
        "contactSheet": contact_path.relative_to(ROOT).as_posix(),
        "frames": [path.relative_to(ROOT).as_posix() for path in frame_paths],
        "negativePrompt": NEGATIVE,
        "framePrompts": [BASE_PROMPT + prompt for prompt in FRAME_PROMPTS],
    }
    manifest_path = OUT_ROOT / "wolf_attack_comfyui_sample_manifest.json"
    manifest_path.write_text(json.dumps(manifest, ensure_ascii=False, indent=2), encoding="utf-8")
    print(f"contact: {contact_path}")
    print(f"manifest: {manifest_path}")


if __name__ == "__main__":
    main()
