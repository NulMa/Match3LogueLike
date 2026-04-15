using System.Collections.Generic;
using Match3.Data;

namespace Match3.Combat
{
    // 런 중 플레이어가 보유한 스킬 1개. 런 종료 시 버림.
    public class SkillInstance
    {
        public SkillData                         Base      { get; }
        public IReadOnlyList<SkillModifierData>  Modifiers => _modifiers;

        private readonly List<SkillModifierData> _modifiers = new();

        public SkillInstance(SkillData data) { Base = data; }

        public void AddModifier(SkillModifierData mod) => _modifiers.Add(mod);

        public ComputedSkill Compute(CombatContext ctx = default)
        {
            var result = new ComputedSkill
            {
                AttackBonus             = Base.BaseAttackBonus,
                Damage                  = Base.BaseDamage,
                Hits                    = Base.BaseHits > 0 ? Base.BaseHits : 1,
                Shield                  = Base.BaseShield,
                Heal                    = Base.BaseHeal,
                CostScale               = 1f,
                DamageMultiplier        = 1f,
                HealMultiplier          = 1f,
                AttackBonusMultiplier   = 1f,
                PoisonStacks            = Base.BasePoisonStacks,
                PoisonDamage            = Base.BasePoisonDamage > 0 ? Base.BasePoisonDamage : 1,
                BleedStacks             = Base.BaseBleedStacks,
                BleedDamage             = Base.BaseBleedDamage  > 0 ? Base.BaseBleedDamage  : 1,
                WeaknessPercent         = Base.BaseWeaknessPercent > 0 ? Base.BaseWeaknessPercent : 20,
                WeaknessDuration        = Base.BaseWeaknessDuration,
            };

            foreach (var mod in _modifiers)
            {
                if (mod == null) continue;
                result.CostFlatDelta += mod.CostIncrease;
                mod.Apply(ref result, ctx);
            }

            result.Damage      = (int)(result.Damage      * result.DamageMultiplier);
            result.Heal        = (int)(result.Heal        * result.HealMultiplier);
            result.AttackBonus = (int)(result.AttackBonus * result.AttackBonusMultiplier);
            return result;
        }
    }
}
