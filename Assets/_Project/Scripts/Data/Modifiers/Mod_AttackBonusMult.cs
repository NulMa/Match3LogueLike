using UnityEngine;

namespace Match3.Data
{
    [CreateAssetMenu(menuName = "Match3/Modifiers/AttackBonusMult")]
    public class Mod_AttackBonusMult : SkillModifierData
    {
        public float Multiplier = 1.3f;

        public override void Apply(ref ComputedSkill result, CombatContext ctx)
            => result.AttackBonusMultiplier *= Multiplier;
    }
}
