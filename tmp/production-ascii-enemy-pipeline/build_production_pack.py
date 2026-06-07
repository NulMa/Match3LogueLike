from __future__ import annotations

import html
import json
import math
import shutil
import sys
import time
import urllib.request
import uuid
from dataclasses import dataclass
from pathlib import Path

from PIL import Image


SERVER = "127.0.0.1:8188"
ROOT = Path(__file__).resolve().parent
ORIGINALS_DIR = ROOT / "originals"
ASCII_DIR = ROOT / "ascii"
REVIEW_JSON = ROOT / "ascii_enemy_review_pack.json"
REVIEW_JS = ROOT / "ascii_enemy_review_pack.js"
REVIEW_HTML = ROOT / "review.html"
MANIFEST = ROOT / "manifest.json"
COMFY_OUTPUT = Path("C:/Unity/ComfyUI/output")

WIDTH = 200
HEIGHT = 100
RAMP = " .:-=+*#@"

UNET = "z_image_turbo_bf16.safetensors"
CLIP = "qwen_3_4b.safetensors"
VAE = "ae.safetensors"
LORA = "zimage_flat_color_v2.1.safetensors"
LORA_STRENGTH = 0.5

BASE_PROMPT = (
    "A subculture anime mobile RPG monster-girl enemy character design, one single demi-human girl, "
    "full body, centered composition, three-quarter front view, cute fantasy battle unit, "
    "chibi bishoujo proportions, oversized head, small compact body, clearly feminine anime face, "
    "visible stylized hair, large glossy eyes, soft cheeks, small mouth, playful confident expression. "
    "Humanoid girl base with monster traits added as design motifs, not a pure creature. "
    "Distinct species features such as horns, ears, tail, wings, unusual skin color, scales, fur accents, "
    "bone ornaments, plant ornaments, armor, robe, weapon, or magical accessory. "
    "Strong readable silhouette at small game size, unique role identity, simple animation-ready pose."
)

STYLE_PROMPT = (
    "Flat color, clean cel-shaded anime color blocks, subtle dark edge shapes, no heavy outlines, "
    "limited palette, vector-like mobile game asset, high contrast between face hair outfit and accessories, "
    "plain white background, no scenery, no text, no watermark."
)

NEGATIVE_PROMPT = (
    "pure monster, non-humanoid creature, animal-only mascot, mascot with no human girl features, "
    "male character, masculine body, beard, adult realistic woman, realistic proportions, photorealistic, "
    "bald head, skull head replacing face, empty white eyes, horror zombie, grotesque, scary, gore, blood, "
    "muscular brute body, oversized monster body, realistic armor, too much armor covering the face, "
    "helmet hiding hair, no visible hair, no feminine face, generic demon girl, duplicated design, "
    "same horns, same outfit, same pose, same color palette, overly similar to other characters, "
    "3d render, western comic style, heavy lineart, sketch, rough drawing, messy brush strokes, noisy texture, "
    "complex background, scenery, environment, extra characters, extra props, cropped body, close-up portrait, "
    "off-center composition, bad anatomy, broken limbs, extra arms, extra legs, missing hands, malformed hands, "
    "distorted face, asymmetrical eyes, overly sexualized outfit, revealing outfit, text, logo, watermark, "
    "signature, frame, border, low resolution, blurry, pixelated"
)


@dataclass(frozen=True)
class EnemySpec:
    enemy_id: str
    name: str
    korean_name: str
    act: str
    rank: str
    seed: int
    detail: str


ENEMIES: list[EnemySpec] = [
    EnemySpec("goblin", "Goblin", "고블린", "Act 1", "Normal", 606050101, "Design constraints: silhouette keywords: huge goblin ears, small curved dagger, ragged poncho; main color: leaf green; accent color: warm brown; role: rogue scout; weapon or prop: one small curved dagger only; monster traits: green skin, pointed ears, tiny fang; avoid: bow, horns, wolf ears, heavy armor. A young goblin-girl with visible moss bob hair, bright mischievous eyes, soft cheeks, and a low ready pose."),
    EnemySpec("goblin_archer", "Goblin Archer", "고블린 궁수", "Act 1", "Normal", 606050102, "Design constraints: silhouette keywords: large forest hood, short bow, side quiver; main color: olive; accent color: tan; role: archer skirmisher; weapon or prop: one short bow only; monster traits: pointed ears, green skin, tiny fang; avoid: dagger, wolf traits, heavy armor. A young goblin archer-girl with visible bangs under the hood, glossy eyes, and a diagonal bow pose."),
    EnemySpec("mushroom_monster", "Mushroom Monster", "버섯 몬스터", "Act 1", "Normal", 606050103, "Design constraints: silhouette keywords: mushroom beret cap, puff sleeves, spore satchel; main color: cream; accent color: red; role: spore caster; weapon or prop: one spore satchel only; monster traits: dotted mushroom cap hat, pale stem-toned skin, small spore charms; avoid: creature body, no human face, oversized mushroom body. A mushroom demi-human girl with visible short hair under the cap, glossy round eyes, soft cheeks, and a shy caster pose."),
    EnemySpec("wolf", "Wolf", "늑대", "Act 1", "Normal", 606050104, "Design constraints: silhouette keywords: wolf ears, short dagger, leather scout outfit; main color: silver gray; accent color: yellow; role: rogue beast scout; weapon or prop: one dagger only; monster traits: gray wolf ears, small tail, fur collar; avoid: commander cloak, twin claws, dark navy palette. A nimble wolf-girl with short silver hair, sharp but cute yellow eyes, and a fast side-step pose."),
    EnemySpec("treant", "Treant", "트리언트", "Act 1", "Normal", 606050105, "Design constraints: silhouette keywords: leaf dress, bark forearms, lime hair wreath; main color: lime green; accent color: bark brown; role: plant guardian; weapon or prop: one seed charm only; monster traits: bark forearms, leaf ornaments, root anklets; avoid: antlers, staff, mask, robe. A young dryad-girl with visible leafy hair, feminine face, rounded wooden glove shapes, and a protective stance."),
    EnemySpec("kobold", "Kobold", "코볼트", "Act 1", "Normal", 606050106, "Design constraints: silhouette keywords: scale hood, light spear, pointed tail; main color: rust red; accent color: bone beige; role: spear raider; weapon or prop: one light spear only; monster traits: small horns, scale cheek marks, thin tail; avoid: dragon wings, dragon knight armor, red-black demon palette. A tiny kobold-girl with visible reddish hair, glossy eyes, and a quick spear-forward pose."),
    EnemySpec("ogre", "Ogre", "오우거", "Act 1", "Elite", 606050107, "Design constraints: silhouette keywords: side ponytail, giant wooden club, patchwork skirt; main color: moss green; accent color: clay orange; role: bruiser; weapon or prop: one oversized wooden club only; monster traits: small tusks, green skin, sturdy arms; avoid: muscular brute body, pure ogre monster, bald head. A cheerful ogre-girl with visible side ponytail, soft cheeks, and a confident club-over-shoulder pose."),
    EnemySpec("wolf_pack_leader", "Wolf Pack Leader", "늑대 무리 대장", "Act 1", "Elite", 606050108, "Design constraints: silhouette keywords: commander cloak, twin claw gauntlets, dark wolf ears; main color: dark navy; accent color: silver; role: pack commander; weapon or prop: twin claw gauntlets only; monster traits: dark wolf ears, long tail, fur mantle; avoid: yellow scout palette, single dagger, simple leather outfit. A proud wolf leader-girl with long dark hair, glossy silver eyes, and an upright command pose."),
    EnemySpec("shaman", "Shaman", "샤먼", "Act 1", "Elite", 606050109, "Design constraints: silhouette keywords: large hood, lifted antler mask, crooked staff; main color: teal; accent color: cream; role: forest mage; weapon or prop: one crooked staff only; monster traits: bone charms, small lifted antler mask, green gem; avoid: full antlers, leaf mantle, bark limbs. A young shaman-girl with visible hair and face below the lifted mask, calm glossy eyes, and a ritual casting pose."),
    EnemySpec("forest_lord", "Forest Lord", "숲의 군주", "Act 1", "Boss", 606050110, "Design constraints: silhouette keywords: grand deer antlers, leaf mantle, root skirt; main color: emerald; accent color: deep brown; role: forest ruler; weapon or prop: one emerald orb only; monster traits: deer antlers, leaf mantle, root ornaments; avoid: hood, staff, teal shaman palette, bark-arm treant traits. A regal forest monarch-girl with visible flowing green hair, feminine face, and a calm ruler stance."),
    EnemySpec("lizardman", "Lizardman", "리자드맨", "Act 2", "Normal", 606050111, "Design constraints: silhouette keywords: crest fins, round shield, short spear; main color: olive; accent color: ember red; role: shield lancer; weapon or prop: short spear and round shield; monster traits: scale cheek marks, crest fins, thin tail; avoid: dragon wings, sorcerer robe, knight armor. A lizard demi-human girl with visible olive hair, alert glossy eyes, and a guarded spear stance."),
    EnemySpec("fire_bat", "Fire Bat", "화염 박쥐", "Act 2", "Normal", 606050112, "Design constraints: silhouette keywords: long flame ombre hair, small bat wings, ember dress; main color: dark brown; accent color: fiery crimson orange gold; role: fire imp trickster; weapon or prop: one tiny ember charm only; monster traits: small bat wings, little fangs, flame-colored hair; avoid: pure bat mascot, animal body, no human girl features. A tiny fire imp bat-girl with humanoid girl face and body, mischievous glossy ember eyes, and a cheerful airborne pose. Long anime hair, black at the crown and upper layers, fading into fiery crimson, orange, and golden yellow ombre tips, flame-like gradient hair ends, layered wavy hair, loose feathered strands, vivid fire-colored lower locks."),
    EnemySpec("lava_slime", "Lava Slime", "용암 슬라임", "Act 2", "Normal", 606050113, "Design constraints: silhouette keywords: jelly hair, molten skirt, bubble crown; main color: molten orange; accent color: black basalt; role: lava trickster; weapon or prop: one lava droplet charm only; monster traits: jelly hair tips, molten skirt, bubble ornaments; avoid: blob creature, no legs, pure slime body. A lava slime-girl with visible glossy face, soft cheeks, and a playful bouncing pose."),
    EnemySpec("drake", "Drake", "드레이크", "Act 2", "Normal", 606050114, "Design constraints: silhouette keywords: small wings, curved horns, bare tail; main color: black orange; accent color: ember; role: small winged dragon-girl; weapon or prop: one ember badge only; monster traits: dragon wings, curved horns, scale cheek marks; avoid: armor, spear, robe, crimson knight palette. A young drake-girl with visible short flame-tipped hair, glossy eyes, and a claw-ready pose."),
    EnemySpec("dragon_sorcerer", "Dragon Sorcerer", "용족 주술사", "Act 2", "Normal", 606050115, "Design constraints: silhouette keywords: long robe, short staff, magenta spell bead; main color: purple; accent color: magenta; role: dragon mage; weapon or prop: one short staff only; monster traits: tiny horns, scale hair clips, thin tail; avoid: spear, armor, red-orange knight palette, demon crown. A dragon sorcerer-girl with visible violet hair, feminine face, and a compact spellcasting pose."),
    EnemySpec("fire_golem", "Fire Golem", "화염 골렘", "Act 2", "Elite", 606050116, "Design constraints: silhouette keywords: basalt gauntlets, molten seams, heavy boots; main color: charcoal black; accent color: molten orange; role: guardian bruiser; weapon or prop: oversized stone gauntlets only; monster traits: stone gauntlets, molten seam markings, glowing eyes; avoid: pure rock body, no hair, giant monster proportions. A fire golem-girl with visible ember hair, soft anime face, and a heavy defensive pose."),
    EnemySpec("dragon_knight", "Dragon Knight", "드래곤 기사", "Act 2", "Elite", 606050117, "Design constraints: silhouette keywords: volcanic lance, scale armor, pointed tail; main color: crimson; accent color: orange; role: dragon knight; weapon or prop: one volcanic lance only; monster traits: scale armor, small horns, pointed tail; avoid: robe, staff, broad wings, demon crown, black-gold palette. A disciplined dragon knight-girl with visible red hair, clear feminine face, and a lance-forward stance."),
    EnemySpec("lava_dragon", "Lava Dragon", "용암 드래곤", "Act 2", "Boss", 606050118, "Design constraints: silhouette keywords: broad wings, horn crown, long tail; main color: obsidian black; accent color: molten gold; role: lava dragon ruler; weapon or prop: one molten chest sigil only; monster traits: dragon wings, horn crown, long tail; avoid: spear, knight armor, robe, generic demon girl. A regal lava dragon-girl with visible dark hair, glossy golden eyes, and a compact wing-spread ruler pose."),
    EnemySpec("skeleton", "Skeleton", "스켈레톤", "Act 3", "Normal", 606050119, "Design constraints: silhouette keywords: skull hair ornament, cyan shield, bone armor motifs; main color: bone white; accent color: cyan; role: bone knight; weapon or prop: small sword and round shield; monster traits: skull-shaped hair ornament, rib-bone chest motif, bone charms; avoid: skull head replacing face, empty white eyes, pure skeleton body. A timid bone-themed knight girl with pale skin, short white hair, glowing cyan eyes, and a loyal guarded pose."),
    EnemySpec("zombie", "Zombie", "좀비", "Act 3", "Normal", 606050120, "Design constraints: silhouette keywords: messy bob hair, bandaged arm, ragged dress; main color: pale green; accent color: mint; role: undead survivor; weapon or prop: one tiny bone charm only; monster traits: stitched cheek marks, bandages, pale green skin; avoid: gore, blank white eyes, pure corpse, horror zombie. A small undead nurse-like demi-human girl with tired glossy mint eyes, shy vacant smile, and a weak slouching pose."),
    EnemySpec("ghost", "Ghost", "유령", "Act 3", "Normal", 606050121, "Design constraints: silhouette keywords: floating hair wisps, translucent dress, tiny hands; main color: pale cyan; accent color: soft lavender; role: spirit drifter; weapon or prop: one spirit lantern only; monster traits: translucent dress, floating wisps, soft glow; avoid: sheet mascot, no human face, creature blob. A gentle ghost-girl with visible flowing hair, glossy eyes, and a light floating pose."),
    EnemySpec("wraith", "Wraith", "망령", "Act 3", "Normal", 606050122, "Design constraints: silhouette keywords: violet hood, claw sleeves, shield-drain orb; main color: violet black; accent color: pale blue; role: shield drainer; weapon or prop: one glowing orb only; monster traits: smoky lower hem, shadow sleeves, glowing eye makeup; avoid: ghost sheet, armor, bone motifs, pure shadow body. A wraith-girl with visible pale bangs, feminine face, and a narrow spell-draining pose."),
    EnemySpec("possessed_armor", "Possessed Armor", "빙의된 갑옷", "Act 3", "Normal", 606050123, "Design constraints: silhouette keywords: silver pauldron, floating gauntlet, mirror shield; main color: cold steel; accent color: blue glow; role: haunted defender; weapon or prop: one mirror shield only; monster traits: floating gauntlet, armor ornaments, blue spirit aura; avoid: empty armor suit, helmet hiding hair, no visible face. A possessed armor spirit-girl with visible blue hair and anime face framed by armor pieces, guarded behind a mirror shield."),
    EnemySpec("lich", "Lich", "리치", "Act 3", "Elite", 606050124, "Design constraints: silhouette keywords: jagged crown, bone staff, frost robe; main color: frost violet; accent color: bone white; role: undead queen mage; weapon or prop: one bone staff only; monster traits: skull hair ornament, bone accessories, decay charm; avoid: skull head replacing face, no hair, horror lich. A lich queen-girl with visible pale hair, glossy cold eyes, small mouth, and a composed spellcasting pose."),
    EnemySpec("dark_knight", "Dark Knight", "다크 나이트", "Act 3", "Elite", 606050125, "Design constraints: silhouette keywords: horned headpiece, heavy greatblade, icy cape; main color: black iron; accent color: icy blue; role: dark knight; weapon or prop: one heavy greatblade only; monster traits: horned headpiece, cold aura, shadow armor motifs; avoid: face hidden, no visible hair, demon red palette. A dark knight-girl with visible black hair under the headpiece, clear feminine face, and a grounded greatblade stance."),
    EnemySpec("demon_king", "Demon King", "마왕", "Act 3", "Boss", 606050126, "Design constraints: silhouette keywords: ember crown, royal cape, sigil shield; main color: red black; accent color: gold; role: demon royalty; weapon or prop: one sigil shield only; monster traits: red-black horns, small demon tail, claw ornaments; avoid: generic demon girl, dragon wings, lance, robe, purple mage palette. A demon queen boss with visible dark red hair, glossy confident eyes, and a compact monarch battle stance."),
]


def ensure_dirs() -> None:
    ORIGINALS_DIR.mkdir(parents=True, exist_ok=True)
    ASCII_DIR.mkdir(parents=True, exist_ok=True)


def positive_prompt(enemy: EnemySpec) -> str:
    return f"{BASE_PROMPT} {enemy.detail} {STYLE_PROMPT}"


def post_prompt(prompt: dict) -> str:
    data = json.dumps({"prompt": prompt, "client_id": str(uuid.uuid4())}).encode("utf-8")
    req = urllib.request.Request(f"http://{SERVER}/prompt", data=data, headers={"Content-Type": "application/json"})
    with urllib.request.urlopen(req, timeout=30) as res:
        return json.loads(res.read().decode("utf-8"))["prompt_id"]


def get_json(path: str, timeout: int = 10) -> dict:
    with urllib.request.urlopen(f"http://{SERVER}/{path}", timeout=timeout) as res:
        return json.loads(res.read().decode("utf-8"))


def build_workflow(enemy: EnemySpec, use_lora: bool) -> dict:
    model_ref = ["2", 0]
    clip_ref = ["3", 0]
    prefix = f"match3_ascii_production/{enemy.enemy_id}"
    nodes = {
        "1": {"class_type": "UNETLoader", "inputs": {"unet_name": UNET, "weight_dtype": "fp8_e4m3fn"}},
        "2": {"class_type": "ModelSamplingFlux", "inputs": {"model": ["1", 0], "max_shift": 1.15, "base_shift": 0.5, "width": 512, "height": 512}},
        "3": {"class_type": "CLIPLoader", "inputs": {"clip_name": CLIP, "type": "qwen_image", "device": "default"}},
        "4": {"class_type": "VAELoader", "inputs": {"vae_name": VAE}},
        "5": {"class_type": "TextEncodeZImageOmni", "inputs": {"clip": clip_ref, "prompt": positive_prompt(enemy), "auto_resize_images": True}},
        "6": {"class_type": "TextEncodeZImageOmni", "inputs": {"clip": clip_ref, "prompt": NEGATIVE_PROMPT, "auto_resize_images": True}},
        "7": {"class_type": "EmptyLatentImage", "inputs": {"width": 512, "height": 512, "batch_size": 1}},
        "8": {
            "class_type": "KSampler",
            "inputs": {
                "model": model_ref,
                "seed": enemy.seed,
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
        "10": {"class_type": "SaveImage", "inputs": {"images": ["9", 0], "filename_prefix": prefix}},
    }
    if use_lora:
        nodes["11"] = {
            "class_type": "LoraLoader",
            "inputs": {
                "model": ["2", 0],
                "clip": ["3", 0],
                "lora_name": LORA,
                "strength_model": LORA_STRENGTH,
                "strength_clip": LORA_STRENGTH,
            },
        }
        model_ref[:] = ["11", 0]
        clip_ref[:] = ["11", 1]
    return nodes


def validate_object_info() -> bool:
    info = get_json("object_info", timeout=30)
    unets = info["UNETLoader"]["input"]["required"]["unet_name"][0]
    clips = info["CLIPLoader"]["input"]["required"]["clip_name"][0]
    vaes = info["VAELoader"]["input"]["required"]["vae_name"][0]
    loras = info["LoraLoader"]["input"]["required"]["lora_name"][0]
    missing = []
    if UNET not in unets:
        missing.append(UNET)
    if CLIP not in clips:
        missing.append(CLIP)
    if VAE not in vaes:
        missing.append(VAE)
    if missing:
        raise RuntimeError(f"Missing ComfyUI model files: {', '.join(missing)}")
    return LORA in loras


def wait_and_copy(prompt_id: str, enemy: EnemySpec) -> Path:
    for _ in range(900):
        time.sleep(2)
        item = get_json(f"history/{prompt_id}", timeout=15).get(prompt_id)
        if not item:
            continue
        status = item.get("status", {})
        if status.get("status_str") == "error":
            raise RuntimeError(json.dumps(status, indent=2))
        images = []
        for output in item.get("outputs", {}).values():
            images.extend(output.get("images", []))
        if not images:
            continue
        image = images[0]
        src = COMFY_OUTPUT / image.get("subfolder", "") / image["filename"]
        dst = ORIGINALS_DIR / f"{enemy.enemy_id}.png"
        shutil.copy2(src, dst)
        return dst
    raise TimeoutError(f"Timed out waiting for {enemy.enemy_id}: {prompt_id}")


def generate_originals(skip_ids: set[str] | None = None, only_ids: set[str] | None = None) -> None:
    skip_ids = skip_ids or set()
    only_ids = only_ids or set()
    use_lora = validate_object_info()
    for index, enemy in enumerate(ENEMIES, start=1):
        if only_ids and enemy.enemy_id not in only_ids:
            continue
        if enemy.enemy_id in skip_ids:
            print(f"[{index}/{len(ENEMIES)}] skipped {enemy.enemy_id}", flush=True)
            continue
        target = ORIGINALS_DIR / f"{enemy.enemy_id}.png"
        if target.exists():
            print(f"[{index}/{len(ENEMIES)}] exists {target}", flush=True)
            continue
        prompt_id = post_prompt(build_workflow(enemy, use_lora))
        print(f"[{index}/{len(ENEMIES)}] queued {enemy.enemy_id} {prompt_id}", flush=True)
        saved = wait_and_copy(prompt_id, enemy)
        print(f"[{index}/{len(ENEMIES)}] saved {saved}", flush=True)


def recover_comfy_outputs() -> None:
    output_dir = COMFY_OUTPUT / "match3_ascii_production"
    if not output_dir.exists():
        return
    for enemy in ENEMIES:
        target = ORIGINALS_DIR / f"{enemy.enemy_id}.png"
        if target.exists():
            continue
        matches = sorted(output_dir.glob(f"{enemy.enemy_id}_*.png"), key=lambda path: path.stat().st_mtime)
        if not matches:
            continue
        shutil.copy2(matches[-1], target)
        print(f"recovered {target}", flush=True)


def matrix_from_image(path: Path) -> tuple[list[str], list[str]]:
    image = Image.open(path).convert("RGBA")
    resized = image.resize((WIDTH, HEIGHT), Image.Resampling.LANCZOS)
    pixels = resized.load()
    char_rows: list[str] = []
    color_rows: list[str] = []
    for y in range(HEIGHT):
        chars: list[str] = []
        colors: list[str] = []
        for x in range(WIDTH):
            r, g, b, a = pixels[x, y]
            if a < 8:
                ch = " "
                r = g = b = 255
            else:
                luminance = 0.2126 * r + 0.7152 * g + 0.0722 * b
                saturation = max(r, g, b) - min(r, g, b)
                if luminance > 246 and saturation < 22:
                    ch = " "
                    r = g = b = 255
                else:
                    darkness = 1.0 - luminance / 255.0
                    contrast = min(1.0, max(0.0, darkness * 1.55))
                    ch = RAMP[int(round(contrast * (len(RAMP) - 1)))]
            chars.append(ch)
            colors.append(f"{r:02x}{g:02x}{b:02x}")
        char_rows.append("".join(chars))
        color_rows.append("".join(colors))
    return char_rows, color_rows


def decode_colors(row: str) -> list[str]:
    return [row[i : i + 6] for i in range(0, len(row), 6)]


def encode_colors(colors: list[str]) -> str:
    return "".join(colors)


def empty_matrix() -> tuple[list[list[str]], list[list[str]]]:
    return [[" "] * WIDTH for _ in range(HEIGHT)], [["ffffff"] * WIDTH for _ in range(HEIGHT)]


def shift_frame(chars: list[str], colors: list[str], dx: int = 0, dy: int = 0) -> tuple[list[str], list[str]]:
    out_chars, out_colors = empty_matrix()
    color_grid = [decode_colors(row) for row in colors]
    for y, row in enumerate(chars):
        ny = y + dy
        if ny < 0 or ny >= HEIGHT:
            continue
        for x, ch in enumerate(row):
            if ch == " ":
                continue
            nx = x + dx
            if 0 <= nx < WIDTH:
                out_chars[ny][nx] = ch
                out_colors[ny][nx] = color_grid[y][x]
    return ["".join(row) for row in out_chars], [encode_colors(row) for row in out_colors]


def tint_frame(chars: list[str], colors: list[str], tint: tuple[int, int, int], amount: float) -> tuple[list[str], list[str]]:
    out_colors: list[str] = []
    for y, row in enumerate(colors):
        decoded = decode_colors(row)
        next_row: list[str] = []
        for x, value in enumerate(decoded):
            if chars[y][x] == " ":
                next_row.append("ffffff")
                continue
            r = int(value[0:2], 16)
            g = int(value[2:4], 16)
            b = int(value[4:6], 16)
            nr = int(r * (1.0 - amount) + tint[0] * amount)
            ng = int(g * (1.0 - amount) + tint[1] * amount)
            nb = int(b * (1.0 - amount) + tint[2] * amount)
            next_row.append(f"{nr:02x}{ng:02x}{nb:02x}")
        out_colors.append(encode_colors(next_row))
    return chars, out_colors


def bounds(chars: list[str]) -> tuple[int, int, int, int]:
    xs: list[int] = []
    ys: list[int] = []
    for y, row in enumerate(chars):
        for x, ch in enumerate(row):
            if ch != " ":
                xs.append(x)
                ys.append(y)
    if not xs:
        return 0, WIDTH - 1, 0, HEIGHT - 1
    return min(xs), max(xs), min(ys), max(ys)


def overlay_slash(chars: list[str], colors: list[str], phase: int) -> tuple[list[str], list[str]]:
    out_chars = [list(row) for row in chars]
    out_colors = [decode_colors(row) for row in colors]
    min_x, max_x, min_y, max_y = bounds(chars)
    cx = (min_x + max_x) // 2 + 12 + phase * 6
    cy = (min_y + max_y) // 2 - 10 + phase * 3
    for i in range(30):
        x = cx + i
        y = cy + int(i * 0.55)
        if 0 <= x < WIDTH and 0 <= y < HEIGHT:
            out_chars[y][x] = "/" if phase % 2 == 0 else "*"
            out_colors[y][x] = "ffd36a"
    return ["".join(row) for row in out_chars], [encode_colors(row) for row in out_colors]


def dead_frame(chars: list[str], colors: list[str], phase: int) -> tuple[list[str], list[str]]:
    min_x, max_x, _min_y, max_y = bounds(chars)
    out_chars, out_colors = empty_matrix()
    color_grid = [decode_colors(row) for row in colors]
    collapse = 1 + phase * 2
    sink = 6 + phase * 7
    for y, row in enumerate(chars):
        for x, ch in enumerate(row):
            if ch == " ":
                continue
            rel = max(0, max_y - y)
            ny = max_y + sink - rel // collapse
            nx = x + int(math.sin((y + phase) * 0.13) * phase)
            if 0 <= nx < WIDTH and 0 <= ny < HEIGHT:
                out_chars[ny][nx] = "_" if phase >= 2 else ch
                source = color_grid[y][x]
                r = int(source[0:2], 16)
                g = int(source[2:4], 16)
                b = int(source[4:6], 16)
                gray = int((r + g + b) / 3)
                out_colors[ny][nx] = f"{gray:02x}{gray:02x}{gray:02x}"
    return ["".join(row) for row in out_chars], [encode_colors(row) for row in out_colors]


def animation_frames(base_chars: list[str], base_colors: list[str]) -> dict[str, list[dict]]:
    idle_1 = (base_chars, base_colors)
    idle_2 = shift_frame(base_chars, base_colors, dy=-1)
    hit_1 = tint_frame(*shift_frame(base_chars, base_colors, dx=-2), (255, 72, 72), 0.45)
    hit_2 = tint_frame(*shift_frame(base_chars, base_colors, dx=2), (255, 190, 190), 0.35)
    atk_1 = shift_frame(base_chars, base_colors, dx=3)
    atk_2 = overlay_slash(*shift_frame(base_chars, base_colors, dx=8), phase=0)
    atk_3 = overlay_slash(*shift_frame(base_chars, base_colors, dx=5), phase=1)
    dead_1 = tint_frame(base_chars, base_colors, (170, 170, 170), 0.4)
    dead_2 = dead_frame(base_chars, base_colors, 1)
    dead_3 = dead_frame(base_chars, base_colors, 2)
    grouped = {
        "idle": [idle_1, idle_2],
        "hit": [hit_1, hit_2],
        "attack": [atk_1, atk_2, atk_3],
        "dead": [dead_1, dead_2, dead_3],
    }
    result: dict[str, list[dict]] = {}
    for state, frames in grouped.items():
        result[state] = [{"chars": chars, "colors": colors} for chars, colors in frames]
    return result


def write_base_files(enemy: EnemySpec, chars: list[str], colors: list[str]) -> None:
    enemy_dir = ASCII_DIR / enemy.enemy_id
    enemy_dir.mkdir(parents=True, exist_ok=True)
    html_lines: list[str] = []
    ansi_lines: list[str] = []
    for y, row in enumerate(chars):
        decoded = decode_colors(colors[y])
        html_parts: list[str] = []
        ansi_parts: list[str] = []
        for x, ch in enumerate(row):
            color = decoded[x]
            escaped = "&nbsp;" if ch == " " else html.escape(ch)
            html_parts.append(f'<span style="color:#{color}">{escaped}</span>')
            r = int(color[0:2], 16)
            g = int(color[2:4], 16)
            b = int(color[4:6], 16)
            ansi_parts.append(f"\x1b[38;2;{r};{g};{b}m{ch}")
        html_lines.append("".join(html_parts))
        ansi_lines.append("".join(ansi_parts) + "\x1b[0m")

    (enemy_dir / f"{enemy.enemy_id}_color_200x100.html").write_text(
        "\n".join(
            [
                "<!doctype html>",
                '<html lang="en">',
                "<head>",
                '<meta charset="utf-8">',
                f"<title>{html.escape(enemy.name)} Color ASCII 200x100</title>",
                "<style>",
                "body{margin:0;padding:16px;background:#14161b;}",
                'pre{font-family:Consolas,"Courier New",monospace;font-size:7px;line-height:1;letter-spacing:0;white-space:pre;}',
                "</style>",
                "</head>",
                "<body>",
                "<pre>",
                *html_lines,
                "</pre>",
                "</body>",
                "</html>",
                "",
            ]
        ),
        encoding="utf-8",
    )
    (enemy_dir / f"{enemy.enemy_id}_color_200x100.ans").write_text("\n".join(ansi_lines) + "\n", encoding="utf-8")
    (enemy_dir / f"{enemy.enemy_id}_mono_200x100.txt").write_text("\n".join(chars) + "\n", encoding="utf-8")


def build_review_pack() -> dict:
    enemies = []
    for enemy in ENEMIES:
        image_path = ORIGINALS_DIR / f"{enemy.enemy_id}.png"
        chars, colors = matrix_from_image(image_path)
        write_base_files(enemy, chars, colors)
        enemies.append(
            {
                "id": enemy.enemy_id,
                "name": enemy.name,
                "koreanName": enemy.korean_name,
                "act": enemy.act,
                "rank": enemy.rank,
                "seed": enemy.seed,
                "prompt": positive_prompt(enemy),
                "negativePrompt": NEGATIVE_PROMPT,
                "originalImage": f"originals/{enemy.enemy_id}.png",
                "baseAscii": {
                    "html": f"ascii/{enemy.enemy_id}/{enemy.enemy_id}_color_200x100.html",
                    "ansi": f"ascii/{enemy.enemy_id}/{enemy.enemy_id}_color_200x100.ans",
                    "txt": f"ascii/{enemy.enemy_id}/{enemy.enemy_id}_mono_200x100.txt",
                },
                "animations": animation_frames(chars, colors),
            }
        )
    return {
        "generated": "2026-06-05",
        "sourceDocument": "documents/planning/comfyui-ascii-enemy-pipeline.md",
        "enemyDocument": "documents/planning/enemies.md",
        "canvas": {"columns": WIDTH, "rows": HEIGHT},
        "states": ["idle", "hit", "attack", "dead"],
        "framePolicy": "2-3 frames per state; every frame is exactly 200 columns by 100 rows.",
        "modelStack": {
            "base": "Z-Image-Turbo, Apache-2.0 official release",
            "unet": UNET,
            "textEncoder": CLIP,
            "vae": VAE,
            "styleLora": LORA,
            "styleLoraStrength": LORA_STRENGTH,
            "commercialUseConclusion": "Local pipeline uses Z-Image-Turbo Apache-2.0 and the Flat Color - Style Z-Image LoRA recorded as commercially usable in the pipeline document.",
        },
        "enemies": enemies,
    }


def write_review_html() -> None:
    REVIEW_HTML.write_text(
        """<!doctype html>
<html lang="ko">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>Match3 Production ASCII Enemy Review</title>
<style>
:root{color-scheme:dark;--bg:#121418;--panel:#1b2028;--panel2:#151922;--text:#eee7dc;--muted:#9aa4b2;--line:#343b46;--accent:#e6b45d;--danger:#d96a6a;}
*{box-sizing:border-box}
body{margin:0;background:var(--bg);color:var(--text);font-family:system-ui,-apple-system,Segoe UI,sans-serif}
.app{height:100vh;display:grid;grid-template-columns:280px 1fr}
aside{border-right:1px solid var(--line);background:var(--panel2);padding:14px;overflow:auto}
.count{margin:0 0 12px;color:var(--muted);font-size:13px}
.enemyBtn{width:100%;border:1px solid transparent;border-radius:6px;background:transparent;color:var(--text);text-align:left;padding:9px 10px;margin:0 0 6px;cursor:pointer}
.enemyBtn.active{border-color:var(--accent);background:#2c2518}
.enemyBtn span{display:block;font-size:14px}.enemyBtn small{color:var(--muted)}
main{min-width:0;padding:14px;overflow:auto}
.toolbar{display:flex;justify-content:space-between;align-items:center;gap:12px;margin-bottom:12px}
button,select{border:1px solid var(--line);border-radius:6px;background:var(--panel);color:var(--text);padding:8px 10px;cursor:pointer}
button.active{border-color:var(--accent);color:var(--accent)}
.title{display:flex;justify-content:space-between;gap:16px;align-items:flex-start;margin-bottom:12px}
h1{font-size:28px;line-height:1.1;margin:0;letter-spacing:0}.meta{color:var(--muted);font-size:13px}.seed{color:var(--accent)}
.grid{display:grid;grid-template-columns:minmax(260px,32%) minmax(0,1fr);gap:14px}
.refPane,.asciiPane,.promptPane{border:1px solid var(--line);border-radius:8px;background:var(--panel);padding:12px}
.refPane{display:flex;align-items:center;justify-content:center;min-height:420px;background:#f3f0e9}
.refPane img{max-width:100%;max-height:560px;object-fit:contain}
.stateTabs{display:flex;flex-wrap:wrap;gap:8px;margin-bottom:10px}
.frameBar{display:flex;justify-content:space-between;gap:8px;align-items:center;margin-bottom:10px;color:var(--muted)}
.asciiWrap{display:grid;grid-template-columns:1fr;gap:10px}
.asciiBox{overflow:auto;background:#0f1116;border:1px solid #252b35;border-radius:6px;padding:10px}
.asciiTitle{margin:0 0 6px;color:var(--muted);font-size:12px;text-transform:uppercase}
pre{margin:0;font-family:Consolas,"Courier New",monospace;font-size:6px;line-height:1;letter-spacing:0;white-space:pre}
.promptPane{margin-top:14px}.promptPane h2{font-size:15px;margin:0 0 8px}.promptPane p{margin:0;color:#d5dbe3;font-size:12px;line-height:1.45}
.links{display:flex;flex-wrap:wrap;gap:8px;margin-top:10px}.links a{color:var(--accent);font-size:12px;text-decoration:none}
@media(max-width:980px){.app{grid-template-columns:1fr}.grid{grid-template-columns:1fr}aside{max-height:190px;border-right:0;border-bottom:1px solid var(--line)}pre{font-size:5px}}
</style>
</head>
<body>
<div class="app">
<aside><p class="count" id="count"></p><div id="enemyList"></div></aside>
<main>
<div class="toolbar">
  <div><button id="prevEnemy">Prev Monster</button> <button id="nextEnemy">Next Monster</button></div>
  <div><button id="prevFrame">Prev Frame</button> <button id="nextFrame">Next Frame</button> <button id="play">Play</button></div>
</div>
<section class="title">
  <div><h1 id="name"></h1><div class="meta" id="meta"></div></div>
  <div class="meta">Seed <span class="seed" id="seed"></span></div>
</section>
<section class="grid">
  <div class="refPane"><img id="original" alt=""></div>
  <div class="asciiPane">
    <div class="stateTabs" id="stateTabs"></div>
    <div class="frameBar"><span id="frameLabel"></span><span>200 x 100 ASCII</span></div>
    <div class="asciiWrap">
      <div class="asciiBox"><p class="asciiTitle">Color ASCII</p><pre id="colorAscii"></pre></div>
      <div class="asciiBox"><p class="asciiTitle">Mono ASCII</p><pre id="monoAscii"></pre></div>
    </div>
  </div>
</section>
<section class="promptPane">
  <h2>Prompt</h2><p id="prompt"></p>
  <div class="links" id="links"></div>
</section>
</main>
</div>
<script src="ascii_enemy_review_pack.js"></script>
<script>
const pack=window.ASCII_ENEMY_PACK;
const states=pack.states;
let enemyIndex=0,stateIndex=0,frameIndex=0,playing=false,timer=null;
const list=document.getElementById('enemyList');
document.getElementById('count').textContent=`${pack.enemies.length} monsters`;
pack.enemies.forEach((enemy,i)=>{const b=document.createElement('button');b.className='enemyBtn';b.innerHTML=`<span>${enemy.koreanName} / ${enemy.name}</span><small>${enemy.act} / ${enemy.rank}</small>`;b.onclick=()=>showEnemy(i);list.appendChild(b);});
const stateTabs=document.getElementById('stateTabs');
states.forEach((state,i)=>{const b=document.createElement('button');b.textContent=state;b.onclick=()=>showState(i);stateTabs.appendChild(b);});
function colorText(frame){const frag=document.createDocumentFragment();for(let y=0;y<frame.chars.length;y++){const chars=frame.chars[y],colors=frame.colors[y];for(let x=0;x<chars.length;x++){const span=document.createElement('span');span.textContent=chars[x];span.style.color='#'+colors.slice(x*6,x*6+6);frag.appendChild(span);}if(y<frame.chars.length-1)frag.appendChild(document.createTextNode('\\n'));}return frag;}
function render(){const enemy=pack.enemies[enemyIndex],state=states[stateIndex],frames=enemy.animations[state],frame=frames[frameIndex%frames.length];document.getElementById('name').textContent=`${enemy.koreanName} / ${enemy.name}`;document.getElementById('meta').textContent=`${enemy.act} / ${enemy.rank} / ${enemy.id}`;document.getElementById('seed').textContent=enemy.seed;document.getElementById('original').src=enemy.originalImage;document.getElementById('original').alt=enemy.name;document.getElementById('prompt').textContent=enemy.prompt;document.getElementById('frameLabel').textContent=`${state} frame ${frameIndex+1} / ${frames.length}`;document.querySelectorAll('.enemyBtn').forEach((b,i)=>b.classList.toggle('active',i===enemyIndex));document.querySelectorAll('#stateTabs button').forEach((b,i)=>b.classList.toggle('active',i===stateIndex));const color=document.getElementById('colorAscii');color.textContent='';color.appendChild(colorText(frame));document.getElementById('monoAscii').textContent=frame.chars.join('\\n');document.getElementById('links').innerHTML=`<a href="${enemy.baseAscii.html}">color HTML</a><a href="${enemy.baseAscii.ansi}">ANSI</a><a href="${enemy.baseAscii.txt}">mono TXT</a>`;}
function showEnemy(i){enemyIndex=(i+pack.enemies.length)%pack.enemies.length;frameIndex=0;render();document.querySelectorAll('.enemyBtn')[enemyIndex].scrollIntoView({block:'nearest'});}
function showState(i){stateIndex=i;frameIndex=0;render();}
function nextFrame(){const enemy=pack.enemies[enemyIndex],frames=enemy.animations[states[stateIndex]];frameIndex=(frameIndex+1)%frames.length;render();}
function prevFrame(){const enemy=pack.enemies[enemyIndex],frames=enemy.animations[states[stateIndex]];frameIndex=(frameIndex-1+frames.length)%frames.length;render();}
function setPlaying(value){playing=value;document.getElementById('play').textContent=playing?'Pause':'Play';}
document.getElementById('prevEnemy').onclick=()=>showEnemy(enemyIndex-1);
document.getElementById('nextEnemy').onclick=()=>showEnemy(enemyIndex+1);
document.getElementById('prevFrame').onclick=prevFrame;
document.getElementById('nextFrame').onclick=nextFrame;
document.getElementById('play').onclick=()=>setPlaying(!playing);
document.addEventListener('keydown',e=>{if(e.key==='ArrowLeft')showEnemy(enemyIndex-1);if(e.key==='ArrowRight')showEnemy(enemyIndex+1);if(e.key===' ')setPlaying(!playing);});
timer=setInterval(()=>{if(playing)nextFrame();},280);
render();
</script>
</body>
</html>
""",
        encoding="utf-8",
    )


def build_ascii_and_review() -> None:
    pack = build_review_pack()
    REVIEW_JSON.write_text(json.dumps(pack, ensure_ascii=False), encoding="utf-8")
    REVIEW_JS.write_text("window.ASCII_ENEMY_PACK = " + json.dumps(pack, ensure_ascii=False) + ";\n", encoding="utf-8")
    write_review_html()
    manifest = {
        "reviewHtml": str(REVIEW_HTML.relative_to(ROOT)),
        "reviewData": str(REVIEW_JSON.relative_to(ROOT)),
        "enemyCount": len(ENEMIES),
        "outputs": {
            "originals": str(ORIGINALS_DIR.relative_to(ROOT)),
            "ascii": str(ASCII_DIR.relative_to(ROOT)),
        },
        "notes": [
            "Every base color HTML, ANSI, and mono TXT file is 200x100.",
            "Animation frames are stored in ascii_enemy_review_pack.json/js and shown by review.html.",
            "All prompts explicitly specify female-form enemies.",
        ],
    }
    MANIFEST.write_text(json.dumps(manifest, ensure_ascii=False, indent=2), encoding="utf-8")


def verify_outputs() -> None:
    pack = json.loads(REVIEW_JSON.read_text(encoding="utf-8"))
    if len(pack["enemies"]) != len(ENEMIES):
        raise AssertionError("Enemy count mismatch")
    for enemy in pack["enemies"]:
        original = ROOT / enemy["originalImage"]
        if not original.exists():
            raise AssertionError(f"Missing original {original}")
        for key, rel in enemy["baseAscii"].items():
            path = ROOT / rel
            if not path.exists():
                raise AssertionError(f"Missing {key} file {path}")
        txt = (ROOT / enemy["baseAscii"]["txt"]).read_text(encoding="utf-8").splitlines()
        if len(txt) != HEIGHT or any(len(line) != WIDTH for line in txt):
            raise AssertionError(f"TXT dimensions failed for {enemy['id']}")
        for state, frames in enemy["animations"].items():
            if not 2 <= len(frames) <= 6:
                raise AssertionError(f"Frame count failed for {enemy['id']} {state}")
            for frame in frames:
                if len(frame["chars"]) != HEIGHT or len(frame["colors"]) != HEIGHT:
                    raise AssertionError(f"Frame row count failed for {enemy['id']} {state}")
                if any(len(row) != WIDTH for row in frame["chars"]):
                    raise AssertionError(f"Frame char width failed for {enemy['id']} {state}")
                if any(len(row) != WIDTH * 6 for row in frame["colors"]):
                    raise AssertionError(f"Frame color width failed for {enemy['id']} {state}")
    print(f"verified {len(pack['enemies'])} enemies")


def main() -> None:
    ensure_dirs()
    args = set(sys.argv[1:])
    skip_ids = {
        arg.split("=", 1)[1]
        for arg in sys.argv[1:]
        if arg.startswith("--skip-id=") and arg.split("=", 1)[1]
    }
    only_ids = {
        arg.split("=", 1)[1]
        for arg in sys.argv[1:]
        if arg.startswith("--only-id=") and arg.split("=", 1)[1]
    }
    recover_comfy_outputs()
    if "--skip-generate" not in args:
        generate_originals(skip_ids, only_ids)
    if "--images-only" in args:
        count = len(list(ORIGINALS_DIR.glob("*.png")))
        print(f"image generation complete: {count}/{len(ENEMIES)} originals", flush=True)
        return
    build_ascii_and_review()
    verify_outputs()
    print(REVIEW_HTML)


if __name__ == "__main__":
    main()
