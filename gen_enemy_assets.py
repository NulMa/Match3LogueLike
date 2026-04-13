"""
Enemy SO YAML 에셋 일괄 생성 스크립트
실행: python gen_enemy_assets.py  (프로젝트 루트에서)
"""
import hashlib, os, textwrap

BASE = os.path.dirname(os.path.abspath(__file__))
ACTIONS_DIR = os.path.join(BASE, "Assets/_Project/ScriptableObjects/EnemyActions")
ENEMIES_DIR = os.path.join(BASE, "Assets/_Project/ScriptableObjects/Enemies")
os.makedirs(ACTIONS_DIR, exist_ok=True)
os.makedirs(ENEMIES_DIR, exist_ok=True)

# ── Script GUIDs (기존 .meta에서 확인) ───────────────────────────────────────
GUID_SCRIPT_ACTION  = "aaa0752d3dfae6343b5cf28b660ae54b"  # EnemyActionData
GUID_SCRIPT_ENEMY   = "c2b125c1fb19c9b4480af4013a771455"  # EnemyData
GUID_SCRIPT_POOL    = "d5fb1d3ce5d7e6e4b930cb3891497206"  # ActEnemyPool

def guid(name: str) -> str:
    return hashlib.md5(name.encode()).hexdigest()

def ref(g: str) -> str:
    return f"{{fileID: 11400000, guid: {g}, type: 2}}"

def write_asset(path: str, content: str):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "w", encoding="utf-8") as f:
        f.write(content)
    meta_path = path + ".meta"
    if not os.path.exists(meta_path):
        g = guid(os.path.basename(path))
        with open(meta_path, "w", encoding="utf-8") as f:
            f.write(f"fileFormatVersion: 2\nguid: {g}\nNativeFormatImporter:\n  externalObjects: {{}}\n  mainObjectFileID: 11400000\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")
    return guid(os.path.basename(path))

def action_asset(name, action_type, value, secondary=0, desc="", is_special=0):
    content = f"""%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!114 &11400000
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: 0}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: {GUID_SCRIPT_ACTION}, type: 3}}
  m_Name: {name}
  m_EditorClassIdentifier: Match3.Data::Match3.Data.EnemyActionData
  ActionType: {action_type}
  ActionDescription: {desc}
  ActionIcon: {{fileID: 0}}
  Value: {value}
  SecondaryValue: {secondary}
  IsSpecial: {is_special}
"""
    path = os.path.join(ACTIONS_DIR, name + ".asset")
    return write_asset(path, content)

def enemy_asset(name, enemy_name, hp, gold, action_guids,
                phases=None,
                special=0,
                flee_hp=0.5, flee_turns=3,
                bonus_dmg=1.5, shield_absorb_pct=50,
                revive_hp=0.3, revive_explosion=3,
                sg_reduce=2,
                spawn_tile_type=1, spawn_tile_count=2,
                boss_shield_pct=0.2, boss_shield_regen=0.05, boss_charge=5):
    if action_guids:
        seq_block = "\n" + "".join(f"  - {ref(g)}\n" for g in action_guids)
    else:
        seq_block = " []\n"

    if phases:
        ph_block = "\n"
        for phase_hp_threshold, phase_action_guids in phases:
            ph_block += f"  - HpThreshold: {phase_hp_threshold}\n"
            ph_block += f"    ActionSequence:\n"
            for g in phase_action_guids:
                ph_block += f"    - {ref(g)}\n"
    else:
        ph_block = " []\n"

    content = f"""%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!114 &11400000
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: 0}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: {GUID_SCRIPT_ENEMY}, type: 3}}
  m_Name: {name}
  m_EditorClassIdentifier: Match3.Data::Match3.Data.EnemyData
  EnemyName: {enemy_name}
  EnemySprite: {{fileID: 0}}
  BaseHp: {hp}
  GoldDrop: {gold}
  ActionSequence:{seq_block}  Phases:{ph_block}  SpecialBehavior: {special}
  FleeHpThreshold: {flee_hp}
  FleeCountdownTurns: {flee_turns}
  BonusDmgMultiplier: {bonus_dmg}
  ShieldAbsorbPercent: {shield_absorb_pct}
  ReviveHpPercent: {revive_hp}
  ReviveExplosionMultiplier: {revive_explosion}
  SkillGaugeReduceAmount: {sg_reduce}
  SpawnTileType: {spawn_tile_type}
  SpawnTileCount: {spawn_tile_count}
  BossShieldPercent: {boss_shield_pct}
  BossShieldRegenPercent: {boss_shield_regen}
  BossChargeturns: {boss_charge}
"""
    path = os.path.join(ENEMIES_DIR, name + ".asset")
    return write_asset(path, content)

def pool_asset(name, combat_guids, elite_guids, boss_guids):
    def lines(guids):
        if not guids:
            return "  []\n"
        return "".join(f"  - {ref(g)}\n" for g in guids)

    content = f"""%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!114 &11400000
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: 0}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: {GUID_SCRIPT_POOL}, type: 3}}
  m_Name: {name}
  m_EditorClassIdentifier: Match3.Data::Match3.Data.ActEnemyPool
  CombatEnemies:
{lines(combat_guids)}  EliteEnemies:
{lines(elite_guids)}  Bosses:
{lines(boss_guids)}"""
    path = os.path.join(ENEMIES_DIR, name + ".asset")
    return write_asset(path, content)

# ════════════════════════════════════════════════════════════════════════════
# 기존 Action 에셋 GUIDs (재사용)
# ════════════════════════════════════════════════════════════════════════════
# 파일명 기반 결정적 GUID (기존 .meta와 일치해야 하므로 .meta에서 읽은 값 사용)
ACT_ATTACK_WEAK   = "c9e36cd9e8f1663489253f299cbcb91b"  # v=10
ACT_ATTACK_NORMAL = "f13f84ce2bf9b954f8baaa8e7f58d26d"  # v=18
ACT_ATTACK_HEAVY  = "07cb65d1f8790df4f8833527ad658556"  # v=30
ACT_BUFF_CHARGE   = "c8ab8f5dd47dfcd41abb4c5dbaea27a5"

# ════════════════════════════════════════════════════════════════════════════
# EnemyActionType enum 값
# ════════════════════════════════════════════════════════════════════════════
AT_ATTACK            = 0
AT_DEFENSE           = 1
AT_HEALSSELF         = 2
AT_DEBUFF            = 3
AT_BUFF              = 4
AT_SPECIAL           = 5
AT_SEALGEMCOLOR      = 6
AT_POISONATTACK      = 7
AT_WEAKENPLAYER      = 8
AT_INCREASESKILLCOST = 9
AT_SHIELDSELF        = 10
AT_SPAWNCURSED       = 11
AT_SPAWNROCK         = 12
AT_SPAWNDECAY        = 13
AT_SPAWNICE          = 14
AT_WEAKENATTACK      = 15
AT_MIRRORATTACK      = 16
AT_MIRRORDEFENSE     = 17
AT_DEMONKINGCOMBO    = 18

# ════════════════════════════════════════════════════════════════════════════
# 신규 Action 에셋 생성
# ════════════════════════════════════════════════════════════════════════════
print("=== EnemyAction 에셋 생성 ===")

# 공격력 값
ACT_ATTACK_20  = action_asset("EnemyAction_Attack_20",  AT_ATTACK, 20, desc="\uACF5\uACA9")
ACT_ATTACK_25  = action_asset("EnemyAction_Attack_25",  AT_ATTACK, 25, desc="\uACF5\uACA9")

# 독 공격 (고블린 궁수)
ACT_POISON_8_2 = action_asset("EnemyAction_PoisonAttack_8_2", AT_POISONATTACK, 8, 2,
                               desc="\uB3C5 \uACF5\uACA9")

# 방어막 부여 (트리언트, 드래곤 기사)
ACT_SHIELD_15  = action_asset("EnemyAction_ShieldSelf_15", AT_SHIELDSELF, 15, desc="\uBC29\uC5B4\uB9C9")
ACT_SHIELD_20  = action_asset("EnemyAction_ShieldSelf_20", AT_SHIELDSELF, 20, desc="\uBC29\uC5B4\uB9C9")

# 저주 타일 (숲의 군주)
ACT_CURSED_3   = action_asset("EnemyAction_SpawnCursedTile_3", AT_SPAWNCURSED, 3,
                               desc="\uC800\uC8FC \uD0C0\uC77C \uC0DD\uC131")
ACT_CURSED_6   = action_asset("EnemyAction_SpawnCursedTile_6", AT_SPAWNCURSED, 6,
                               desc="\uC800\uC8FC \uD0C0\uC77C \uB300\uB7C9 \uC0DD\uC131")

# 약화 공격 (드레이크)
ACT_WEAKATK    = action_asset("EnemyAction_WeakenAttack_15_20", AT_WEAKENATTACK, 15, 20,
                               desc="\uC57D\uD654 \uACF5\uACA9")

# 스킬 코스트 증가 (용족 주술사)
ACT_COSTUP     = action_asset("EnemyAction_IncreaseSkillCost_1_2", AT_INCREASESKILLCOST, 1, 2,
                               desc="\uC2A4\uD0AC \uCF54\uC2A4\uD2B8 \uC99D\uAC00")

# 바위 타일 (용암 드래곤)
ACT_ROCK_2     = action_asset("EnemyAction_SpawnRockTile_2", AT_SPAWNROCK, 2,
                               desc="\uBC14\uC704 \uD0C0\uC77C \uC0DD\uC131")
ACT_ROCK_4     = action_asset("EnemyAction_SpawnRockTile_4", AT_SPAWNROCK, 4,
                               desc="\uBC14\uC704 \uD0C0\uC77C \uB300\uB7C9 \uC0DD\uC131")

# 미러 (빙의된 갑옷)
ACT_MIRROR_ATK = action_asset("EnemyAction_MirrorAttack",  AT_MIRRORATTACK,  0, desc="\uB9AC\uD50C\uB809\uC158 \uACF5\uACA9")
ACT_MIRROR_DEF = action_asset("EnemyAction_MirrorDefense", AT_MIRRORDEFENSE, 0, desc="\uB9AC\uD50C\uB809\uC158 \uBC29\uC5B4")

# 부패 타일 (리치)
ACT_DECAY_2    = action_asset("EnemyAction_SpawnDecayTile_2", AT_SPAWNDECAY, 2,
                               desc="\uBD80\uD328 \uD0C0\uC77C \uC0DD\uC131")

# 마왕 콤보
ACT_DEMONKING  = action_asset("EnemyAction_DemonKingCombo_35_25", AT_DEMONKINGCOMBO, 35, 25,
                               desc="\uB9C8\uC655 \uCF64\uBCF4", is_special=1)

print("Action 에셋 완료")

# ════════════════════════════════════════════════════════════════════════════
# EnemyData 에셋 생성
# ════════════════════════════════════════════════════════════════════════════
print("=== EnemyData 에셋 생성 ===")

# EnemySpecialBehavior 값
SB_NONE                   = 0
SB_HEAL_HALF              = 1     # 1<<0 HealHalfDamageTaken
SB_REVIVE_ONCE            = 2     # 1<<1
SB_SELF_HEAL_UNBLOCKED    = 4     # 1<<2
SB_HEAL_WITH_PLAYER       = 8     # 1<<3
SB_BONUS_DMG_VS_SHIELD    = 16    # 1<<4
SB_SHIELD_ABSORB          = 32    # 1<<5
SB_FLEE                   = 64    # 1<<6
SB_SPAWN_TILES_HALF       = 128   # 1<<7
SB_PIERCE_SHIELD          = 256   # 1<<8
SB_ESCALATING             = 512   # 1<<9
SB_POISON_REFLECT         = 1024  # 1<<10
SB_REDUCE_SKILL_GAUGE     = 2048  # 1<<11
SB_ICE_OUTER              = 4096  # 1<<12
SB_BOSS_SHIELD_PHASE      = 8192  # 1<<13

# BoardTileType: Cursed=0, Rock=1, Decay=2, Ice=3

# ── Act 1 ────────────────────────────────────────────────────────────────

# 일반
G_A1_GOBLIN_ARCHER = enemy_asset(
    "Enemy_Act1_GoblinArcher", "\uACE0\uBE14\uB9B0 \uAD81\uC218",
    100, 8,
    [ACT_POISON_8_2, ACT_POISON_8_2, ACT_ATTACK_NORMAL],
    special=SB_REDUCE_SKILL_GAUGE, sg_reduce=2)

G_A1_MUSHROOM = enemy_asset(
    "Enemy_Act1_Mushroom", "\uBC84\uC12F \uBAAC\uC2A4\uD130",
    100, 8,
    [ACT_ATTACK_NORMAL],
    special=SB_POISON_REFLECT)

G_A1_TREANT = enemy_asset(
    "Enemy_Act1_Treant", "\uD2B8\uB9AC\uC5B8\uD2B8",
    100, 10,
    [ACT_ATTACK_WEAK, ACT_ATTACK_WEAK, ACT_SHIELD_15])

G_A1_KOBOLD = enemy_asset(
    "Enemy_Act1_Kobold", "\uCF54\uBCFC\uD2B8",
    100, 0,   # 도주 시 보상 없음
    [ACT_ATTACK_WEAK],
    special=SB_FLEE, flee_hp=0.5, flee_turns=3)

# 엘리트
G_A1_WOLFLEADER = enemy_asset(
    "Enemy_Act1_WolfPackLeader", "\uB298\uB300 \uBB34\uB9AC \uB300\uC7A5",
    150, 20,
    [ACT_ATTACK_WEAK],
    special=SB_ESCALATING)

# 보스 (2페이즈)
G_A1_BOSS = enemy_asset(
    "Enemy_Act1_ForestLord", "\uC232\uC758 \uAD70\uC8FC",
    300, 50,
    action_guids=[],   # 보스: Phases 사용
    phases=[
        (0.0,  [ACT_ATTACK_20, ACT_CURSED_3]),         # Phase 0
        (0.5,  [ACT_CURSED_6, ACT_CURSED_6]),           # Phase 1 (HP≤50%)
    ])

# ── Act 2 ────────────────────────────────────────────────────────────────

# 일반
G_A2_LIZARDMAN = enemy_asset(
    "Enemy_Act2_Lizardman", "\uB9AC\uC790\uB4DC\uB9E8",
    200, 15,
    [ACT_ATTACK_NORMAL])

G_A2_FIREBAT = enemy_asset(
    "Enemy_Act2_FireBat", "\uD654\uC5FC \uBC15\uC950",
    200, 15,
    [ACT_ATTACK_NORMAL],
    special=SB_SELF_HEAL_UNBLOCKED)

G_A2_LAVASLIME = enemy_asset(
    "Enemy_Act2_LavaSlime", "\uC6A9\uC554 \uC2AC\uB77C\uC784",
    200, 15,
    [ACT_ATTACK_WEAK],
    special=SB_SPAWN_TILES_HALF, spawn_tile_type=1, spawn_tile_count=2)

G_A2_DRAKE = enemy_asset(
    "Enemy_Act2_Drake", "\uB4DC\uB808\uC774\uD06C",
    200, 15,
    [ACT_BUFF_CHARGE, ACT_WEAKATK])

G_A2_DRAGON_SORC = enemy_asset(
    "Enemy_Act2_DragonSorcerer", "\uC6A9\uC871 \uC8FC\uC220\uC0AC",
    200, 15,
    [ACT_COSTUP, ACT_ATTACK_WEAK])

# 엘리트
G_A2_FIREGOLEM = enemy_asset(
    "Enemy_Act2_FireGolem", "\uD654\uC5FC \uACE8\uB807",
    300, 30,
    [ACT_ATTACK_HEAVY],
    special=SB_HEAL_WITH_PLAYER)

G_A2_DRAGONKNIGHT = enemy_asset(
    "Enemy_Act2_DragonKnight", "\uB4DC\uB798\uACE4 \uAE30\uC0AC",
    300, 30,
    [ACT_SHIELD_20, ACT_ATTACK_HEAVY],
    special=SB_BONUS_DMG_VS_SHIELD)

# 보스 (2페이즈)
G_A2_BOSS = enemy_asset(
    "Enemy_Act2_LavaDragon", "\uC6A9\uC554 \uB4DC\uB798\uACE4",
    600, 80,
    action_guids=[],
    phases=[
        (0.0, [ACT_ATTACK_HEAVY, ACT_ROCK_2]),    # Phase 0
        (0.5, [ACT_ATTACK_HEAVY, ACT_ROCK_4]),    # Phase 1 (HP≤50%)
    ])

# ── Act 3 ────────────────────────────────────────────────────────────────

# 일반
G_A3_SKELETON = enemy_asset(
    "Enemy_Act3_Skeleton", "\uC2A4\uCF08\uB808\uD1A4",
    300, 20,
    [ACT_ATTACK_NORMAL],
    special=SB_HEAL_HALF)

G_A3_ZOMBIE = enemy_asset(
    "Enemy_Act3_Zombie", "\uC88C\uBE44",
    300, 20,
    [ACT_ATTACK_NORMAL],
    special=SB_REVIVE_ONCE, revive_hp=0.3, revive_explosion=3)

G_A3_GHOST = enemy_asset(
    "Enemy_Act3_Ghost", "\uC720\uB839",
    200, 20,   # HP 낮음
    [ACT_ATTACK_NORMAL],
    special=SB_PIERCE_SHIELD)

G_A3_WRAITH = enemy_asset(
    "Enemy_Act3_Wraith", "\uB9DD\uB839",
    300, 20,
    [ACT_ATTACK_NORMAL],
    special=SB_SHIELD_ABSORB, shield_absorb_pct=50)

G_A3_POSSESSED = enemy_asset(
    "Enemy_Act3_PossessedArmor", "\uBE59\uC758\uB41C \uAC11\uC8FC",
    300, 20,
    [ACT_MIRROR_ATK, ACT_MIRROR_DEF])

# 엘리트
G_A3_LICH = enemy_asset(
    "Enemy_Act3_Lich", "\uB9AC\uCE58",
    450, 40,
    [ACT_DECAY_2, ACT_ATTACK_25])

G_A3_DARKKNIGHT = enemy_asset(
    "Enemy_Act3_DarkKnight", "\uB2E4\uD06C \uB098\uC774\uD2B8",
    450, 40,
    [ACT_ATTACK_25],
    special=SB_ICE_OUTER)

# 보스 (2페이즈)
G_A3_BOSS = enemy_asset(
    "Enemy_Act3_DemonKing", "\uB9C8\uC655",
    900, 120,
    action_guids=[],
    phases=[
        (0.0, [ACT_DEMONKING]),    # Phase 0
        (0.5, [ACT_DEMONKING]),    # Phase 1 (HP≤50%) + BossShieldPhase 발동
    ],
    special=SB_BOSS_SHIELD_PHASE,
    boss_shield_pct=0.2, boss_shield_regen=0.05, boss_charge=5)

print("Enemy 에셋 완료")

# ════════════════════════════════════════════════════════════════════════════
# ActEnemyPool 에셋 생성
# ════════════════════════════════════════════════════════════════════════════
print("=== ActEnemyPool 에셋 생성 ===")

# 기존 적 GUID (기존 .meta에서 확인)
GUID_GOBLIN  = "3e7a9f2b1c4d5e6f7a8b9c0d1e2f3a4b"
GUID_WOLF    = "057f28d7041a4a8db76f16bfc43bd0d0"
GUID_OGRE    = "4f8b0c3d2e5f6a7b8c9d0e1f2a3b4c5d"
GUID_SHAMAN  = "5a9c1d4e3f6a7b8c9d0e1f2a3b4c5d6e"
GUID_BOSS_ACT0_A = "281a0761a2f8e7d4ca00b047638692dd"
GUID_BOSS_ACT0_B = "c4217fef2d2d15c44b4538a2d82c94b5"
GUID_BOSS_ACT0_C = "d0296a90550fd634b8aaf4d6ec1aa8d2"

pool_asset("ActEnemyPool_Act1",
    combat_guids=[GUID_GOBLIN, GUID_WOLF, G_A1_GOBLIN_ARCHER, G_A1_MUSHROOM, G_A1_TREANT, G_A1_KOBOLD],
    elite_guids=[GUID_OGRE, G_A1_WOLFLEADER, GUID_SHAMAN],
    boss_guids=[GUID_BOSS_ACT0_A, GUID_BOSS_ACT0_B, G_A1_BOSS])

pool_asset("ActEnemyPool_Act2",
    combat_guids=[G_A2_LIZARDMAN, G_A2_FIREBAT, G_A2_LAVASLIME, G_A2_DRAKE, G_A2_DRAGON_SORC],
    elite_guids=[G_A2_FIREGOLEM, G_A2_DRAGONKNIGHT],
    boss_guids=[G_A2_BOSS])

pool_asset("ActEnemyPool_Act3",
    combat_guids=[G_A3_SKELETON, G_A3_ZOMBIE, G_A3_GHOST, G_A3_WRAITH, G_A3_POSSESSED],
    elite_guids=[G_A3_LICH, G_A3_DARKKNIGHT],
    boss_guids=[G_A3_BOSS])

print("Pool 에셋 완료")
print("\n=== 모든 에셋 생성 완료 ===")
