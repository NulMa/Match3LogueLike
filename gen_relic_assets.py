"""
Relic SO YAML 에셋 일괄 생성 스크립트
실행: python gen_relic_assets.py  (프로젝트 루트에서)
"""
import hashlib, os

BASE      = os.path.dirname(os.path.abspath(__file__))
RELICS_DIR = os.path.join(BASE, "Assets/Resources/Relics")
os.makedirs(RELICS_DIR, exist_ok=True)

GUID_SCRIPT = "30818d390d62e9542b673eef33203db4"  # RelicData

def guid(name): return hashlib.md5(name.encode()).hexdigest()

def write_asset(name, rarity, effect_type, value, secondary=0, target_color=0, desc="", relic_name=""):
    path = os.path.join(RELICS_DIR, name + ".asset")
    meta = path + ".meta"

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
  m_Script: {{fileID: 11500000, guid: {GUID_SCRIPT}, type: 3}}
  m_Name: {name}
  m_EditorClassIdentifier: Match3.Data::Match3.Data.RelicData
  RelicName: {relic_name}
  Description: {desc}
  Icon: {{fileID: 0}}
  Rarity: {rarity}
  EffectType: {effect_type}
  Value: {value}
  SecondaryValue: {secondary}
  TargetColor: {target_color}
"""
    with open(path, "w", encoding="utf-8") as f:
        f.write(content)

    if not os.path.exists(meta):
        g = guid(name + ".asset")
        with open(meta, "w", encoding="utf-8") as f:
            f.write(f"fileFormatVersion: 2\nguid: {g}\nNativeFormatImporter:\n  externalObjects: {{}}\n  mainObjectFileID: 11400000\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")

# RelicRarity: 0=Common, 1=Rare, 2=Cursed
# RelicEffectType (신규 포함):
#  0=MaxHpUp  1=StartShield  2=SwapsPerTurn  3=GoldPercentBonus  4=HealAfterCombat
#  5=PoisonOnHit  6=ChainBonusFlat  7=GemColorWeight  8=SwapCarryover
#  9=HealSkillBonus  10=BonusSwapInterval  11=HealAtCombatStart  12=ShopDiscount
#  13=PoisonSkillBonus  14=AttackBonusPerHit  15=GoldPerUnusedGem
#  16=LowHpDmgReduction  17=StartResourceBonus  18=SkillResourceBonus
#  19=ShieldFlatBonus  20=EnterWeakenEnemy
#  21=WeaknessImmunity  22=DotDoubleTick  23=HealOnUnblockedDmg
#  24=ChainCostReduction  25=FirstTurnCostDown
#  26=AttackBonus  27=SkillHpCost  28=CostReductionAll
# GemColor: 0=Red 1=Blue 2=Green 3=Yellow 4=Purple

print("=== Common 유물 생성 ===")

# 기존 유물은 건드리지 않음 (BoneAmulet, CopperCoin 유지)

write_asset("Relic_Common_HealingSeed",
    rarity=0, effect_type=9, value=1,
    relic_name="\uCE58\uC720\uC758 \uC528\uC559",
    desc="\uD790 \uC2A4\uD0AC \uD68C\uBCF5\uB7C9 +1.")

write_asset("Relic_Common_IronShield",
    rarity=0, effect_type=1, value=8,
    relic_name="\uCCA0\uC81C \uBC29\uD328",
    desc="\uC804\uD22C \uC2DC\uC791 \uC2DC \uBC29\uC5B4\uB9C9 +8.")

write_asset("Relic_Common_RhythmBracelet",
    rarity=0, effect_type=10, value=2,
    relic_name="\uB9AC\uB4EC \uD314\uCC0C",
    desc="2\uD134\uB9C8\uB2E4 \uC2A4\uC653 +1 \uBCF4\uB108\uC2A4.")

write_asset("Relic_Common_AdventurerPotion",
    rarity=0, effect_type=11, value=4,
    relic_name="\uBAA8\uD5D8\uAC00\uC758 \uBB3C\uC57D",
    desc="\uC804\uD22C \uC2DC\uC791 \uC2DC HP +4 \uD68C\uBCF5.")

write_asset("Relic_Common_SteelDisc",
    rarity=0, effect_type=1, value=12,
    relic_name="\uAC15\uCCA0 \uC6D0\uD310",
    desc="\uC804\uD22C \uC2DC\uC791 \uC2DC \uBC29\uC5B4\uB9C9 +12.")

write_asset("Relic_Common_TravelersPurse",
    rarity=0, effect_type=15, value=1,
    relic_name="\uC5EC\uD589\uC790\uC758 \uC9C0\uAC11",
    desc="\uD134 \uC885\uB8CC \uC2DC \uC18C\uBA78 \uBCF4\uC11D 1\uAC1C\uB2F9 \uAE08 +1.")

write_asset("Relic_Common_MerchantBadge",
    rarity=0, effect_type=12, value=12.5,
    relic_name="\uC0C1\uC778\uC758 \uBC30\uC9C0",
    desc="\uC0C1\uC810 \uAC00\uACA9 12.5% \uD560\uC778.")

write_asset("Relic_Common_SerpentFang",
    rarity=0, effect_type=13, value=1,
    relic_name="\uB3C5\uC0AC\uC758 \uC774\uBE68",
    desc="\uB3C5 \uC2A4\uD0AC \uC0AC\uC6A9 \uC2DC \uB3C5 \uC2A4\uD0DD +1.")

write_asset("Relic_Common_StrikeRune",
    rarity=0, effect_type=14, value=1,
    relic_name="\uD0C0\uACA9\uC758 \uAC01\uC778",
    desc="\uC2A4\uD0AC \uD0C0\uACA9\uB9C8\uB2E4 \uC774\uBC88 \uD134 \uACF5\uACA9\uB825 +1 \uB204\uC801.")

write_asset("Relic_Common_BattleDrum",
    rarity=0, effect_type=18, value=2,
    relic_name="\uC804\uD22C\uC758 \uBD81\uC18C\uB9AC",
    desc="\uC2A4\uD0AC \uC0AC\uC6A9 \uC2DC \uBE68\uAC15 \uC790\uC6D0 +2.")

write_asset("Relic_Common_GuardianFeather",
    rarity=0, effect_type=19, value=1,
    relic_name="\uC218\uD638\uC758 \uAE43\uD138",
    desc="\uBC29\uC5B4\uB9C9 \uD761\uC218 \uC2DC +1 \uCD94\uAC00 \uD761\uC218.")

write_asset("Relic_Common_WarStigma",
    rarity=0, effect_type=20, value=1,
    relic_name="\uC804\uC7C1\uC758 \uB099\uC778",
    desc="\uC804\uD22C \uC2DC\uC791 \uC2DC \uC801\uC5D0\uAC8C \uC57D\uD654 1\uD134 \uC801\uC6A9.")

write_asset("Relic_Common_TenacityWill",
    rarity=0, effect_type=16, value=2,
    relic_name="\uB04A\uC9C8\uAE30\uB294 \uC758\uC9C0",
    desc="HP 20% \uC774\uD558\uC77C \uB54C \uBC1B\uB294 \uD53C\uD574 -2.")

write_asset("Relic_Common_FocusCrystal",
    rarity=0, effect_type=17, value=3,
    relic_name="\uC9D1\uC911\uC758 \uC218\uC815",
    desc="\uC804\uD22C \uC2DC\uC791 \uC2DC \uB79C\uB364 1\uC0C9 \uC790\uC6D0 +3.")

print("=== Rare 유물 생성 ===")

write_asset("Relic_Rare_WeaknessImmunity",
    rarity=1, effect_type=21, value=0,
    relic_name="\uBB34\uAC10\uAC01\uC758 \uBB38\uC2E0",
    desc="\uC57D\uD654(Weakness) \uB514\uBC84\uD504\uB97C \uBB34\uC2DC\uD55C\uB2E4.")

write_asset("Relic_Rare_RedLens",
    rarity=1, effect_type=7, value=25, target_color=0,
    relic_name="\uBD89\uC740 \uB80C\uC988",
    desc="\uBE68\uAC15 \uBCF4\uC11D \uC2A4\uD3F0 \uAC00\uC911\uCE58 +25.")

write_asset("Relic_Rare_BlueLens",
    rarity=1, effect_type=7, value=25, target_color=1,
    relic_name="\uD30C\uB780 \uB80C\uC988",
    desc="\uD30C\uB791 \uBCF4\uC11D \uC2A4\uD3F0 \uAC00\uC911\uCE58 +25.")

write_asset("Relic_Rare_GreenLens",
    rarity=1, effect_type=7, value=25, target_color=2,
    relic_name="\uCD08\uB85D \uB80C\uC988",
    desc="\uCD08\uB85D \uBCF4\uC11D \uC2A4\uD3F0 \uAC00\uC911\uCE58 +25.")

write_asset("Relic_Rare_YellowLens",
    rarity=1, effect_type=7, value=25, target_color=3,
    relic_name="\uB178\uB780 \uB80C\uC988",
    desc="\uB178\uB780 \uBCF4\uC11D \uC2A4\uD3F0 \uAC00\uC911\uCE58 +25.")

write_asset("Relic_Rare_PurpleLens",
    rarity=1, effect_type=7, value=25, target_color=4,
    relic_name="\uBCF4\uB77C \uB80C\uC988",
    desc="\uBCF4\uB77C \uBCF4\uC11D \uC2A4\uD3F0 \uAC00\uC911\uCE58 +25.")

write_asset("Relic_Rare_InertiaRing",
    rarity=1, effect_type=8, value=0, secondary=3,
    relic_name="\uAD00\uC131\uC758 \uBC18\uC9C0",
    desc="\uBBF8\uC0AC\uC6A9 \uC2A4\uC653\uC744 \uB2E4\uC74C \uD134\uC73C\uB85C \uC774\uC6D4 (\uCD5C\uB300 +3).")

write_asset("Relic_Rare_TwinHeadedSerpent",
    rarity=1, effect_type=22, value=0,
    relic_name="\uC30D\uB450\uC0AC",
    desc="\uB3C5\u00B7\uCD9C\uD61C \uD2F1 \uBC1C\uB3D9 \uC2DC \uC2A4\uD0DD 2 \uC18C\uBAA8. (ex. 15\uC2A4\uD0DD \u2192 15\uB450 +14\uB450, \uC794\uC5EC 13)")

write_asset("Relic_Rare_VampireCloak",
    rarity=1, effect_type=23, value=40,
    relic_name="\uD761\uD608 \uB9DD\uD1A0",
    desc="\uBC29\uC5B4\uB9C9\uC5D0 \uB9C9\uD788\uC9C0 \uC54A\uC740 \uD53C\uD574\uC758 40% HP \uD68C\uBCF5. \uC0AC\uB9DD \uC2DC \uBB34\uD6A8.")

write_asset("Relic_Rare_ChainBook",
    rarity=1, effect_type=24, value=3,
    relic_name="\uC5F0\uC1C4\uC758 \uC11C",
    desc="\uC5F0\uC1C4 3\uD68C \uC774\uC0C1 \uBC1C\uC0DD \uC2DC \uD574\uB2F9 \uD134 \uC2A4\uD0AC \uCF54\uC2A4\uD2B8 -1.")

write_asset("Relic_Rare_AlchemistWatch",
    rarity=1, effect_type=25, value=1,
    relic_name="\uC5F0\uAE08\uC220\uC0AC\uC758 \uC2DC\uACC4",
    desc="\uC804\uD22C \uCCAB \uD134\uC5D0\uB9CC \uBAA8\uB4E0 \uC2A4\uD0AC \uCF54\uC2A4\uD2B8 -1.")

print("=== Cursed 유물 생성 ===")

write_asset("Relic_Cursed_CursedBlade",
    rarity=2, effect_type=26, value=50, secondary=-8,
    relic_name="\uC800\uC8FC\uBC1B\uC740 \uAC80",
    desc="\uC2A4\uD0AC \uACF5\uACA9\uB825 +50%. \uC804\uD22C \uC2DC\uC791 \uC2DC HP -8.")

write_asset("Relic_Cursed_GreedEye",
    rarity=2, effect_type=3, value=80, secondary=1,
    relic_name="\uD0D0\uC695\uC758 \uB208",
    desc="\uAE08 \uD68D\uB4DD +80%. \uC2A4\uD0AC \uCF54\uC2A4\uD2B8 \uC804\uD22C \uB0B4\uB0B4 +1.")

write_asset("Relic_Cursed_DemonContract",
    rarity=2, effect_type=27, value=2, secondary=2,
    relic_name="\uC545\uB9C8\uC758 \uACC4\uC57D",
    desc="\uC2A4\uD0AC \uC0AC\uC6A9 \uC2DC HP -2. \uD574\uB2F9 \uC2A4\uD0AC \uD6A8\uACFC \xD72.")

write_asset("Relic_Cursed_VoidRing",
    rarity=2, effect_type=28, value=1, secondary=-30,
    relic_name="\uACF5\uD5C8\uC758 \uBC18\uC9C0",
    desc="\uBAA8\uB4E0 \uC2A4\uD0AC \uCF54\uC2A4\uD2B8 -1 (\uCD5C\uC18C 1). \uCD5C\uB300 HP -30.")

print("\n=== 완료: Common 14 + Rare 10 + Cursed 4 = 신규 28개 생성 ===")
print("(기존 유지: BoneAmulet, CopperCoin, BloodCrystal, VoidStone)")
