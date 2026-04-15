using UnityEngine;

namespace Match3.Data
{
    [CreateAssetMenu(menuName = "Match3/Modifiers/DoubleHeal")]
    public class Mod_DoubleHeal : SkillModifierData
    {
        public float Chance = 0.10f; // 0~1

        public override void Apply(ref ComputedSkill result, CombatContext ctx)
            => result.DoubleHealChance += Chance;
    }
}
