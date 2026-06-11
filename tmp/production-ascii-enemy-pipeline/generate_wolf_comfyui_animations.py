from __future__ import annotations

import json
import shutil
import time
import urllib.error
import urllib.parse
import urllib.request
from pathlib import Path


ROOT = Path(__file__).resolve().parent
COMFY_ROOT = Path(r"C:\Unity\ComfyUI")
COMFY_INPUT = COMFY_ROOT / "input"
COMFY_URL = "http://127.0.0.1:8188"

ENEMY_ID = "wolf"
SOURCE = ROOT / "originals" / f"{ENEMY_ID}.png"
INPUT_NAME = f"match3_{ENEMY_ID}_reference.png"
INPUT_PATH = COMFY_INPUT / INPUT_NAME
OUT_BASE = ROOT / "comfyui_animation_sources" / ENEMY_ID

FRAME_WIDTH = 768
FRAME_HEIGHT = 512
GEN_WIDTH = 512
GEN_HEIGHT = 512
LOW_MEMORY_GEN_WIDTH = 384
LOW_MEMORY_GEN_HEIGHT = 384
FRAME_COUNT = 4
FREE_MEMORY_AFTER_FRAME = False

# The local TextEncodeZImageOmni reference-image path has previously stalled or
# exhausted RAM on this machine. Keep production attempts text-only until that is
# revalidated, but preserve the original source path in each manifest.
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
    "Use the original wolf enemy art as the strict identity target. Preserve the same chibi wolf scout character: "
    "huge dark wolf ears with pale inner fur, silver gray layered hair with curled forelock, golden yellow eyes, "
    "small confident mouth, black battle outfit with gold accents, short sword with blue blade in hand, fluffy gray tail, "
    "black boots and compact fantasy rogue silhouette. Produce one single full-body game animation frame on a plain white background. "
    "Square generation frame, character and sword fully inside the frame with generous padding; this frame will be placed onto a 768x512 landscape review frame after generation. "
    "Flat color, clean cel-shaded anime mobile game asset, crisp readable silhouette, limited palette, no scenery, no text. "
)

STATE_PROMPTS = {
    "idle": {
        "motionType": "wolf_alert_idle",
        "motionConcept": "wolf scout breathes, shifts balance, twitches ears, and sways tail while keeping her blade ready",
        "frames": [
            "Frame 0 of 4, neutral identity pose. She faces three-quarter front, sword held low to screen-left, tail curved behind to screen-right, ears alert, balanced stance. Keep very close to the original identity.",
            "Frame 1 of 4, subtle breathing. Her shoulders rise slightly, ears perk higher, tail lifts a little, sword hand relaxes without changing the silhouette too much.",
            "Frame 2 of 4, opposite idle motion. She shifts weight to the other foot, tail sways across behind her, hair and forelock bounce softly, eyes focused forward.",
            "Frame 3 of 4, return pose. She settles back toward ready stance, ears tilt asymmetrically, tail still moving, sword returns low and readable.",
        ],
    },
    "attack": {
        "motionType": "wolf_blade_pounce",
        "motionConcept": "wolf scout crouches, pounces, slashes with the blue blade, and lands in recovery",
        "frames": [
            "Frame 0 of 4, readable neutral ready pose. The wolf scout faces three-quarter front, sword held low to screen-left, tail curved behind her to screen-right, ears alert, balanced stance. Keep very close to the original identity.",
            "Frame 1 of 4, strong anticipation. She crouches and twists her torso back, sword pulled farther behind her to screen-left, tail sweeps opposite for balance, ears tilt with focus, knees bent before a pounce. The pose must clearly prepare a slash.",
            "Frame 2 of 4, main action. She lunges diagonally across the frame with the blue sword slashing in a wide horizontal arc, hair and tail follow through, one foot lifted, small simple slash streak near the blade. This is the largest silhouette change.",
            "Frame 3 of 4, recovery. She lands low after the slash, sword extended down and slightly forward, tail settling behind, hair still moving, confident expression returning. Keep identity and outfit consistent.",
        ],
    },
    "death": {
        "motionType": "wolf_cute_defeat",
        "motionConcept": "wolf scout flinches, loses balance, drops into a sulky defeated sit, and ends with a cute retreat pose",
        "frames": [
            "Frame 0 of 4, just-hit readable pose. She is still standing in the original identity pose but startled, ears sharply up, tail puffed, sword lowered.",
            "Frame 1 of 4, defeat reaction. She stumbles backward with a surprised face, ears drooping unevenly, tail curling in, sword slipping lower but still visible.",
            "Frame 2 of 4, largest defeat pose. She drops into a small sitting or kneeling pout, tail wrapped partly around her, sword beside her, ears flattened, no gore and no grim death.",
            "Frame 3 of 4, final cute defeated pose. She sulks and turns slightly away as if retreating, tail trailing, ears low, small dust puff or simple motion mark allowed, body and sword fully in frame.",
        ],
    },
}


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
    for _ in range(120):
        try:
            request_json("/system_stats", timeout=5)
            return
        except (urllib.error.URLError, TimeoutError):
            time.sleep(1)
    raise RuntimeError("ComfyUI server is not responding")


def free_memory() -> None:
    try:
        request_json("/free", {"unload_models": False, "free_memory": True}, timeout=20)
    except Exception as exc:
        print(f"memory free skipped: {exc}")


def generation_sizes_for_frame(state: str, index: int) -> list[tuple[int, int]]:
    if state == "death" and index > 0:
        return [(LOW_MEMORY_GEN_WIDTH, LOW_MEMORY_GEN_HEIGHT)]
    return [(GEN_WIDTH, GEN_HEIGHT)]


def workflow_for_frame(state: str, index: int, gen_width: int, gen_height: int) -> dict:
    state_index = {"idle": 0, "attack": 1, "death": 2}[state]
    seed = 606120000 + state_index * 100 + index
    positive = BASE_PROMPT + STATE_PROMPTS[state]["frames"][index]
    workflow = {
        "1": {
            "class_type": "UNETLoader",
            "inputs": {"unet_name": "z_image_turbo_bf16.safetensors", "weight_dtype": "fp8_e4m3fn"},
        },
        "2": {
            "class_type": "ModelSamplingFlux",
            "inputs": {
                "model": ["1", 0],
                "max_shift": 1.15,
                "base_shift": 0.5,
                "width": gen_width,
                "height": gen_height,
            },
        },
        "3": {
            "class_type": "CLIPLoader",
            "inputs": {"clip_name": "qwen_3_4b.safetensors", "type": "qwen_image", "device": "default"},
        },
        "4": {"class_type": "VAELoader", "inputs": {"vae_name": "ae.safetensors"}},
        "6": {
            "class_type": "TextEncodeZImageOmni",
            "inputs": {"clip": ["11", 1], "prompt": positive, "auto_resize_images": True},
        },
        "7": {
            "class_type": "TextEncodeZImageOmni",
            "inputs": {"clip": ["11", 1], "prompt": NEGATIVE, "auto_resize_images": True},
        },
        "8": {"class_type": "EmptyLatentImage", "inputs": {"width": gen_width, "height": gen_height, "batch_size": 1}},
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
            "inputs": {"images": ["10", 0], "filename_prefix": f"match3_ascii_animation/{ENEMY_ID}_{state}_f{index:02}"},
        },
    }
    if USE_REFERENCE_IMAGE:
        workflow["5"] = {"class_type": "LoadImage", "inputs": {"image": INPUT_NAME}}
        workflow["6"]["inputs"]["vae"] = ["4", 0]
        workflow["6"]["inputs"]["image1"] = ["5", 0]
    return workflow


def submit_and_wait(workflow: dict) -> list[dict]:
    response = request_json("/prompt", {"prompt": workflow}, timeout=30)
    prompt_id = response["prompt_id"]
    print(f"prompt: {prompt_id}")
    for attempt in range(1800):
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
        if attempt % 30 == 0:
            print(f"waiting for {prompt_id}: {attempt}s")
        time.sleep(1)
    raise RuntimeError(f"Timed out waiting for prompt {prompt_id}")


def download_image(info: dict, out_path: Path) -> None:
    query = urllib.parse.urlencode(
        {"filename": info["filename"], "subfolder": info.get("subfolder", ""), "type": info.get("type", "output")}
    )
    with urllib.request.urlopen(COMFY_URL + "/view?" + query, timeout=60) as response:
        out_path.write_bytes(response.read())


def normalize_to_frame(raw_path: Path, out_path: Path) -> None:
    from PIL import Image

    image = Image.open(raw_path).convert("RGB")
    canvas = Image.new("RGB", (FRAME_WIDTH, FRAME_HEIGHT), (255, 255, 255))
    scale = min(FRAME_WIDTH / image.width, FRAME_HEIGHT / image.height, 1.0)
    fitted = image.resize((round(image.width * scale), round(image.height * scale)))
    canvas.paste(fitted, ((FRAME_WIDTH - fitted.width) // 2, (FRAME_HEIGHT - fitted.height) // 2))
    canvas.save(out_path)


def image_size(path: Path) -> tuple[int, int]:
    from PIL import Image

    with Image.open(path) as image:
        return image.size


def write_contact(state: str, frame_paths: list[Path]) -> Path:
    from PIL import Image, ImageDraw

    out_root = OUT_BASE / state
    contact = Image.new("RGB", (FRAME_WIDTH * len(frame_paths), FRAME_HEIGHT), (255, 255, 255))
    draw = ImageDraw.Draw(contact)
    for index, path in enumerate(frame_paths):
        image = Image.open(path).convert("RGB")
        if image.size != (FRAME_WIDTH, FRAME_HEIGHT):
            image = image.resize((FRAME_WIDTH, FRAME_HEIGHT))
        left = index * FRAME_WIDTH
        contact.paste(image, (left, 0))
        draw.rectangle((left, 0, left + FRAME_WIDTH - 1, FRAME_HEIGHT - 1), outline=(210, 210, 210), width=2)
        draw.text((left + 10, 10), f"{state} {index}", fill=(60, 60, 60))
    out_path = out_root / f"{ENEMY_ID}_{state}_comfyui_contact.png"
    contact.save(out_path)
    return out_path


def write_manifest(state: str, frame_paths: list[Path], contact_path: Path, blockers: list[str] | None = None) -> Path:
    out_root = OUT_BASE / state
    state_info = STATE_PROMPTS[state]
    per_frame_generation_size: dict[str, list[int]] = {}
    for path in frame_paths:
        raw_path = path.with_name(path.stem + "_raw.png")
        if raw_path.exists():
            per_frame_generation_size[path.name] = list(image_size(raw_path))
    manifest = {
        "id": ENEMY_ID,
        "state": state,
        "sourceReference": f"originals/{ENEMY_ID}.png",
        "generator": "comfyui",
        "workflow": "Z-Image Turbo + zimage_flat_color_v2.1, TextEncodeZImageOmni text-only identity prompt",
        "usesReferenceImage": USE_REFERENCE_IMAGE,
        "frameSize": [FRAME_WIDTH, FRAME_HEIGHT],
        "comfyGenerationSize": [GEN_WIDTH, GEN_HEIGHT] if state != "death" else None,
        "perFrameGenerationSize": per_frame_generation_size,
        "frameCountRequested": FRAME_COUNT,
        "frameCountGenerated": len(frame_paths),
        "motionType": state_info["motionType"],
        "motionConcept": state_info["motionConcept"],
        "identityPreserved": False,
        "approvalStatus": "comfyui_generated_needs_visual_review" if len(frame_paths) == FRAME_COUNT else "blocked_partial_sample_only",
        "blockers": blockers or [],
        "contactSheet": contact_path.relative_to(ROOT).as_posix() if contact_path.exists() else None,
        "frames": [path.relative_to(ROOT).as_posix() for path in frame_paths],
        "negativePrompt": NEGATIVE,
        "framePrompts": [BASE_PROMPT + prompt for prompt in state_info["frames"]],
    }
    manifest_path = out_root / f"{ENEMY_ID}_{state}_comfyui_manifest.json"
    manifest_path.write_text(json.dumps(manifest, ensure_ascii=False, indent=2), encoding="utf-8")
    return manifest_path


def generate_state(state: str) -> None:
    out_root = OUT_BASE / state
    frames_dir = out_root / "frames"
    workflow_dir = out_root / "workflows"
    out_root.mkdir(parents=True, exist_ok=True)
    frames_dir.mkdir(parents=True, exist_ok=True)
    workflow_dir.mkdir(parents=True, exist_ok=True)

    frame_paths: list[Path] = []
    blockers: list[str] = []
    for index in range(FRAME_COUNT):
        out_path = frames_dir / f"{ENEMY_ID}_{state}_{index:02}.png"
        raw_path = frames_dir / f"{ENEMY_ID}_{state}_{index:02}_raw.png"
        if out_path.exists():
            frame_paths.append(out_path)
            print(f"{state} frame {index}: reuse {out_path}")
            continue
        if raw_path.exists():
            normalize_to_frame(raw_path, out_path)
            frame_paths.append(out_path)
            print(f"{state} frame {index}: normalized existing raw {out_path}")
            continue

        frame_blockers: list[str] = []
        for gen_width, gen_height in generation_sizes_for_frame(state, index):
            workflow = workflow_for_frame(state, index, gen_width, gen_height)
            (workflow_dir / f"{ENEMY_ID}_{state}_frame_{index:02}_api_workflow.json").write_text(
                json.dumps(workflow, ensure_ascii=False, indent=2),
                encoding="utf-8",
            )
            try:
                images = submit_and_wait(workflow)
                download_image(images[0], raw_path)
                normalize_to_frame(raw_path, out_path)
                frame_paths.append(out_path)
                print(f"{state} frame {index}: {out_path}")
                break
            except Exception as exc:
                frame_blockers.append(f"{gen_width}x{gen_height}: {exc}")
                print(f"{state} frame {index} failed at {gen_width}x{gen_height}: {exc}")
                free_memory()
            finally:
                if FREE_MEMORY_AFTER_FRAME:
                    free_memory()
        if not out_path.exists():
            blockers.append(f"frame {index}: {' | '.join(frame_blockers)}")
            break

    contact_path = write_contact(state, frame_paths) if frame_paths else out_root / f"{ENEMY_ID}_{state}_comfyui_contact.png"
    manifest_path = write_manifest(state, frame_paths, contact_path, blockers)
    print(f"{state} contact: {contact_path}")
    print(f"{state} manifest: {manifest_path}")


def main() -> None:
    if not SOURCE.exists():
        raise FileNotFoundError(SOURCE)
    COMFY_INPUT.mkdir(parents=True, exist_ok=True)
    shutil.copy2(SOURCE, INPUT_PATH)
    wait_for_server()

    for state in ("idle", "attack", "death"):
        print(f"=== {ENEMY_ID} {state} ===")
        generate_state(state)


if __name__ == "__main__":
    main()
