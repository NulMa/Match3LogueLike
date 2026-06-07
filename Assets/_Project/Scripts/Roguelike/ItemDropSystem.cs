using System.Collections.Generic;
using Match3.Combat;
using Match3.Data;
using UnityEngine;

namespace Match3.Roguelike
{
    // 모디파이어 드롭 가중치 픽 전담. ModifierRewardUI · NodeOverlayManager가 호출.
    // 태그 시너지: RunState에서 보유 모디파이어 태그를 읽어 동일 태그 가중치 증가.
    public static class ItemDropSystem
    {
        // 스킬 카테고리에 맞는 모디파이어 count개 뽑기 (태그 시너지 가중치 적용)
        public static List<SkillModifierData> PickModifiers(
            SkillData targetSkill,
            ModifierLibrary library,
            ModifierDropConfig config,
            int count)
        {
            var pool = BuildPool(targetSkill, library);
            return PickWeighted(pool, config, count);
        }

        // 시드 기반 결정론적 픽 (휴식처 노드용)
        public static List<SkillModifierData> PickModifiersSeeded(
            SkillData targetSkill,
            ModifierLibrary library,
            int count,
            int seed)
        {
            var pool = BuildPool(targetSkill, library);
            var copy = new List<SkillModifierData>(pool);
            var rng  = new System.Random(seed);
            for (int i = copy.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (copy[i], copy[j]) = (copy[j], copy[i]);
            }
            int take = Mathf.Min(count, copy.Count);
            return copy.GetRange(0, take);
        }

        // ── Pool 구성 ─────────────────────────────────────────────────────

        private static List<SkillModifierData> BuildPool(SkillData skill, ModifierLibrary library)
        {
            var flag   = ToFlags(skill.Category);
            var result = new List<SkillModifierData>();
            if (library == null) return result;
            foreach (var mod in library.AllModifiers)
                if (mod != null && (mod.ApplicableTo & flag) != 0)
                    result.Add(mod);
            return result;
        }

        // ── 가중치 픽 ─────────────────────────────────────────────────────

        private static List<SkillModifierData> PickWeighted(
            List<SkillModifierData> pool,
            ModifierDropConfig config,
            int count)
        {
            return WeightedPicker.PickWithoutReplacement(
                pool,
                count,
                item => GetModifierWeight(item, config),
                max => Random.Range(0f, max));
        }

        public static float GetModifierWeight(SkillModifierData mod, ModifierDropConfig config)
        {
            if (mod == null) return 0f;
            float weight = BaseWeight(mod.Rarity, config) + TagBonus(mod, config);
            return Mathf.Max(0f, weight);
        }

        private static float BaseWeight(ModifierRarity rarity, ModifierDropConfig config) => rarity switch
        {
            ModifierRarity.Rare => config != null ? config.RareWeight  : 10f,
            _                   => config != null ? config.CommonWeight : 90f,
        };

        // 보유한 모든 스킬의 모디파이어 중 같은 BuildTag 수만큼 소폭 증가 (None 태그 미적용)
        private static float TagBonus(SkillModifierData mod, ModifierDropConfig config)
        {
            if (config == null || mod.Tag == BuildTag.None) return 0f;

            // RunManager.PlayerSkills + RunState.UnlockedSkills (중복 제거)
            var allSkills = new List<SkillData>(RunManager.PlayerSkills);
            foreach (var s in RunState.UnlockedSkills)
                if (!allSkills.Contains(s)) allSkills.Add(s);

            int matchCount = 0;
            foreach (var skill in allSkills)
                foreach (var owned in RunState.GetModifiers(skill))
                    if (owned != null && owned.Tag == mod.Tag) matchCount++;

            return matchCount * config.TagBonusPerStack;
        }

        // ── 유틸 ──────────────────────────────────────────────────────────

        private static SkillCategoryFlags ToFlags(SkillCategory cat) => cat switch
        {
            SkillCategory.Attack  => SkillCategoryFlags.Attack,
            SkillCategory.Defense => SkillCategoryFlags.Defense,
            SkillCategory.Heal    => SkillCategoryFlags.Heal,
            SkillCategory.Debuff  => SkillCategoryFlags.Debuff,
            SkillCategory.Buff    => SkillCategoryFlags.Buff,
            _                     => SkillCategoryFlags.None,
        };
    }

    public static class RelicDropSystem
    {
        private const float DefaultCommonWeight = 80f;
        private const float DefaultRareWeight = 20f;
        private const float DefaultCursedWeight = 0f;

        public static RelicData[] ResolveRelicPool(RelicLibrary library)
        {
            if (library != null && library.Relics != null && library.Relics.Length > 0)
                return library.Relics;
            library = Resources.Load<RelicLibrary>("RelicLibrary");
            if (library != null && library.Relics != null && library.Relics.Length > 0)
                return library.Relics;
            return Resources.LoadAll<RelicData>("Relics");
        }

        public static RelicData[] PickRelicsSeeded(
            IReadOnlyList<RelicData> pool,
            int count,
            int seed,
            RelicDropConfig config = null,
            bool includeCursed = false)
        {
            var remaining = BuildAvailablePool(pool, includeCursed);
            var rng = new System.Random(seed);
            return WeightedPicker.PickWithoutReplacement(
                remaining,
                count,
                item => GetRelicWeight(item, config),
                max => (float)(rng.NextDouble() * max)).ToArray();
        }

        public static float GetRelicWeight(RelicData relic, RelicDropConfig config)
        {
            if (relic == null) return 0f;
            float weight = relic.Rarity switch
            {
                RelicRarity.Rare => config != null ? config.RareWeight : DefaultRareWeight,
                RelicRarity.Cursed => config != null ? config.CursedWeight : DefaultCursedWeight,
                _ => config != null ? config.CommonWeight : DefaultCommonWeight,
            };
            return Mathf.Max(0f, weight);
        }

        private static List<RelicData> BuildAvailablePool(IReadOnlyList<RelicData> pool, bool includeCursed)
        {
            var result = new List<RelicData>();
            if (pool == null) return result;

            var seen = new HashSet<RelicData>();
            for (int i = 0; i < pool.Count; i++)
            {
                var relic = pool[i];
                if (relic == null) continue;
                if (!seen.Add(relic)) continue;
                if (!includeCursed && relic.Rarity == RelicRarity.Cursed) continue;
                if (RelicManager.HasRelic(relic)) continue;
                result.Add(relic);
            }

            return result;
        }

    }

    internal static class WeightedPicker
    {
        public static List<T> PickWithoutReplacement<T>(
            IReadOnlyList<T> pool,
            int count,
            System.Func<T, float> getWeight,
            System.Func<float, float> roll)
        {
            var remaining = pool != null ? new List<T>(pool) : new List<T>();
            var result = new List<T>();
            int take = Mathf.Min(Mathf.Max(0, count), remaining.Count);

            for (int i = 0; i < take; i++)
            {
                var picked = PickOne(remaining, getWeight, roll);
                result.Add(picked);
                remaining.Remove(picked);
            }

            return result;
        }

        private static T PickOne<T>(
            IReadOnlyList<T> pool,
            System.Func<T, float> getWeight,
            System.Func<float, float> roll)
        {
            float total = 0f;
            for (int i = 0; i < pool.Count; i++)
                total += getWeight(pool[i]);

            if (total <= 0f)
                return pool[0];

            float pickedRoll = roll(total);
            float acc = 0f;
            for (int i = 0; i < pool.Count; i++)
            {
                acc += getWeight(pool[i]);
                if (pickedRoll <= acc)
                    return pool[i];
            }

            return pool[pool.Count - 1];
        }
    }

    public static class SkillRewardSystem
    {
        public static SkillData[] PickUnlockCandidatesSeeded(
            IReadOnlyList<SkillData> pool,
            IReadOnlyList<SkillData> ownedSkills,
            IReadOnlyList<SkillData> unlockedSkills,
            int count,
            int seed)
        {
            var remaining = BuildUnlockCandidatePool(pool, ownedSkills, unlockedSkills);
            int take = Mathf.Min(Mathf.Max(0, count), remaining.Count);
            var result = new SkillData[take];
            var rng = new System.Random(seed);

            for (int i = remaining.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (remaining[i], remaining[j]) = (remaining[j], remaining[i]);
            }

            for (int i = 0; i < take; i++)
                result[i] = remaining[i];

            return result;
        }

        private static List<SkillData> BuildUnlockCandidatePool(
            IReadOnlyList<SkillData> pool,
            IReadOnlyList<SkillData> ownedSkills,
            IReadOnlyList<SkillData> unlockedSkills)
        {
            var result = new List<SkillData>();
            if (pool == null) return result;

            var excluded = new HashSet<SkillData>();
            AddAll(excluded, ownedSkills);
            AddAll(excluded, unlockedSkills);
            var seen = new HashSet<SkillData>();

            for (int i = 0; i < pool.Count; i++)
            {
                var skill = pool[i];
                if (skill == null) continue;
                if (!seen.Add(skill)) continue;
                if (excluded.Contains(skill)) continue;
                result.Add(skill);
            }

            return result;
        }

        private static void AddAll(HashSet<SkillData> target, IReadOnlyList<SkillData> source)
        {
            if (target == null || source == null) return;
            for (int i = 0; i < source.Count; i++)
                if (source[i] != null)
                    target.Add(source[i]);
        }
    }
}
