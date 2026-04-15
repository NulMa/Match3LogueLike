using UnityEngine;

namespace Match3.Data
{
    [CreateAssetMenu(menuName = "Match3/Modifiers/AttackBonusFlat")]
    public class Mod_AttackBonusFlat : SkillModifierData
    {
        public int Amount;

        public override void Apply(ref ComputedSkill result, CombatContext ctx)
            => result.AttackBonus += Amount;
    }
}
