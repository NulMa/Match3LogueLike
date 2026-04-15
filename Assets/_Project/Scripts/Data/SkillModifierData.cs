using UnityEngine;

namespace Match3.Data
{
    // 스킬 모디파이어 베이스 SO.
    // 네이밍 컨벤션: Mod_{SkillCategory}_{Effect}  (예: Mod_Attack_DamageFlat, Mod_Any_CostFlat)
    public abstract class SkillModifierData : ScriptableObject
    {
        public string             Description;
        public Sprite             Icon;
        public ModifierRarity     Rarity;
        public SkillCategoryFlags ApplicableTo; // 적용 가능한 스킬 카테고리 필터 (복수 지정 가능)
        public BuildTag           Tag;          // 빌드 컨셉 태그 — 시너지 가중치 기준, None이면 미적용
        public int                CostIncrease; // 스킬 코스트 증가량 (Compute에서 자동 합산)

        public abstract void Apply(ref ComputedSkill result, CombatContext ctx);
    }
}
