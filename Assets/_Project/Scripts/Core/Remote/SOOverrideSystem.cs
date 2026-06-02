using System;
using System.Collections.Generic;
using Match3.Data;
using Newtonsoft.Json;
using UnityEngine;

namespace Match3.Core.Remote
{
    public sealed class SOOverrideSystem
    {
        public int ApplyShopConfigJson(string json, ShopConfig config)
        {
            if (!RemoteDataService.TryParse(json, out ShopConfigOverrideDocument document, out _))
            {
                return 0;
            }

            return ApplyShopConfigOverride(document, config);
        }

        public int ApplyShopConfigOverride(ShopConfigOverrideDocument document, ShopConfig config)
        {
            if (!IsValidShopConfigOverrideDocument(document) || config == null)
            {
                return 0;
            }

            int applied = 0;
            applied += ApplyInt(document.SkillPrice, value => config.SkillPrice = Mathf.Max(1, value));
            applied += ApplyInt(document.RareSkillPrice, value => config.RareSkillPrice = Mathf.Max(1, value));
            applied += ApplyInt(document.RelicPrice, value => config.RelicPrice = Mathf.Max(1, value));
            applied += ApplyInt(document.RareRelicPrice, value => config.RareRelicPrice = Mathf.Max(1, value));
            applied += ApplyInt(document.PotionPrice, value => config.PotionPrice = Mathf.Max(1, value));
            applied += ApplyInt(document.PotionHealPercent, value => config.PotionHealPercent = Mathf.Clamp(value, 0, 100));
            applied += ApplyInt(document.SkillCount, value => config.SkillCount = Mathf.Max(0, value));
            applied += ApplyInt(document.RelicCount, value => config.RelicCount = Mathf.Max(0, value));
            return applied;
        }

        public int ApplyDropConfigJson(string json, ModifierDropConfig modifierConfig, RelicDropConfig relicConfig)
        {
            if (!RemoteDataService.TryParse(json, out DropConfigOverrideDocument document, out _))
            {
                return 0;
            }

            return ApplyDropConfigOverride(document, modifierConfig, relicConfig);
        }

        public int ApplyDropConfigOverride(
            DropConfigOverrideDocument document,
            ModifierDropConfig modifierConfig,
            RelicDropConfig relicConfig)
        {
            if (!IsValidDropConfigOverrideDocument(document))
            {
                return 0;
            }

            int applied = 0;
            if (modifierConfig != null && document.Modifier != null)
            {
                applied += ApplyInt(document.Modifier.ModifierChoiceCount, value => modifierConfig.ModifierChoiceCount = Mathf.Max(0, value));
                applied += ApplyInt(document.Modifier.UnlockSkillChoiceCount, value => modifierConfig.UnlockSkillChoiceCount = Mathf.Max(0, value));
                applied += ApplyFloat(document.Modifier.CommonWeight, value => modifierConfig.CommonWeight = Mathf.Max(0f, value));
                applied += ApplyFloat(document.Modifier.RareWeight, value => modifierConfig.RareWeight = Mathf.Max(0f, value));
                applied += ApplyFloat(document.Modifier.TagBonusPerStack, value => modifierConfig.TagBonusPerStack = Mathf.Max(0f, value));
            }

            if (relicConfig != null && document.Relic != null)
            {
                applied += ApplyInt(document.Relic.RewardChoiceCount, value => relicConfig.RewardChoiceCount = Mathf.Max(0, value));
                applied += ApplyFloat(document.Relic.CommonWeight, value => relicConfig.CommonWeight = Mathf.Max(0f, value));
                applied += ApplyFloat(document.Relic.RareWeight, value => relicConfig.RareWeight = Mathf.Max(0f, value));
                applied += ApplyFloat(document.Relic.CursedWeight, value => relicConfig.CursedWeight = Mathf.Max(0f, value));
            }

            return applied;
        }

        public int ApplySkillJson(string json, IEnumerable<SkillData> skills)
        {
            if (!RemoteDataService.TryParse(json, out SkillBalanceOverrideDocument document, out _))
            {
                return 0;
            }

            return ApplySkillOverrides(document, skills);
        }

        public int ApplySkillOverrides(SkillBalanceOverrideDocument document, IEnumerable<SkillData> skills)
        {
            if (!IsValidSkillOverrideDocument(document) || skills == null)
            {
                return 0;
            }

            var lookup = new Dictionary<string, SkillData>(StringComparer.Ordinal);
            foreach (var skill in skills)
            {
                if (skill == null)
                {
                    continue;
                }

                RegisterSkill(lookup, skill.name, skill);
                RegisterSkill(lookup, skill.SkillName, skill);
            }

            int applied = 0;
            foreach (var item in document.Skills)
            {
                if (item == null || string.IsNullOrWhiteSpace(item.Id))
                {
                    continue;
                }

                if (!lookup.TryGetValue(item.Id, out var skill))
                {
                    continue;
                }

                applied += ApplySkillOverride(skill, item);
            }

            return applied;
        }

        public int ApplyRelicJson(string json, IEnumerable<RelicData> relics)
        {
            if (!RemoteDataService.TryParse(json, out RelicBalanceOverrideDocument document, out _))
            {
                return 0;
            }

            return ApplyRelicOverrides(document, relics);
        }

        public int ApplyRelicOverrides(RelicBalanceOverrideDocument document, IEnumerable<RelicData> relics)
        {
            if (!IsValidRelicOverrideDocument(document) || relics == null)
            {
                return 0;
            }

            var lookup = new Dictionary<string, RelicData>(StringComparer.Ordinal);
            foreach (var relic in relics)
            {
                if (relic == null)
                {
                    continue;
                }

                RegisterRelic(lookup, relic.name, relic);
                RegisterRelic(lookup, relic.RelicName, relic);
            }

            int applied = 0;
            foreach (var item in document.Relics)
            {
                if (item == null || string.IsNullOrWhiteSpace(item.Id))
                {
                    continue;
                }

                if (!lookup.TryGetValue(item.Id, out var relic))
                {
                    continue;
                }

                applied += ApplyRelicOverride(relic, item);
            }

            return applied;
        }

        public int ApplyEnemyJson(string json, IEnumerable<EnemyData> enemies)
        {
            if (!RemoteDataService.TryParse(json, out EnemyBalanceOverrideDocument document, out _))
            {
                return 0;
            }

            return ApplyEnemyOverrides(document, enemies);
        }

        public int ApplyEnemyOverrides(EnemyBalanceOverrideDocument document, IEnumerable<EnemyData> enemies)
        {
            if (!IsValidEnemyOverrideDocument(document) || enemies == null)
            {
                return 0;
            }

            var lookup = new Dictionary<string, EnemyData>(StringComparer.Ordinal);
            foreach (var enemy in enemies)
            {
                if (enemy == null)
                {
                    continue;
                }

                RegisterEnemy(lookup, enemy.name, enemy);
                RegisterEnemy(lookup, enemy.EnemyName, enemy);
            }

            int applied = 0;
            foreach (var item in document.Enemies)
            {
                if (item == null || string.IsNullOrWhiteSpace(item.Id))
                {
                    continue;
                }

                if (!lookup.TryGetValue(item.Id, out var enemy))
                {
                    continue;
                }

                applied += ApplyEnemyOverride(enemy, item);
            }

            return applied;
        }

        public static bool IsValidEnemyOverrideDocument(EnemyBalanceOverrideDocument document)
        {
            return document != null
                && !string.IsNullOrWhiteSpace(document.Version)
                && document.Enemies != null;
        }

        public static bool IsValidShopConfigOverrideDocument(ShopConfigOverrideDocument document)
        {
            return document != null
                && !string.IsNullOrWhiteSpace(document.Version);
        }

        public static bool IsValidDropConfigOverrideDocument(DropConfigOverrideDocument document)
        {
            return document != null
                && !string.IsNullOrWhiteSpace(document.Version);
        }

        public static bool IsValidSkillOverrideDocument(SkillBalanceOverrideDocument document)
        {
            return document != null
                && !string.IsNullOrWhiteSpace(document.Version)
                && document.Skills != null;
        }

        public static bool IsValidRelicOverrideDocument(RelicBalanceOverrideDocument document)
        {
            return document != null
                && !string.IsNullOrWhiteSpace(document.Version)
                && document.Relics != null;
        }

        private static int ApplyInt(int? value, Action<int> apply)
        {
            if (!value.HasValue)
            {
                return 0;
            }

            apply(value.Value);
            return 1;
        }

        private static int ApplyFloat(float? value, Action<float> apply)
        {
            if (!value.HasValue)
            {
                return 0;
            }

            apply(value.Value);
            return 1;
        }

        private static void RegisterEnemy(Dictionary<string, EnemyData> lookup, string id, EnemyData enemy)
        {
            if (string.IsNullOrWhiteSpace(id) || lookup.ContainsKey(id))
            {
                return;
            }

            lookup.Add(id, enemy);
        }

        private static void RegisterSkill(Dictionary<string, SkillData> lookup, string id, SkillData skill)
        {
            if (string.IsNullOrWhiteSpace(id) || lookup.ContainsKey(id))
            {
                return;
            }

            lookup.Add(id, skill);
        }

        private static void RegisterRelic(Dictionary<string, RelicData> lookup, string id, RelicData relic)
        {
            if (string.IsNullOrWhiteSpace(id) || lookup.ContainsKey(id))
            {
                return;
            }

            lookup.Add(id, relic);
        }

        private static int ApplyEnemyOverride(EnemyData enemy, EnemyBalanceOverride item)
        {
            int applied = 0;
            if (item.BaseHp.HasValue)
            {
                enemy.BaseHp = Mathf.Max(1, item.BaseHp.Value);
                applied++;
            }

            if (item.GoldDrop.HasValue)
            {
                enemy.GoldDrop = Mathf.Max(0, item.GoldDrop.Value);
                applied++;
            }

            return applied;
        }

        private static int ApplySkillOverride(SkillData skill, SkillBalanceOverride item)
        {
            int applied = 0;
            applied += ApplyInt(item.BaseAttackBonus, value => skill.BaseAttackBonus = Mathf.Max(0, value));
            applied += ApplyInt(item.BaseDamage, value => skill.BaseDamage = Mathf.Max(0, value));
            applied += ApplyInt(item.BaseHits, value => skill.BaseHits = Mathf.Max(1, value));
            applied += ApplyInt(item.BaseShield, value => skill.BaseShield = Mathf.Max(0, value));
            applied += ApplyInt(item.BaseHeal, value => skill.BaseHeal = Mathf.Max(0, value));
            applied += ApplyInt(item.BasePoisonStacks, value => skill.BasePoisonStacks = Mathf.Max(0, value));
            applied += ApplyInt(item.BasePoisonDamage, value => skill.BasePoisonDamage = Mathf.Max(1, value));
            applied += ApplyInt(item.BaseBleedStacks, value => skill.BaseBleedStacks = Mathf.Max(0, value));
            applied += ApplyInt(item.BaseBleedDamage, value => skill.BaseBleedDamage = Mathf.Max(1, value));
            applied += ApplyInt(item.BaseWeaknessPercent, value => skill.BaseWeaknessPercent = Mathf.Clamp(value, 1, 100));
            applied += ApplyInt(item.BaseWeaknessDuration, value => skill.BaseWeaknessDuration = Mathf.Max(0, value));
            applied += ApplyFloat(item.WeightBonusAmount, value => skill.WeightBonusAmount = Mathf.Max(0f, value));
            applied += ApplyGemColor(item.WeightBonusColor, value => skill.WeightBonusColor = value);
            return applied;
        }

        private static int ApplyRelicOverride(RelicData relic, RelicBalanceOverride item)
        {
            int applied = 0;
            applied += ApplyRelicValue(relic, item.Value);
            applied += ApplyRelicSecondaryValue(relic, item.SecondaryValue);

            if (relic.EffectType == RelicEffectType.GemColorWeight)
            {
                applied += ApplyGemColor(item.TargetColor, value => relic.TargetColor = value);
            }

            return applied;
        }

        private static int ApplyRelicValue(RelicData relic, float? value)
        {
            if (!value.HasValue)
            {
                return 0;
            }

            switch (relic.EffectType)
            {
                case RelicEffectType.WeaknessImmunity:
                case RelicEffectType.DotDoubleTick:
                case RelicEffectType.ColorCarryover:
                case RelicEffectType.ChainBonusFlat:
                case RelicEffectType.SwapCarryover:
                    return 0;
                case RelicEffectType.BonusSwapInterval:
                    relic.Value = Mathf.Max(1f, value.Value);
                    return 1;
                case RelicEffectType.GoldPercentBonus:
                case RelicEffectType.HealAfterCombat:
                case RelicEffectType.ShopDiscount:
                case RelicEffectType.HealOnUnblockedDmg:
                case RelicEffectType.AttackBonus:
                    relic.Value = Mathf.Clamp(value.Value, 0f, 100f);
                    return 1;
                default:
                    relic.Value = Mathf.Max(0f, value.Value);
                    return 1;
            }
        }

        private static int ApplyRelicSecondaryValue(RelicData relic, float? value)
        {
            if (!value.HasValue)
            {
                return 0;
            }

            switch (relic.EffectType)
            {
                case RelicEffectType.SwapCarryover:
                case RelicEffectType.SkillHpCost:
                    relic.SecondaryValue = Mathf.Max(0f, value.Value);
                    return 1;
                default:
                    return 0;
            }
        }

        private static int ApplyGemColor(string value, Action<GemColor> apply)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return 0;
            }

            if (!Enum.TryParse(value, true, out GemColor color))
            {
                return 0;
            }

            if (!Enum.IsDefined(typeof(GemColor), color))
            {
                return 0;
            }

            apply(color);
            return 1;
        }
    }

    [Serializable]
    public sealed class EnemyBalanceOverrideDocument
    {
        [JsonProperty("version")]
        public string Version;

        [JsonProperty("schemaVersion")]
        public int? SchemaVersion;

        [JsonProperty("minAppVersion")]
        public string MinAppVersion;

        [JsonProperty("enemies")]
        public EnemyBalanceOverride[] Enemies;
    }

    [Serializable]
    public sealed class EnemyBalanceOverride
    {
        [JsonProperty("id")]
        public string Id;

        [JsonProperty("baseHp")]
        public int? BaseHp;

        [JsonProperty("goldDrop")]
        public int? GoldDrop;
    }

    [Serializable]
    public sealed class ShopConfigOverrideDocument
    {
        [JsonProperty("version")]
        public string Version;

        [JsonProperty("schemaVersion")]
        public int? SchemaVersion;

        [JsonProperty("minAppVersion")]
        public string MinAppVersion;

        [JsonProperty("skillPrice")]
        public int? SkillPrice;

        [JsonProperty("rareSkillPrice")]
        public int? RareSkillPrice;

        [JsonProperty("relicPrice")]
        public int? RelicPrice;

        [JsonProperty("rareRelicPrice")]
        public int? RareRelicPrice;

        [JsonProperty("potionPrice")]
        public int? PotionPrice;

        [JsonProperty("potionHealPercent")]
        public int? PotionHealPercent;

        [JsonProperty("skillCount")]
        public int? SkillCount;

        [JsonProperty("relicCount")]
        public int? RelicCount;
    }

    [Serializable]
    public sealed class DropConfigOverrideDocument
    {
        [JsonProperty("version")]
        public string Version;

        [JsonProperty("schemaVersion")]
        public int? SchemaVersion;

        [JsonProperty("minAppVersion")]
        public string MinAppVersion;

        [JsonProperty("modifier")]
        public ModifierDropConfigOverride Modifier;

        [JsonProperty("relic")]
        public RelicDropConfigOverride Relic;
    }

    [Serializable]
    public sealed class ModifierDropConfigOverride
    {
        [JsonProperty("modifierChoiceCount")]
        public int? ModifierChoiceCount;

        [JsonProperty("unlockSkillChoiceCount")]
        public int? UnlockSkillChoiceCount;

        [JsonProperty("commonWeight")]
        public float? CommonWeight;

        [JsonProperty("rareWeight")]
        public float? RareWeight;

        [JsonProperty("tagBonusPerStack")]
        public float? TagBonusPerStack;
    }

    [Serializable]
    public sealed class RelicDropConfigOverride
    {
        [JsonProperty("rewardChoiceCount")]
        public int? RewardChoiceCount;

        [JsonProperty("commonWeight")]
        public float? CommonWeight;

        [JsonProperty("rareWeight")]
        public float? RareWeight;

        [JsonProperty("cursedWeight")]
        public float? CursedWeight;
    }

    [Serializable]
    public sealed class SkillBalanceOverrideDocument
    {
        [JsonProperty("version")]
        public string Version;

        [JsonProperty("schemaVersion")]
        public int? SchemaVersion;

        [JsonProperty("minAppVersion")]
        public string MinAppVersion;

        [JsonProperty("skills")]
        public SkillBalanceOverride[] Skills;
    }

    [Serializable]
    public sealed class SkillBalanceOverride
    {
        [JsonProperty("id")]
        public string Id;

        [JsonProperty("baseAttackBonus")]
        public int? BaseAttackBonus;

        [JsonProperty("baseDamage")]
        public int? BaseDamage;

        [JsonProperty("baseHits")]
        public int? BaseHits;

        [JsonProperty("baseShield")]
        public int? BaseShield;

        [JsonProperty("baseHeal")]
        public int? BaseHeal;

        [JsonProperty("basePoisonStacks")]
        public int? BasePoisonStacks;

        [JsonProperty("basePoisonDamage")]
        public int? BasePoisonDamage;

        [JsonProperty("baseBleedStacks")]
        public int? BaseBleedStacks;

        [JsonProperty("baseBleedDamage")]
        public int? BaseBleedDamage;

        [JsonProperty("baseWeaknessPercent")]
        public int? BaseWeaknessPercent;

        [JsonProperty("baseWeaknessDuration")]
        public int? BaseWeaknessDuration;

        [JsonProperty("weightBonusAmount")]
        public float? WeightBonusAmount;

        [JsonProperty("weightBonusColor")]
        public string WeightBonusColor;
    }

    [Serializable]
    public sealed class RelicBalanceOverrideDocument
    {
        [JsonProperty("version")]
        public string Version;

        [JsonProperty("schemaVersion")]
        public int? SchemaVersion;

        [JsonProperty("minAppVersion")]
        public string MinAppVersion;

        [JsonProperty("relics")]
        public RelicBalanceOverride[] Relics;
    }

    [Serializable]
    public sealed class RelicBalanceOverride
    {
        [JsonProperty("id")]
        public string Id;

        [JsonProperty("value")]
        public float? Value;

        [JsonProperty("secondaryValue")]
        public float? SecondaryValue;

        [JsonProperty("targetColor")]
        public string TargetColor;
    }
}
