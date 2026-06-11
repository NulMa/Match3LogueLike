from __future__ import annotations

import argparse
import json
from dataclasses import dataclass
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageEnhance

from build_idle_animation_sources import (
    CANVAS_HEIGHT,
    CANVAS_WIDTH,
    FRAME_COUNT,
    OUT_ROOT,
    ROOT,
    enemy_id_from_path,
    extract_subject,
    fit_subject,
    region_mask,
    scaled_about_bottom,
    source_paths,
    with_opacity,
    write_contact,
)


@dataclass(frozen=True)
class ClipSpec:
    state: str
    motion_type: str
    concept: str
    parts: tuple[str, ...]
    body_x: tuple[int, int, int, int]
    body_y: tuple[int, int, int, int]
    layer_x: tuple[int, int, int, int]
    layer_y: tuple[int, int, int, int]
    scale_x: tuple[float, float, float, float]
    scale_y: tuple[float, float, float, float]
    rotation: tuple[float, float, float, float]
    opacity: tuple[float, float, float, float]
    overlay: str


@dataclass(frozen=True)
class Profile:
    motion_type: str
    concept: str
    parts: tuple[str, ...]
    overlay: str
    body_x: tuple[int, int, int, int]
    body_y: tuple[int, int, int, int]
    layer_x: tuple[int, int, int, int]
    layer_y: tuple[int, int, int, int]
    rotation: tuple[float, float, float, float]
    opacity: tuple[float, float, float, float] = (1.0, 1.0, 1.0, 1.0)
    scale_x: tuple[float, float, float, float] = (1.0, 1.0, 1.0, 1.0)
    scale_y: tuple[float, float, float, float] = (1.0, 1.0, 1.0, 1.0)


@dataclass(frozen=True)
class Pose:
    body_x: tuple[int, int, int, int]
    body_y: tuple[int, int, int, int]
    layer_x: tuple[int, int, int, int]
    layer_y: tuple[int, int, int, int]
    rotation: tuple[float, float, float, float]
    scale_x: tuple[float, float, float, float] = (1.0, 1.0, 1.0, 1.0)
    scale_y: tuple[float, float, float, float] = (1.0, 1.0, 1.0, 1.0)
    opacity: tuple[float, float, float, float] = (1.0, 1.0, 1.0, 1.0)


SLASH_ATTACK = Pose((0, -42, 76, 12), (0, -12, -22, 4), (0, -58, 96, 18), (0, -16, -26, 4), (0, -18, 24, 4))
THRUST_ATTACK = Pose((0, -34, 92, 14), (0, -6, -12, 2), (0, -46, 116, 18), (0, -8, -16, 2), (0, -10, 12, 2))
CAST_ATTACK = Pose((0, -18, 42, 6), (0, -26, -18, -4), (0, -26, 56, 10), (0, -34, -24, -6), (0, -8, 10, 2))
FLY_ATTACK = Pose((0, -64, 116, 26), (0, -44, -20, 8), (0, -82, 142, 32), (0, -54, -26, 8), (0, -22, 24, 6))
SLAM_ATTACK = Pose((0, -18, 32, 2), (0, -64, 38, 10), (0, -24, 40, 4), (0, -72, 44, 10), (0, -10, 8, 0))
BREATH_ATTACK = Pose((0, -28, 56, 8), (0, -10, -8, 2), (0, -40, 72, 12), (0, -14, -12, 2), (0, -12, 14, 2))
BOUNCE_ATTACK = Pose((0, -12, 36, 4), (0, -58, -6, 2), (0, -16, 46, 6), (0, -64, -8, 2), (0, -4, 6, 0))
ROOT_ATTACK = Pose((0, -6, 14, 0), (0, 4, -3, 0), (0, -12, 28, 0), (0, 2, -6, 0), (0, -4, 6, 0))
GRAB_ATTACK = Pose((0, -28, 70, 12), (0, 14, -6, 4), (0, -38, 88, 16), (0, 14, -8, 4), (0, -16, 18, 3))

RUNAWAY_DEFEAT = Pose((0, -54, -136, -220), (0, -34, -8, 8), (0, -70, -156, -240), (0, -40, -10, 8), (0, -18, 18, -10), opacity=(1.0, 1.0, 0.82, 0.56))
FLYAWAY_DEFEAT = Pose((0, -74, -166, -252), (0, -58, -106, -146), (0, -92, -188, -276), (0, -70, -118, -158), (0, -24, -32, -22), opacity=(1.0, 0.95, 0.68, 0.36))
VANISH_DEFEAT = Pose((0, -10, 8, 0), (0, -36, -86, -140), (0, -14, 12, 0), (0, -44, -96, -154), (0, -8, 10, 0), opacity=(0.88, 0.62, 0.34, 0.14))
TANTRUM_DEFEAT = Pose((0, 18, -18, 6), (0, -46, 18, -18), (0, 24, -24, 8), (0, -52, 22, -20), (0, 18, -18, 5))
SIT_DEFEAT = Pose((0, -8, -18, -12), (0, 18, 50, 42), (0, -12, -24, -16), (0, 20, 56, 46), (0, -8, -30, -18))
FIZZLE_DEFEAT = Pose((0, -10, -22, -16), (0, 12, 34, 24), (0, -14, -28, -20), (0, 16, 40, 28), (0, -6, -18, -10), opacity=(1.0, 0.9, 0.62, 0.76))
CRY_DEFEAT = Pose((0, -18, 16, -10), (0, -20, 20, 10), (0, -24, 22, -12), (0, -24, 24, 12), (0, -14, 14, -8))
DIZZY_DEFEAT = Pose((0, -34, 34, -22), (0, 10, -8, 14), (0, -42, 42, -28), (0, 12, -10, 16), (0, -28, 28, -18))
SLIME_PUDDLE_DEFEAT = Pose((0, -4, 4, 0), (0, 16, 44, 36), (0, -6, 6, 0), (0, 20, 50, 40), (0, 0, 0, 0), scale_x=(1.0, 1.08, 1.34, 1.22), scale_y=(1.0, 0.92, 0.58, 0.68), opacity=(1.0, 0.96, 0.9, 0.95))


def attack_pose(overlay: str) -> Pose:
    if overlay in {"dark_cleave", "pounce_slash", "command_slash", "knife_jab", "axe_chop", "bone_swipe"}:
        return SLASH_ATTACK
    if overlay in {"spear_flame", "spear_thrust", "arrow_shot"}:
        return THRUST_ATTACK
    if overlay in {"hex_burst", "orb_cast", "cold_bolt", "ritual_pulse", "spirit_burst", "haunt_wave", "wisp_lash"}:
        return CAST_ATTACK
    if overlay == "swoop_trail":
        return FLY_ATTACK
    if overlay in {"ground_slam", "hammer_slam"}:
        return SLAM_ATTACK
    if overlay in {"ember_puff", "lava_breath"}:
        return BREATH_ATTACK
    if overlay in {"slime_splash", "spore_puff"}:
        return BOUNCE_ATTACK
    if overlay in {"vine_sweep", "root_slap"}:
        return ROOT_ATTACK
    if overlay == "clumsy_grab":
        return GRAB_ATTACK
    return THRUST_ATTACK


def defeat_pose(overlay: str) -> Pose:
    if overlay == "runaway":
        return RUNAWAY_DEFEAT
    if overlay == "flyaway":
        return FLYAWAY_DEFEAT
    if overlay in {"vanish_cry", "vanish_sulk", "spirit_pop"}:
        return VANISH_DEFEAT
    if overlay in {"tantrum", "lava_tantrum"}:
        return TANTRUM_DEFEAT
    if overlay in {"kneel_sulk", "sad_sit"}:
        return SIT_DEFEAT
    if overlay in {"magic_fizzle", "ritual_fumble", "ember_fizzle"}:
        return FIZZLE_DEFEAT
    if overlay in {"cry_flutter", "leaf_cry", "spore_cry", "cry"}:
        return CRY_DEFEAT
    if overlay == "slime_puddle":
        return SLIME_PUDDLE_DEFEAT
    if overlay in {"bone_rattle", "dizzy"}:
        return DIZZY_DEFEAT
    return CRY_DEFEAT


def pose_for(state: str, profile: Profile) -> Pose:
    if state == "attack":
        return attack_pose(profile.overlay)
    return defeat_pose(profile.overlay)


ATTACK_PROFILES: dict[str, Profile] = {
    "dark_knight": Profile(
        "greatsword_shadow_cleave",
        "dark knight plants the armor, then cuts with a dark crescent tied to the held blade",
        ("held_blade", "cloak", "shadow_crescent"),
        "dark_cleave",
        (0, -16, 30, 4),
        (0, 4, -5, 1),
        (0, -22, 36, 8),
        (0, 2, -6, 1),
        (0, -3, 3, 0),
    ),
    "demon_king": Profile(
        "royal_hex_burst",
        "demon king barely moves, raising a small royal hex and pressure burst",
        ("hands", "robe", "hex_burst"),
        "hex_burst",
        (0, 0, 8, 0),
        (0, -4, -7, -2),
        (0, 0, 10, 0),
        (0, -6, -9, -3),
        (0, 0, 0, 0),
    ),
    "dragon_knight": Profile(
        "spear_flame_thrust",
        "dragon knight steps into a spear thrust with a short flame tongue",
        ("spear", "tail", "flame_tip"),
        "spear_flame",
        (0, -12, 34, 6),
        (0, 2, -4, 1),
        (0, -18, 42, 8),
        (0, 0, -5, 0),
        (0, -2, 2, 0),
    ),
    "dragon_sorcerer": Profile(
        "staff_orb_cast",
        "dragon sorcerer lifts the staff orb and releases a compact magic pulse",
        ("staff", "orb", "wings", "tail"),
        "orb_cast",
        (0, -4, 12, 2),
        (0, -5, -8, -2),
        (0, -8, 16, 4),
        (0, -8, -11, -3),
        (0, -1, 1, 0),
    ),
    "drake": Profile(
        "ember_wing_dive",
        "drake beats its wings forward and spits a small ember puff",
        ("wings", "ember_breath", "tail"),
        "ember_puff",
        (0, -10, 24, 2),
        (0, -9, -2, 3),
        (0, -18, 34, 4),
        (0, -12, -4, 3),
        (0, -5, 5, 0),
    ),
    "fire_bat": Profile(
        "bat_swoop",
        "fire bat swoops through with wing trails and no weapon overlay",
        ("wings", "hair", "swoop_trail"),
        "swoop_trail",
        (0, -24, 38, 8),
        (0, -15, -3, 4),
        (0, -34, 48, 10),
        (0, -18, -5, 3),
        (0, -8, 8, 0),
    ),
    "fire_golem": Profile(
        "lava_ground_slam",
        "fire golem raises heavy fists and slams the ground with lava cracks",
        ("gauntlets", "lava_cracks", "embers"),
        "ground_slam",
        (0, -4, 8, 0),
        (0, -10, 14, 4),
        (0, -4, 8, 0),
        (0, -12, 16, 4),
        (0, 0, 0, 0),
    ),
    "forest_lord": Profile(
        "vine_sweep",
        "forest lord sweeps leafy magic forward with antler and vine motion",
        ("antlers", "leaves", "vines"),
        "vine_sweep",
        (0, -8, 18, 2),
        (0, -3, -5, 0),
        (0, -14, 26, 4),
        (0, -6, -8, 0),
        (0, -2, 2, 0),
    ),
    "ghost": Profile(
        "haunt_wave",
        "ghost surges forward as a pale haunting wave instead of striking",
        ("body", "wisp_tail", "haunt_wave"),
        "haunt_wave",
        (0, -8, 20, 2),
        (0, -10, -4, 4),
        (0, -12, 24, 3),
        (0, -12, -5, 4),
        (0, -2, 2, 0),
        opacity=(0.88, 1.0, 0.92, 0.96),
    ),
    "goblin": Profile(
        "knife_jab",
        "goblin darts in with the small knife and a short yellow jab flash",
        ("knife", "ears", "hair"),
        "knife_jab",
        (0, -18, 34, 4),
        (0, 3, -5, 1),
        (0, -22, 40, 6),
        (0, 2, -6, 0),
        (0, -4, 4, 0),
    ),
    "goblin_archer": Profile(
        "bow_arrow_release",
        "goblin archer draws, releases, and leaves a tiny arrow streak",
        ("bow", "arrow", "hair"),
        "arrow_shot",
        (0, -8, 6, 0),
        (0, 1, -2, 0),
        (0, -10, 8, 0),
        (0, 1, -2, 0),
        (0, -1, 1, 0),
    ),
    "kobold": Profile(
        "axe_hop_chop",
        "kobold hops forward with the axe hand and a small chop spark",
        ("axe", "hood", "tail"),
        "axe_chop",
        (0, -12, 28, 4),
        (0, -8, -2, 1),
        (0, -16, 34, 5),
        (0, -10, -3, 1),
        (0, -5, 5, 0),
    ),
    "lava_dragon": Profile(
        "lava_breath",
        "lava dragon anchors down and breathes a short cone of lava embers",
        ("wings", "tail", "lava_breath"),
        "lava_breath",
        (0, -8, 14, 2),
        (0, 2, -4, 1),
        (0, -14, 18, 4),
        (0, 0, -6, 1),
        (0, -2, 2, 0),
    ),
    "lava_slime": Profile(
        "lava_splash",
        "lava slime pops upward and splashes small molten droplets",
        ("body", "lava_droplets", "glow"),
        "slime_splash",
        (0, 0, 6, 0),
        (0, -18, 6, 2),
        (0, 0, 8, 0),
        (0, -20, 8, 2),
        (0, 0, 0, 0),
        scale_x=(1.0, 0.94, 1.05, 1.0),
        scale_y=(1.0, 1.05, 0.96, 1.0),
    ),
    "lich": Profile(
        "cold_staff_bolt",
        "lich points the staff and fires a cold angular bolt",
        ("staff", "robe", "cold_bolt"),
        "cold_bolt",
        (0, -4, 12, 0),
        (0, -4, -8, -2),
        (0, -8, 16, 0),
        (0, -7, -10, -2),
        (0, -1, 1, 0),
    ),
    "lizardman": Profile(
        "shield_spear_thrust",
        "lizardman braces the shield and pushes a spear thrust forward",
        ("shield", "spear", "tail"),
        "spear_thrust",
        (0, -10, 30, 5),
        (0, 2, -4, 1),
        (0, -14, 36, 6),
        (0, 2, -5, 1),
        (0, -2, 2, 0),
    ),
    "mushroom_monster": Profile(
        "spore_puff",
        "mushroom monster bobs its cap and exhales a spore cloud",
        ("cap", "spores", "eyes"),
        "spore_puff",
        (0, -2, 6, 0),
        (0, -6, -2, 1),
        (0, -4, 8, 0),
        (0, -9, -3, 1),
        (0, -1, 1, 0),
    ),
    "ogre": Profile(
        "hammer_slam",
        "ogre winds up the heavy hammer and slams with dust and impact rings",
        ("hammer", "arms", "dust_ring"),
        "hammer_slam",
        (0, -10, 20, 2),
        (0, -12, 16, 4),
        (0, -14, 24, 2),
        (0, -14, 18, 4),
        (0, -4, 4, 0),
    ),
    "possessed_armor": Profile(
        "spirit_shield_burst",
        "possessed armor snaps the shield forward and releases a blue spirit burst",
        ("shield", "spirit_glow", "hair"),
        "spirit_burst",
        (0, -8, 18, 2),
        (0, -5, -6, -1),
        (0, -12, 24, 3),
        (0, -7, -8, -1),
        (0, -2, 2, 0),
        opacity=(0.94, 1.0, 0.97, 1.0),
    ),
    "shaman": Profile(
        "ritual_totem_cast",
        "shaman shakes the headdress and staff to cast a ritual pulse",
        ("headdress", "staff", "ritual_marks"),
        "ritual_pulse",
        (0, -4, 8, 0),
        (0, -4, -8, -2),
        (0, -8, 12, 0),
        (0, -8, -12, -2),
        (0, -3, 3, 0),
    ),
    "skeleton": Profile(
        "bone_sword_rattle",
        "skeleton rattles forward with shield up and a bony sword swipe",
        ("shield", "sword", "bones"),
        "bone_swipe",
        (0, -14, 28, 4),
        (0, 3, -5, 1),
        (0, -18, 34, 6),
        (0, 3, -6, 1),
        (0, -6, 6, 0),
    ),
    "treant": Profile(
        "root_branch_slap",
        "treant stays rooted and whips a branch and roots forward",
        ("branches", "roots", "leaves"),
        "root_slap",
        (0, -4, 8, 0),
        (0, 2, -2, 0),
        (0, -8, 12, 0),
        (0, 1, -3, 0),
        (0, -1, 1, 0),
    ),
    "wolf": Profile(
        "wolf_blade_pounce",
        "wolf scout pounces with the existing blade and tail follow-through",
        ("held_blade", "tail", "ears"),
        "pounce_slash",
        (0, -20, 36, 6),
        (0, -8, -4, 2),
        (0, -28, 46, 8),
        (0, -10, -5, 2),
        (0, -7, 7, 0),
    ),
    "wolf_pack_leader": Profile(
        "leader_command_slash",
        "pack leader gives a commanding blade slash with stronger arc emphasis",
        ("held_blade", "tail", "command_arc"),
        "command_slash",
        (0, -16, 32, 4),
        (0, -5, -5, 1),
        (0, -22, 40, 6),
        (0, -7, -6, 1),
        (0, -4, 4, 0),
    ),
    "wraith": Profile(
        "wraith_wisp_lash",
        "wraith lashes out with a crescent of its own cloak and wisps",
        ("cloak", "hood", "wisp_lash"),
        "wisp_lash",
        (0, -8, 20, 2),
        (0, -10, -4, 4),
        (0, -12, 24, 3),
        (0, -12, -5, 4),
        (0, -3, 3, 0),
        opacity=(0.9, 1.0, 0.94, 0.98),
    ),
    "zombie": Profile(
        "clumsy_grab",
        "zombie stumbles forward and reaches with a clumsy grab",
        ("arms", "hair", "torn_clothes"),
        "clumsy_grab",
        (0, -10, 24, 4),
        (0, 8, -2, 3),
        (0, -14, 30, 5),
        (0, 8, -4, 2),
        (0, -5, 5, 0),
    ),
}


DEFEAT_PROFILES: dict[str, Profile] = {
    "dark_knight": Profile("kneel_sulk", "dark knight drops to one knee with a gloomy mark", ("armor", "cloak", "sad_mark"), "kneel_sulk", (0, -3, -6, -4), (0, 8, 18, 14), (0, -6, -10, -8), (0, 9, 20, 16), (0, -1, -4, -2), opacity=(1.0, 0.98, 0.96, 0.98)),
    "demon_king": Profile("royal_tantrum", "demon king refuses defeat with a tiny angry royal tantrum", ("robe", "hair", "anger_marks"), "tantrum", (0, 4, -4, 0), (0, -4, 4, -2), (0, 6, -6, 0), (0, -6, 6, -2), (0, 4, -4, 1)),
    "dragon_knight": Profile("proud_frustration", "dragon knight stomps in frustration but stays upright", ("spear", "tail", "anger_marks"), "tantrum", (0, 5, -5, 0), (0, -4, 5, -1), (0, 7, -7, 0), (0, -6, 7, -1), (0, 3, -3, 1)),
    "dragon_sorcerer": Profile("magic_fizzle_sulk", "dragon sorcerer sulks as the staff magic fizzles out", ("staff", "orb", "fizzle"), "magic_fizzle", (0, -2, -5, -3), (0, 4, 10, 8), (0, -4, -8, -5), (0, 6, 12, 9), (0, -1, -3, -1), opacity=(1.0, 0.97, 0.92, 0.96)),
    "drake": Profile("tiny_cry_flutter", "drake flutters lower and cries with little ember tears", ("wings", "tears", "embers"), "cry_flutter", (0, -6, 6, -3), (0, -4, 8, 5), (0, -10, 10, -5), (0, -6, 10, 6), (0, -3, 3, -1), opacity=(1.0, 0.98, 0.96, 0.98)),
    "fire_bat": Profile("panicked_flyaway", "fire bat squeaks, leaves a sweat drop, and flies away", ("wings", "sweat", "speed_lines"), "flyaway", (0, -26, -58, -86), (0, -14, -22, -18), (0, -34, -68, -96), (0, -18, -25, -20), (0, -8, -12, -8), opacity=(1.0, 1.0, 0.96, 0.86)),
    "fire_golem": Profile("ember_fizzle_sulk", "fire golem's embers fizzle as it sits into a pout", ("gauntlets", "embers", "fizzle"), "ember_fizzle", (0, -2, -4, -2), (0, 10, 18, 14), (0, -4, -6, -4), (0, 12, 20, 16), (0, 0, -2, 0), opacity=(1.0, 0.98, 0.92, 0.96)),
    "forest_lord": Profile("leafy_cry", "forest lord droops leaves and cries softly", ("antlers", "leaves", "tears"), "leaf_cry", (0, -3, 4, -2), (0, 4, 10, 7), (0, -6, 7, -4), (0, 6, 12, 8), (0, -2, 2, -1)),
    "ghost": Profile("ghost_vanish_cry", "ghost sobs and fades upward into wisps", ("body", "tears", "wisps"), "vanish_cry", (0, -4, 4, 0), (0, -10, -22, -34), (0, -6, 6, 0), (0, -12, -25, -38), (0, -2, 2, 0), opacity=(0.9, 0.72, 0.50, 0.32)),
    "goblin": Profile("comic_runaway", "goblin panics and runs away with dust and sweat", ("knife", "sweat", "dust"), "runaway", (0, -20, -52, -82), (0, -8, 6, 0), (0, -26, -60, -90), (0, -10, 8, 0), (0, -5, 6, -2), opacity=(1.0, 1.0, 0.96, 0.88)),
    "goblin_archer": Profile("archer_retreat", "goblin archer backs away while clutching the bow", ("bow", "sweat", "dust"), "runaway", (0, -18, -48, -76), (0, -6, 6, 1), (0, -22, -56, -84), (0, -8, 8, 1), (0, -4, 5, -1), opacity=(1.0, 1.0, 0.96, 0.9)),
    "kobold": Profile("kobold_scurry", "kobold squeaks and scurries backward", ("axe", "tail", "dust"), "runaway", (0, -22, -54, -82), (0, -8, 6, 0), (0, -28, -62, -90), (0, -10, 8, 0), (0, -6, 6, -2), opacity=(1.0, 1.0, 0.96, 0.9)),
    "lava_dragon": Profile("proud_lava_tantrum", "lava dragon huffs angrily as lava sparks fizzle", ("wings", "tail", "anger_marks"), "lava_tantrum", (0, 4, -4, 0), (0, -3, 5, -1), (0, 8, -8, 0), (0, -5, 8, -1), (0, 3, -3, 1)),
    "lava_slime": Profile("slime_cry_puddle", "lava slime melts into a harmless crying puddle", ("body", "tears", "tiny_puddle"), "slime_puddle", (0, -2, 2, 0), (0, 6, 14, 10), (0, -3, 3, 0), (0, 8, 16, 12), (0, 0, 0, 0), scale_x=(1.0, 1.02, 1.12, 1.08), scale_y=(1.0, 0.98, 0.86, 0.9), opacity=(1.0, 0.98, 0.95, 0.98)),
    "lich": Profile("lich_spell_fizzle", "lich's staff magic fizzles and the robe droops in embarrassment", ("staff", "robe", "fizzle"), "magic_fizzle", (0, -3, -6, -4), (0, 5, 12, 9), (0, -5, -10, -6), (0, 7, 14, 10), (0, -1, -4, -2), opacity=(1.0, 0.96, 0.88, 0.94)),
    "lizardman": Profile("shield_angry_stomp", "lizardman stomps behind the shield in frustration", ("shield", "spear", "anger_marks"), "tantrum", (0, 4, -4, 0), (0, -3, 5, -1), (0, 6, -6, 0), (0, -5, 7, -1), (0, 3, -3, 1)),
    "mushroom_monster": Profile("mushroom_tear_spores", "mushroom monster cries and sheds sad spores", ("cap", "tears", "spores"), "spore_cry", (0, -2, 3, -1), (0, 4, 10, 7), (0, -3, 5, -2), (0, 6, 12, 8), (0, -1, 1, 0)),
    "ogre": Profile("ogre_sad_sit", "ogre lowers the hammer and sits into a gloomy pout", ("hammer", "arms", "sad_cloud"), "sad_sit", (0, -4, -8, -5), (0, 8, 18, 14), (0, -6, -12, -8), (0, 10, 20, 16), (0, -1, -4, -2)),
    "possessed_armor": Profile("spirit_popout_sulk", "possessed armor dims as the spirit pops out and sulks", ("shield", "spirit", "dim_glow"), "spirit_pop", (0, -2, -4, -2), (0, 5, 12, 9), (0, -4, -8, -4), (0, 7, 14, 10), (0, -1, -3, -1), opacity=(1.0, 0.92, 0.78, 0.86)),
    "shaman": Profile("shaman_ritual_fumble", "shaman fumbles the ritual and cries under the headdress", ("headdress", "staff", "tears"), "ritual_fumble", (0, -4, 4, -2), (0, -2, 8, 4), (0, -6, 6, -3), (0, -4, 10, 5), (0, -3, 3, -1)),
    "skeleton": Profile("bone_rattle_sulk", "skeleton rattles apart slightly, then holds itself together sadly", ("shield", "sword", "bone_rattle"), "bone_rattle", (0, -6, 6, -2), (0, 4, 10, 6), (0, -9, 9, -3), (0, 5, 12, 7), (0, -5, 5, -1)),
    "treant": Profile("treant_leaf_weep", "treant droops branches and shakes off sad leaves", ("branches", "leaves", "tears"), "leaf_cry", (0, -2, 2, 0), (0, 4, 10, 7), (0, -4, 4, 0), (0, 6, 12, 8), (0, -1, 1, 0)),
    "wolf": Profile("wolf_retreat_sweat", "wolf scout jumps back and retreats with a sweat drop", ("held_blade", "tail", "dust"), "runaway", (0, -22, -52, -78), (0, -10, 6, 0), (0, -30, -62, -88), (0, -12, 8, 0), (0, -6, 6, -2), opacity=(1.0, 1.0, 0.96, 0.9)),
    "wolf_pack_leader": Profile("leader_angry_pout", "pack leader gets angry, then turns it into a proud pout", ("held_blade", "tail", "anger_marks"), "tantrum", (0, 4, -4, 0), (0, -4, 4, -1), (0, 6, -6, 0), (0, -6, 6, -1), (0, 3, -3, 1)),
    "wraith": Profile("wraith_vanish_sulk", "wraith collapses into a sulky fading wisp", ("cloak", "hood", "wisps"), "vanish_sulk", (0, -4, 4, 0), (0, -8, -18, -30), (0, -6, 6, 0), (0, -10, -20, -34), (0, -2, 2, 0), opacity=(0.9, 0.76, 0.54, 0.36)),
    "zombie": Profile("zombie_dizzy_stagger", "zombie staggers in circles with a harmless dizzy mark", ("arms", "hair", "dizzy_mark"), "dizzy", (0, -8, 8, -4), (0, 6, 2, 8), (0, -12, 12, -6), (0, 8, 4, 10), (0, -6, 6, -3)),
}


def profile_to_spec(state: str, profile: Profile) -> ClipSpec:
    pose = pose_for(state, profile)
    opacity = tuple(profile.opacity[i] * pose.opacity[i] for i in range(FRAME_COUNT))
    scale_x = tuple(profile.scale_x[i] * pose.scale_x[i] for i in range(FRAME_COUNT))
    scale_y = tuple(profile.scale_y[i] * pose.scale_y[i] for i in range(FRAME_COUNT))
    return ClipSpec(
        state=state,
        motion_type=profile.motion_type,
        concept=profile.concept,
        parts=profile.parts,
        body_x=pose.body_x,
        body_y=pose.body_y,
        layer_x=pose.layer_x,
        layer_y=pose.layer_y,
        scale_x=scale_x,
        scale_y=scale_y,
        rotation=pose.rotation,
        opacity=opacity,
        overlay=profile.overlay,
    )


def attack_spec(enemy_id: str) -> ClipSpec:
    profile = ATTACK_PROFILES.get(enemy_id)
    if profile is None:
        profile = Profile(
            "character_specific_attack_placeholder",
            "fallback attack profile: short forward action with no extra weapon drawn",
            ("body", "existing_silhouette"),
            "body_bump",
            (0, -10, 20, 2),
            (0, 0, -3, 0),
            (0, -14, 26, 2),
            (0, 0, -4, 0),
            (0, -2, 2, 0),
        )
    return profile_to_spec("attack", profile)


def death_spec(enemy_id: str) -> ClipSpec:
    profile = DEFEAT_PROFILES.get(enemy_id)
    if profile is None:
        profile = Profile(
            "cute_defeat_cry",
            "fallback cute defeat: small wobble with tears, not a death collapse",
            ("body", "tears", "wobble"),
            "cry",
            (0, -5, 5, -2),
            (0, 4, 9, 6),
            (0, -8, 8, -3),
            (0, 5, 10, 7),
            (0, -2, 2, -1),
        )
    return profile_to_spec("death", profile)


def rotate_frame(image: Image.Image, angle: float) -> Image.Image:
    if abs(angle) < 0.01:
        return image
    return image.rotate(angle, resample=Image.Resampling.BICUBIC, expand=False)


def ellipse(draw: ImageDraw.ImageDraw, center: tuple[float, float], radius: tuple[float, float], fill: tuple[int, int, int, int]) -> None:
    x, y = center
    rx, ry = radius
    draw.ellipse((x - rx, y - ry, x + rx, y + ry), fill=fill)


def draw_sparkles(draw: ImageDraw.ImageDraw, x: float, y: float, color: tuple[int, int, int, int]) -> None:
    for dx, dy, size in ((0, 0, 12), (34, -26, 8), (-26, 20, 7), (58, 14, 6)):
        cx = x + dx
        cy = y + dy
        draw.line((cx - size, cy, cx + size, cy), fill=color, width=3)
        draw.line((cx, cy - size, cx, cy + size), fill=color, width=3)


def draw_dust(draw: ImageDraw.ImageDraw, x: float, y: float) -> None:
    for dx, dy, rx, ry, alpha in ((0, 0, 22, 9, 120), (-42, 12, 18, 8, 95), (-78, 20, 14, 6, 70)):
        ellipse(draw, (x + dx, y + dy), (rx, ry), (178, 164, 140, alpha))


def draw_tears(draw: ImageDraw.ImageDraw, x: float, y: float, color: tuple[int, int, int, int] = (62, 166, 236, 205)) -> None:
    ellipse(draw, (x + 22, y + 4), (9, 18), color)
    ellipse(draw, (x - 18, y + 14), (7, 15), color)


def draw_attack_overlay(canvas: Image.Image, overlay_name: str, index: int, subject_box: tuple[int, int, int, int]) -> None:
    if index == 0:
        return

    overlay = Image.new("RGBA", canvas.size, (255, 255, 255, 0))
    draw = ImageDraw.Draw(overlay)
    left, top, right, bottom = subject_box
    width = right - left
    height = bottom - top
    front_x = right - width * 0.10
    mid_y = top + height * 0.48
    face_y = top + height * 0.30
    foot_y = bottom - height * 0.09

    if overlay_name in {"dark_cleave", "pounce_slash", "command_slash", "knife_jab", "axe_chop", "bone_swipe"}:
        if index == 1:
            draw.line((left - 10, mid_y - 18, left - 66, mid_y - 5), fill=(115, 122, 136, 90), width=5)
            draw.line((left - 8, mid_y + 20, left - 52, mid_y + 28), fill=(115, 122, 136, 80), width=4)
        elif index == 2:
            if overlay_name == "dark_cleave":
                color = (105, 64, 174, 180)
                bright = (189, 159, 255, 150)
            elif overlay_name == "command_slash":
                color = (255, 210, 94, 180)
                bright = (255, 246, 177, 140)
            else:
                color = (255, 214, 112, 165)
                bright = (255, 248, 191, 130)
            draw.arc((front_x - 40, mid_y - 92, front_x + 112, mid_y + 62), 292, 46, fill=color, width=10)
            draw.arc((front_x - 24, mid_y - 78, front_x + 96, mid_y + 50), 294, 42, fill=bright, width=4)
            if overlay_name in {"knife_jab", "axe_chop"}:
                draw.line((front_x + 8, mid_y - 4, front_x + 72, mid_y - 22), fill=bright, width=5)
        else:
            draw.arc((front_x - 12, mid_y - 56, front_x + 78, mid_y + 40), 302, 32, fill=(190, 190, 205, 80), width=5)
    elif overlay_name in {"spear_flame", "spear_thrust"}:
        if index == 2:
            draw.line((front_x - 6, mid_y - 12, front_x + 104, mid_y - 18), fill=(235, 232, 192, 150), width=6)
            if overlay_name == "spear_flame":
                draw.polygon(
                    [(front_x + 82, mid_y - 42), (front_x + 132, mid_y - 18), (front_x + 82, mid_y + 8)],
                    fill=(244, 93, 42, 165),
                )
                draw.polygon(
                    [(front_x + 88, mid_y - 30), (front_x + 118, mid_y - 16), (front_x + 88, mid_y - 2)],
                    fill=(255, 213, 94, 190),
                )
            else:
                draw.polygon([(front_x + 98, mid_y - 26), (front_x + 130, mid_y - 18), (front_x + 98, mid_y - 8)], fill=(230, 235, 240, 170))
        elif index == 1:
            draw.line((left - 8, mid_y - 8, left - 56, mid_y - 6), fill=(150, 158, 170, 85), width=5)
    elif overlay_name == "arrow_shot":
        if index == 1:
            draw.line((left + width * 0.20, mid_y, left - 36, mid_y), fill=(100, 100, 110, 120), width=4)
        elif index == 2:
            start_x = front_x + 8
            end_x = front_x + 150
            draw.line((start_x, mid_y - 18, end_x, mid_y - 42), fill=(238, 221, 150, 190), width=5)
            draw.polygon([(end_x, mid_y - 42), (end_x - 18, mid_y - 54), (end_x - 12, mid_y - 30)], fill=(238, 221, 150, 190))
            draw.line((start_x - 54, mid_y - 8, end_x - 34, mid_y - 30), fill=(210, 220, 230, 80), width=3)
    elif overlay_name in {"hex_burst", "orb_cast", "cold_bolt", "ritual_pulse", "spirit_burst"}:
        cx = front_x + 38
        cy = face_y + 12
        color = {
            "hex_burst": (196, 92, 255, 170),
            "orb_cast": (104, 198, 255, 180),
            "cold_bolt": (128, 224, 255, 185),
            "ritual_pulse": (120, 245, 168, 160),
            "spirit_burst": (94, 176, 255, 180),
        }[overlay_name]
        if index == 1:
            draw.ellipse((cx - 26, cy - 26, cx + 26, cy + 26), outline=color, width=5)
            draw_sparkles(draw, cx + 6, cy - 4, color)
        elif index == 2:
            if overlay_name == "cold_bolt":
                draw.line((cx, cy, cx + 58, cy - 36, cx + 110, cy - 16), fill=color, width=8)
                draw.line((cx + 26, cy - 8, cx + 46, cy + 22), fill=color, width=5)
            else:
                draw.ellipse((cx - 44, cy - 44, cx + 44, cy + 44), outline=color, width=8)
                draw.ellipse((cx - 72, cy - 72, cx + 72, cy + 72), outline=(color[0], color[1], color[2], 90), width=5)
                draw_sparkles(draw, cx + 50, cy - 34, color)
        else:
            draw.ellipse((cx - 58, cy - 58, cx + 58, cy + 58), outline=(color[0], color[1], color[2], 70), width=4)
    elif overlay_name in {"ember_puff", "lava_breath"}:
        for i, size in enumerate((18, 26, 34, 24)):
            x = front_x + 24 + i * 30
            y = mid_y - 32 + i * 5
            alpha = 115 + index * 25
            ellipse(draw, (x, y), (size, size * 0.62), (244, 76, 36, alpha))
            ellipse(draw, (x - 5, y - 3), (size * 0.50, size * 0.32), (255, 206, 76, alpha + 15))
    elif overlay_name in {"ground_slam", "hammer_slam"}:
        if index == 1:
            draw.arc((left + width * 0.20, foot_y - 46, right - width * 0.12, foot_y + 24), 210, 330, fill=(130, 130, 135, 90), width=6)
        elif index == 2:
            draw_dust(draw, front_x + 16, foot_y + 10)
            crack_color = (95, 75, 58, 145)
            lava_color = (244, 88, 45, 155)
            for dx in (0, 34, 70):
                draw.line((front_x + dx, foot_y, front_x + dx + 22, foot_y + 18), fill=crack_color, width=5)
                if overlay_name == "ground_slam":
                    draw.line((front_x + dx + 4, foot_y + 2, front_x + dx + 19, foot_y + 15), fill=lava_color, width=2)
    elif overlay_name == "vine_sweep":
        if index == 2:
            for offset in (-34, -10, 18):
                draw.arc((front_x - 18, mid_y + offset - 40, front_x + 126, mid_y + offset + 44), 195, 334, fill=(84, 178, 82, 160), width=7)
                ellipse(draw, (front_x + 90, mid_y + offset - 6), (10, 5), (116, 216, 98, 150))
    elif overlay_name == "root_slap":
        if index == 2:
            for offset in (0, 22, 44):
                draw.line((front_x - 8, foot_y + 4, front_x + 86, foot_y - 24 + offset * 0.16), fill=(118, 84, 52, 170), width=7)
                ellipse(draw, (front_x + 82, foot_y - 24 + offset * 0.16), (9, 4), (102, 190, 78, 150))
    elif overlay_name == "spore_puff":
        if index >= 1:
            for dx, dy, r in ((30, -20, 18), (62, -8, 24), (96, 6, 16), (122, -28, 13)):
                ellipse(draw, (front_x + dx, face_y + dy), (r, r * 0.72), (190, 220, 128, 95 + 28 * index))
    elif overlay_name == "slime_splash":
        if index == 2:
            for dx, dy, r in ((28, -38, 10), (54, -62, 8), (82, -34, 12), (116, -50, 7)):
                ellipse(draw, (front_x + dx, mid_y + dy), (r, r), (246, 96, 48, 180))
                ellipse(draw, (front_x + dx - 2, mid_y + dy - 2), (r * 0.45, r * 0.45), (255, 218, 82, 190))
    elif overlay_name in {"haunt_wave", "wisp_lash"}:
        color = (168, 218, 255, 130) if overlay_name == "haunt_wave" else (160, 126, 255, 140)
        if index >= 1:
            draw.arc((front_x - 16, face_y - 36, front_x + 118, face_y + 84), 205, 330, fill=color, width=9)
            draw.arc((front_x + 18, face_y - 4, front_x + 164, face_y + 116), 202, 328, fill=(color[0], color[1], color[2], 78), width=6)
    elif overlay_name == "swoop_trail":
        if index >= 1:
            for offset, alpha in ((-36, 110), (-8, 90), (22, 65)):
                draw.arc((left - 62, mid_y + offset - 26, right + 34, mid_y + offset + 48), 190, 340, fill=(255, 125, 54, alpha), width=6)
    elif overlay_name == "clumsy_grab":
        if index == 2:
            draw.line((front_x - 4, mid_y - 12, front_x + 64, mid_y - 8), fill=(115, 150, 118, 140), width=8)
            draw.line((front_x + 54, mid_y - 18, front_x + 82, mid_y - 34), fill=(115, 150, 118, 120), width=5)
            draw.line((front_x + 54, mid_y - 8, front_x + 82, mid_y + 8), fill=(115, 150, 118, 120), width=5)
    elif overlay_name == "body_bump":
        if index == 2:
            draw_sparkles(draw, front_x + 48, mid_y - 20, (230, 230, 180, 130))

    canvas.alpha_composite(overlay)


def draw_defeat_overlay(canvas: Image.Image, overlay_name: str, index: int, subject_box: tuple[int, int, int, int]) -> None:
    if index == 0:
        return

    overlay = Image.new("RGBA", canvas.size, (255, 255, 255, 0))
    draw = ImageDraw.Draw(overlay)
    left, top, right, bottom = subject_box
    width = right - left
    height = bottom - top
    face_x = left + width * 0.58
    face_y = top + height * 0.28
    foot_y = bottom - height * 0.08

    if overlay_name in {"runaway", "flyaway"}:
        draw_dust(draw, left - 18, foot_y + 8)
        if index <= 2:
            ellipse(draw, (face_x + 38, face_y - 22), (10, 18), (80, 168, 232, 185))
        if overlay_name == "flyaway":
            for offset in (-26, 0, 24):
                draw.line((left - 18, mid_y := top + height * 0.50 + offset, left - 72, mid_y + 6), fill=(150, 160, 170, 85), width=4)
    elif overlay_name in {"tantrum", "lava_tantrum"}:
        color = (235, 58, 63, 220)
        mark_x = face_x + 42
        mark_y = face_y - 58
        draw.line((mark_x, mark_y, mark_x + 30, mark_y - 22), fill=color, width=7)
        draw.line((mark_x + 30, mark_y, mark_x, mark_y - 22), fill=color, width=7)
        draw.line((mark_x + 15, mark_y - 32, mark_x + 15, mark_y + 8), fill=color, width=6)
        if index == 2:
            draw_dust(draw, left + width * 0.50, foot_y + 10)
        if overlay_name == "lava_tantrum":
            draw_sparkles(draw, face_x + 80, face_y + 18, (255, 116, 48, 150))
    elif overlay_name in {"kneel_sulk", "sad_sit"}:
        draw.arc((face_x + 20, face_y - 28, face_x + 58, face_y + 18), 190, 338, fill=(90, 114, 160, 180), width=6)
        if index >= 2:
            ellipse(draw, (left + width * 0.44, foot_y + 8), (55, 12), (82, 82, 90, 78))
    elif overlay_name in {"magic_fizzle", "ritual_fumble", "ember_fizzle"}:
        color = (130, 190, 255, 130) if overlay_name != "ember_fizzle" else (255, 110, 58, 135)
        for dx, dy, r in ((42, -34, 7), (74, -14, 5), (28, 10, 4), (98, 12, 6)):
            ellipse(draw, (face_x + dx, face_y + dy), (r, r), color)
        if overlay_name == "ritual_fumble":
            draw_tears(draw, face_x, face_y + 8)
    elif overlay_name in {"cry_flutter", "leaf_cry", "spore_cry", "cry"}:
        draw_tears(draw, face_x, face_y)
        if overlay_name in {"leaf_cry", "spore_cry"}:
            for dx, dy in ((48, 52), (78, 36), (-34, 48)):
                ellipse(draw, (face_x + dx, face_y + dy), (8, 4), (118, 196, 92, 130))
    elif overlay_name in {"vanish_cry", "vanish_sulk"}:
        if overlay_name == "vanish_cry":
            draw_tears(draw, face_x, face_y, (112, 190, 255, 150))
        for dx, dy, r in ((20, -20, 18), (54, 4, 14), (-28, 18, 12), (72, -38, 9)):
            ellipse(draw, (face_x + dx, face_y + dy - index * 12), (r, r * 0.62), (170, 205, 255, 70 + index * 18))
    elif overlay_name == "slime_puddle":
        draw_tears(draw, face_x, face_y)
        ellipse(draw, (left + width * 0.48, foot_y + 10), (68, 16), (238, 80, 50, 110))
        ellipse(draw, (left + width * 0.45, foot_y + 6), (32, 8), (255, 206, 82, 100))
    elif overlay_name == "spirit_pop":
        ellipse(draw, (face_x + 62, face_y - 42 - index * 6), (30, 22), (104, 190, 255, 70 + index * 25))
        draw.arc((face_x + 40, face_y - 48, face_x + 94, face_y - 2), 200, 340, fill=(128, 210, 255, 145), width=5)
    elif overlay_name == "bone_rattle":
        for dx, dy in ((-28, -18), (34, -8), (64, 28), (-42, 36)):
            draw.line((face_x + dx - 8, face_y + dy, face_x + dx + 8, face_y + dy), fill=(220, 220, 210, 120), width=5)
    elif overlay_name == "dizzy":
        cx = face_x + 42
        cy = face_y - 38
        draw.arc((cx - 28, cy - 20, cx + 28, cy + 20), 20, 330, fill=(180, 190, 230, 170), width=6)
        draw.arc((cx - 12, cy - 8, cx + 12, cy + 8), 20, 330, fill=(180, 190, 230, 150), width=4)

    canvas.alpha_composite(overlay)


def render_clip(enemy_id: str, source_path: Path, spec: ClipSpec) -> dict:
    source = fit_subject(extract_subject(source_path))
    layer_mask = region_mask(source, spec.motion_type)
    layer = source.copy()
    layer.putalpha(ImageChops.multiply(source.getchannel("A"), layer_mask))
    base_x = (CANVAS_WIDTH - source.width) // 2
    base_y = (CANVAS_HEIGHT - source.height) // 2

    clip_dir = OUT_ROOT / enemy_id / spec.state
    frames_dir = clip_dir / "frames"
    frames_dir.mkdir(parents=True, exist_ok=True)

    frame_paths: list[Path] = []
    for index in range(FRAME_COUNT):
        canvas = Image.new("RGBA", (CANVAS_WIDTH, CANVAS_HEIGHT), (255, 255, 255, 255))
        body = rotate_frame(scaled_about_bottom(source, spec.scale_x[index], spec.scale_y[index]), spec.rotation[index])
        accent = rotate_frame(scaled_about_bottom(layer, spec.scale_x[index], spec.scale_y[index]), spec.rotation[index])
        body_x = base_x + spec.body_x[index] + (source.width - body.width) // 2
        body_y = base_y + spec.body_y[index] + (source.height - body.height)
        accent_x = base_x + spec.layer_x[index] + (source.width - accent.width) // 2
        accent_y = base_y + spec.layer_y[index] + (source.height - accent.height)

        canvas.alpha_composite(with_opacity(accent, spec.opacity[index]), (accent_x, accent_y))
        canvas.alpha_composite(with_opacity(body, spec.opacity[index]), (body_x, body_y))
        subject_box = (body_x, body_y, body_x + body.width, body_y + body.height)
        if spec.state == "attack":
            draw_attack_overlay(canvas, spec.overlay, index, subject_box)
        else:
            draw_defeat_overlay(canvas, spec.overlay, index, subject_box)

        rgb = Image.new("RGB", canvas.size, (255, 255, 255))
        rgb.paste(canvas, mask=canvas.getchannel("A"))
        rgb = ImageEnhance.Contrast(rgb).enhance(1.05)
        out_path = frames_dir / f"{enemy_id}_{spec.state}_{index:02}.png"
        rgb.save(out_path)
        frame_paths.append(out_path)

    contact_path = clip_dir / f"{enemy_id}_{spec.state}_contact.png"
    write_contact(contact_path, frame_paths)
    manifest = {
        "id": enemy_id,
        "sourceReference": source_path.relative_to(ROOT).as_posix(),
        "contactSheet": contact_path.relative_to(ROOT).as_posix(),
        "state": spec.state,
        "frameCount": FRAME_COUNT,
        "motionType": spec.motion_type,
        "motionConcept": spec.concept,
        "animatedParts": list(spec.parts),
        "method": "image-stage character-specific transforms and overlays from the source PNG; no ASCII-level frame shifting",
        "frames": [path.relative_to(ROOT).as_posix() for path in frame_paths],
    }
    (clip_dir / f"{enemy_id}_{spec.state}_source_manifest.json").write_text(
        json.dumps(manifest, ensure_ascii=False, indent=2),
        encoding="utf-8",
    )
    return manifest


def discover_manifests() -> list[dict]:
    manifests: list[dict] = []
    for path in sorted(OUT_ROOT.glob("*/*/*_source_manifest.json")):
        manifests.append(json.loads(path.read_text(encoding="utf-8")))
    return manifests


def write_indexes() -> None:
    manifests = discover_manifests()
    by_state: dict[str, list[dict]] = {}
    for manifest in manifests:
        by_state.setdefault(manifest["state"], []).append(manifest)

    for state, state_manifests in sorted(by_state.items()):
        (OUT_ROOT / f"{state}_animation_sources_index.json").write_text(
            json.dumps(
                {
                    "sourceDirectory": "originals",
                    "state": state,
                    "frameCount": FRAME_COUNT,
                    "canvas": {"width": CANVAS_WIDTH, "height": CANVAS_HEIGHT},
                    "enemies": state_manifests,
                },
                ensure_ascii=False,
                indent=2,
            ),
            encoding="utf-8",
        )

    (OUT_ROOT / "enemy_animation_sources_index.json").write_text(
        json.dumps(
            {
                "sourceDirectory": "originals",
                "states": sorted(by_state),
                "frameCount": FRAME_COUNT,
                "canvas": {"width": CANVAS_WIDTH, "height": CANVAS_HEIGHT},
                "enemies": manifests,
            },
            ensure_ascii=False,
            indent=2,
        ),
        encoding="utf-8",
    )


def specs_for(enemy_id: str, states: set[str]) -> list[ClipSpec]:
    specs: list[ClipSpec] = []
    if "attack" in states:
        specs.append(attack_spec(enemy_id))
    if "death" in states:
        specs.append(death_spec(enemy_id))
    return specs


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--states", nargs="+", choices=("attack", "death"), default=("attack", "death"))
    args = parser.parse_args()

    states = set(args.states)
    OUT_ROOT.mkdir(parents=True, exist_ok=True)
    count = 0
    for source_path in source_paths():
        enemy_id = enemy_id_from_path(source_path)
        for spec in specs_for(enemy_id, states):
            manifest = render_clip(enemy_id, source_path, spec)
            print(f"{enemy_id}\t{manifest['state']}\t{manifest['motionType']}\t{source_path.name}")
            count += 1
    write_indexes()
    print(f"wrote {count} animation source sets")


if __name__ == "__main__":
    main()
