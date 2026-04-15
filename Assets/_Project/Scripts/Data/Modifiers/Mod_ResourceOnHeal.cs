using UnityEngine;

namespace Match3.Data
{
    [CreateAssetMenu(menuName = "Match3/Modifiers/ResourceOnHeal")]
    public class Mod_ResourceOnHeal : SkillModifierData
    {
        public int Amount;

        public override void Apply(ref ComputedSkill result, CombatContext ctx)
            => result.ResourceOnHeal += Amount;
    }
}
