using UnityEngine;

namespace Match3.Data
{
    [CreateAssetMenu(menuName = "Match3/Modifiers/SwapOnUse")]
    public class Mod_SwapOnUse : SkillModifierData
    {
        public int Amount;

        public override void Apply(ref ComputedSkill result, CombatContext ctx)
            => result.SwapOnUse += Amount;
    }
}
