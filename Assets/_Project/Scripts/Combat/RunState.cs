using System.Collections.Generic;
using Match3.Data;

namespace Match3.Combat
{
    // 런 내 영속 상태. 씬 재로드 시에도 유지 (static).
    // Phase 1에서 RunManager로 확장 예정.
    public static class RunState
    {
        // 스킬별 누적 모디파이어 (SO 레퍼런스이므로 씬 재로드 후에도 유효)
        private static readonly Dictionary<SkillData, List<SkillModifierData>> _modifiers = new();

        // 전투 보상으로 해금된 추가 스킬
        private static readonly List<SkillData> _unlockedSkills = new();

        public static IReadOnlyList<SkillData> UnlockedSkills => _unlockedSkills;

        public static IReadOnlyList<SkillModifierData> GetModifiers(SkillData skill)
        {
            _modifiers.TryGetValue(skill, out var list);
            return list ?? (IReadOnlyList<SkillModifierData>)System.Array.Empty<SkillModifierData>();
        }

        public static void AddModifier(SkillData skill, SkillModifierData mod)
        {
            if (!_modifiers.ContainsKey(skill))
                _modifiers[skill] = new List<SkillModifierData>();
            _modifiers[skill].Add(mod);
        }

        public static void UnlockSkill(SkillData skill)
        {
            if (!_unlockedSkills.Contains(skill))
                _unlockedSkills.Add(skill);
        }

        public static bool IsUnlocked(SkillData skill) => _unlockedSkills.Contains(skill);

        public static void Clear()
        {
            _modifiers.Clear();
            _unlockedSkills.Clear();
        }
    }
}
