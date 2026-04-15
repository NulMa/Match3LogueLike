using UnityEngine;

namespace Match3.Data
{
    [CreateAssetMenu(menuName = "Match3/Modifiers/ShieldOnBuff")]
    public class Mod_ShieldOnBuff : SkillModifierData
    {
        public int Amount;

        public override void Apply(ref ComputedSkill result, CombatContext ctx)
            => result.ShieldOnBuff += Amount;
    }
}
