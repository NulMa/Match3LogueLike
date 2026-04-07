using UnityEngine;

namespace Match3.Data
{
    [CreateAssetMenu(menuName = "Match3/Modifiers/ShieldFlat")]
    public class Mod_ShieldFlat : SkillModifierData
    {
        public int Amount;

        public override void Apply(ref ComputedSkill result, CombatContext ctx)
            => result.Shield += Amount;
    }
}
