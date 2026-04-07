using UnityEngine;

namespace Match3.Data
{
    [CreateAssetMenu(menuName = "Match3/Modifiers/ShieldMultiplier")]
    public class Mod_ShieldMultiplier : SkillModifierData
    {
        public float Multiplier = 1.5f;

        public override void Apply(ref ComputedSkill result, CombatContext ctx)
            => result.Shield = (int)(result.Shield * Multiplier);
    }
}
