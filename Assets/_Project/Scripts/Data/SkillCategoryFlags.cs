using System;

namespace Match3.Data
{
    // SkillModifierData.ApplicableTo 전용 플래그 (SkillData.Category와 별개)
    [Flags]
    public enum SkillCategoryFlags
    {
        None    = 0,
        Attack  = 1 << 0,
        Defense = 1 << 1,
        Heal    = 1 << 2,
        Debuff  = 1 << 3,
        Buff    = 1 << 4,
        Any     = ~0,
    }
}
