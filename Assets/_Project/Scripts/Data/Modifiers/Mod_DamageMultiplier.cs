using UnityEngine;

namespace Match3.Data
{
    [CreateAssetMenu(menuName = "Match3/Modifiers/DamageMultiplier")]
    public class Mod_DamageMultiplier : SkillModifierData
    {
        public float Multiplier = 1.5f;

        public override void Apply(ref ComputedSkill result, CombatContext ctx)
            => result.DamageMultiplier *= Multiplier;
    }
}
