from __future__ import annotations

import json
import shutil
import time
import urllib.request
import uuid
from dataclasses import dataclass
from pathlib import Path


SERVER = "127.0.0.1:8188"
ROOT = Path(__file__).resolve().parent
OLD_DIR = ROOT / "originals" / "Old"
BACKUP_ROOT = ROOT / "originals" / "Old_regen_backups"
COMFY_OUTPUT = Path("C:/Unity/ComfyUI/output/match3_old_regen")
MANIFEST = OLD_DIR / "humanized_regen_manifest.json"

UNET = "z_image_turbo_bf16.safetensors"
CLIP = "qwen_3_4b.safetensors"
VAE = "ae.safetensors"
LORA = "zimage_flat_color_v2.1.safetensors"
LORA_STRENGTH = 0.52

BASE_PROMPT = (
    "A polished flat-color anime mobile RPG enemy sprite, one single adult human female character, "
    "full body, centered composition, three-quarter front view, cute chibi bishoujo proportions, "
    "oversized head, compact body, clearly human female face and body, expressive eyes, soft cheeks, "
    "modest fantasy outfit, readable silhouette for a small match-3 roguelike battle unit. "
    "Monster identity must be expressed through costume, mask, texture, hair, wings, tail, armor motifs, "
    "or magical materials, not through a pure creature body. Strong personality in the facial expression. "
    "Species skin colors should be softened into low-saturation bright human skin tints, never harsh neon skin. "
    "Undead, ghost, wraith, and spirit characters may have pale translucent skin, but their feminine human face remains clear. "
    "Simple animation-ready pose, plain white background, no scenery, no text, no watermark. "
    "Flat color, clean cel-shaded color blocks, subtle dark edge shapes, no heavy lineart, limited but appealing palette."
)

NEGATIVE_PROMPT = (
    "pure monster, animal-only mascot, creature body, no human face, skull head replacing face, empty skull face, "
    "male, masculine body, beard, old man, photorealistic, realistic human proportions, 3d render, western comic style, "
    "neon green skin, saturated blue skin, harsh zombie green skin, corpse-green skin, monster face, "
    "heavy lineart, sketch, rough drawing, messy brush strokes, noisy texture, complex background, scenery, extra characters, "
    "extra props, cropped body, close-up portrait, off-center composition, bad anatomy, broken limbs, extra arms, extra legs, "
    "missing hands, malformed hands, distorted face, asymmetrical eyes, gore, blood, horror corpse, overly sexualized outfit, "
    "revealing outfit, text, logo, watermark, signature, frame, border, low resolution, blurry, pixelated"
)


@dataclass(frozen=True)
class SpriteSpec:
    enemy_id: str
    seed: int
    detail: str


SPECS: list[SpriteSpec] = [
    SpriteSpec(
        "goblin_archer",
        606060102,
        "A nimble young human goblin-archer girl with warm pale skin and a very subtle low-saturation olive tint, huge pointed ear accessories, moss-brown short hair, alert narrowed amber eyes, and a focused scout expression. Olive hooded archer outfit, short bow, small side quiver, tan leather accents, light diagonal aiming pose. Personality: wary, quick, and practical.",
    ),
    SpriteSpec(
        "mushroom_monster",
        606060103,
        "A dreamy human mushroom girl caster with pale cream skin, a soft red mushroom beret cap, puff sleeves, and a spore satchel. Blank faraway eyes, slightly parted mouth, sleepy vacant expression, shy posture. Monster identity is mushroom fashion and spore motifs only, not a fungus body.",
    ),
    SpriteSpec(
        "treant",
        606060105,
        "A calm human dryad guardian woman with leafy lime hair, bark-textured sleeve gloves, leaf dress, root anklet motifs, and warm brown accents. Gentle protective smile, patient motherly eyes, hands raised in a guarding pose. Keep her face clearly human.",
    ),
    SpriteSpec(
        "kobold",
        606060106,
        "A tiny human kobold raider girl with rust-red hair, scale-pattern hood, tiny horn hair ornaments, thin pointed tail accessory, bone-beige accents, and a light short spear. Bright defiant eyes, one tiny fang, scrappy confident grin, quick forward stance.",
    ),
    SpriteSpec(
        "ogre",
        606060107,
        "A sturdy northern warrior woman with ogre motifs, broad but cute chibi build, pale warm skin with only faint moss-tinted face paint, small tusk-like tooth, thick side ponytail, fur-trimmed patchwork skirt, and a large wooden club resting low. Personality: shy gap-moe, embarrassed smile, blushing cheeks, bashful eyes despite a powerful stance. Make her more like a stocky northern shieldmaiden than a brute monster.",
    ),
    SpriteSpec(
        "shaman",
        606060109,
        "A serene human forest shaman woman with teal hood, lifted small antler mask worn as a headpiece, bone charms, green gem, and one crooked staff. Calm half-lidded eyes, quiet ritual expression, compact casting pose. Face remains visible and feminine.",
    ),
    SpriteSpec(
        "forest_lord",
        606060110,
        "A regal human forest queen with grand deer antler crown, emerald hair, leaf mantle, root skirt motifs, and one small emerald orb. Elegant confident smile, composed ruler eyes, graceful standing pose. Human monarch first, forest monster traits as costume only.",
    ),
    SpriteSpec(
        "lizardman",
        606060111,
        "A disciplined human lizard lancer woman with pale human skin and faint low-saturation olive cheek shading, olive hair, scale cheek markings, crest-fin hair ornaments, thin tail accessory, short spear, and round shield. Alert glossy eyes, careful guarded expression, defensive stance. Avoid reptile face.",
    ),
    SpriteSpec(
        "fire_bat",
        606060112,
        "A feminine human fire-bat girl with long flame-orange hair, small black bat wings, simple ember dress, tiny fangs, and a fire-bat tail. Mischievous bright ember eyes, playful open smile, airborne chibi pose. No extra ornaments or floating props.",
    ),
    SpriteSpec(
        "lava_slime",
        606060113,
        "A human-shaped slime girl trickster with pale peach-orange translucent jelly skin, translucent orange hair, molten skirt shape, glossy semi-transparent body texture, and black basalt accent bands. Playful bouncing pose, curious wide eyes, soft silly smile. Human silhouette must remain clear, but material looks like transparent slime instead of saturated orange monster skin.",
    ),
    SpriteSpec(
        "drake",
        606060114,
        "A young human drake girl with short flame-tipped hair, small dragon wing accessories, curved horn hair ornaments, scale cheek marks, and a small claw-ready pose. Excited competitive grin, sharp glossy eyes, black-orange palette. Avoid armor clutter.",
    ),
    SpriteSpec(
        "dragon_sorcerer",
        606060115,
        "A clever human dragon sorceress with violet hair, tiny horn ornaments, scale hair clips, thin tail accessory, long purple robe, short staff, and magenta spell bead. Amused knowing smile, bright calculating eyes, compact spellcasting pose.",
    ),
    SpriteSpec(
        "fire_golem",
        606060116,
        "A human fire-forged guardian woman with ember hair, charcoal outfit, basalt gauntlet gloves, molten seam markings, and heavy boots. Stoic protective expression, steady glowing eyes, defensive planted stance. Make golem traits wearable armor textures, not a rock body.",
    ),
    SpriteSpec(
        "dragon_knight",
        606060117,
        "A disciplined human dragon knight woman with red hair, small horn ornaments, scale armor motifs, pointed tail accessory, and one volcanic lance. Serious focused eyes, restrained warrior expression, lance-forward stance. Crimson and orange palette, face visible.",
    ),
    SpriteSpec(
        "lava_dragon",
        606060118,
        "A regal human lava dragon queen with dark flowing hair, broad wing mantle, horn crown, long tail accessory, and a molten gold chest sigil. Confident queenly smile, golden commanding eyes, compact wing-spread ruler pose. Avoid pure dragon body.",
    ),
    SpriteSpec(
        "skeleton",
        606060119,
        "A human female bone knight with a normal feminine anime face, white hair, glowing cyan eyes, and a skull-pattern tactical half-mask like a ghost soldier mask covering only the lower face. Bone armor motifs, small sword and round shield. Serious loyal expression. Do not replace the head with a skull.",
    ),
    SpriteSpec(
        "zombie",
        606060120,
        "A human undead survivor girl with very pale human skin and only a faint low-saturation mint undertone, messy bob hair, stitched cheek marks, bandaged arm, ragged dress, and mint accents. Tired glossy mint eyes, weak vacant smile, timid slouching pose. Cute melancholy mood, no gore, no harsh green corpse skin.",
    ),
    SpriteSpec(
        "ghost",
        606060121,
        "A gentle human ghost girl with very pale semi-transparent human skin, subtle blue-cyan translucent shading, translucent pale cyan dress, floating hair wisps, soft glow, and one small spirit lantern. Kind sad eyes, faint shy smile, light floating pose. Human face and body remain clear; ghost traits are transparent skin, soft edges, and wisps, not saturated blue skin.",
    ),
    SpriteSpec(
        "wraith",
        606060122,
        "A narrow human wraith woman with very pale semi-transparent human skin, slight lavender-gray undertone, pale bangs, violet hood, shadow sleeve motifs, smoky lower hem, and one glowing drain orb. Cold distant eyes, quiet intimidating expression, narrow spell-draining pose. Avoid faceless shadow body; make the skin ghostly translucent but still human.",
    ),
    SpriteSpec(
        "possessed_armor",
        606060123,
        "A human haunted armor spirit girl with visible blue hair and feminine face, cold steel pauldron, floating gauntlet motif, mirror shield, and blue spirit aura. Guarded anxious eyes, tense defensive expression. Armor surrounds her but never hides her face.",
    ),
    SpriteSpec(
        "lich",
        606060124,
        "A human lich queen mage with pale hair, jagged bone crown, frost violet robe, bone staff, and tiny skull ornament. Elegant icy eyes, composed faint smile, queenly spellcasting pose. Keep a human face, no skull head.",
    ),
    SpriteSpec(
        "dark_knight",
        606060125,
        "A human dark knight woman with visible black hair, horned headpiece, black iron armor motifs, icy cape, and heavy greatblade. Stern lonely eyes, restrained stoic expression, grounded stance. Face visible under the headpiece.",
    ),
    SpriteSpec(
        "demon_king",
        606060126,
        "A human demon queen boss with dark red hair, red-black horn ornaments, royal cape, small demon tail accessory, and one sigil shield. Confident mischievous smile, glossy commanding eyes, compact monarch battle stance. Regal rather than monstrous.",
    ),
]


def post_prompt(prompt: dict) -> str:
    data = json.dumps({"prompt": prompt, "client_id": str(uuid.uuid4())}).encode("utf-8")
    req = urllib.request.Request(f"http://{SERVER}/prompt", data=data, headers={"Content-Type": "application/json"})
    with urllib.request.urlopen(req, timeout=30) as res:
        return json.loads(res.read().decode("utf-8"))["prompt_id"]


def get_json(path: str, timeout: int = 30) -> dict:
    with urllib.request.urlopen(f"http://{SERVER}/{path}", timeout=timeout) as res:
        return json.loads(res.read().decode("utf-8"))


def workflow(spec: SpriteSpec) -> dict:
    positive = f"{BASE_PROMPT} {spec.detail}"
    return {
        "1": {"class_type": "UNETLoader", "inputs": {"unet_name": UNET, "weight_dtype": "fp8_e4m3fn"}},
        "2": {"class_type": "ModelSamplingFlux", "inputs": {"model": ["1", 0], "max_shift": 1.15, "base_shift": 0.5, "width": 512, "height": 512}},
        "3": {"class_type": "CLIPLoader", "inputs": {"clip_name": CLIP, "type": "qwen_image", "device": "default"}},
        "4": {"class_type": "VAELoader", "inputs": {"vae_name": VAE}},
        "11": {"class_type": "LoraLoader", "inputs": {"model": ["2", 0], "clip": ["3", 0], "lora_name": LORA, "strength_model": LORA_STRENGTH, "strength_clip": LORA_STRENGTH}},
        "5": {"class_type": "TextEncodeZImageOmni", "inputs": {"clip": ["11", 1], "prompt": positive, "auto_resize_images": True}},
        "6": {"class_type": "TextEncodeZImageOmni", "inputs": {"clip": ["11", 1], "prompt": NEGATIVE_PROMPT, "auto_resize_images": True}},
        "7": {"class_type": "EmptyLatentImage", "inputs": {"width": 512, "height": 512, "batch_size": 1}},
        "8": {
            "class_type": "KSampler",
            "inputs": {
                "model": ["11", 0],
                "seed": spec.seed,
                "steps": 9,
                "cfg": 1.0,
                "sampler_name": "euler",
                "scheduler": "simple",
                "positive": ["5", 0],
                "negative": ["6", 0],
                "latent_image": ["7", 0],
                "denoise": 1.0,
            },
        },
        "9": {"class_type": "VAEDecode", "inputs": {"samples": ["8", 0], "vae": ["4", 0]}},
        "10": {"class_type": "SaveImage", "inputs": {"images": ["9", 0], "filename_prefix": f"match3_old_regen/{spec.enemy_id}_humanized"}},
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
        if time.time() - start > 420:
            raise TimeoutError(prompt_id)
        time.sleep(1.5)


def validate_object_info() -> None:
    info = get_json("object_info", timeout=60)
    missing: list[str] = []
    if UNET not in info["UNETLoader"]["input"]["required"]["unet_name"][0]:
        missing.append(UNET)
    if CLIP not in info["CLIPLoader"]["input"]["required"]["clip_name"][0]:
        missing.append(CLIP)
    if VAE not in info["VAELoader"]["input"]["required"]["vae_name"][0]:
        missing.append(VAE)
    if LORA not in info["LoraLoader"]["input"]["required"]["lora_name"][0]:
        missing.append(LORA)
    if missing:
        raise RuntimeError("Missing ComfyUI models: " + ", ".join(missing))


def backup_existing() -> Path:
    timestamp = time.strftime("%Y%m%d_%H%M%S")
    backup_dir = BACKUP_ROOT / timestamp
    backup_dir.mkdir(parents=True, exist_ok=False)
    for spec in SPECS:
        source = OLD_DIR / f"{spec.enemy_id}.png"
        if source.exists():
            shutil.copy2(source, backup_dir / source.name)
    return backup_dir


def main() -> None:
    validate_object_info()
    backup_dir = backup_existing()
    results: list[dict] = []
    for index, spec in enumerate(SPECS, start=1):
        print(f"[{index}/{len(SPECS)}] queue {spec.enemy_id}", flush=True)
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
        results.append(
            {
                "enemyId": spec.enemy_id,
                "seed": spec.seed,
                "prompt": spec.detail,
                "source": str(source),
                "target": str(target),
            }
        )
    MANIFEST.write_text(
        json.dumps(
            {
                "generatedAt": time.strftime("%Y-%m-%d %H:%M:%S"),
                "backupDir": str(backup_dir),
                "preservedDir": str(OLD_DIR / "keep"),
                "modelStack": {
                    "unet": UNET,
                    "clip": CLIP,
                    "vae": VAE,
                    "lora": LORA,
                    "loraStrength": LORA_STRENGTH,
                    "steps": 9,
                    "cfg": 1.0,
                    "sampler": "euler",
                    "scheduler": "simple",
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
