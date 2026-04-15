using UnityEngine;

namespace Match3.Data
{
    [CreateAssetMenu(menuName = "Match3/Modifiers/ResourceReturn")]
    public class Mod_ResourceReturn : SkillModifierData
    {
        public int Amount;

        public override void Apply(ref ComputedSkill result, CombatContext ctx)
            => result.ResourceReturn += Amount;
    }
}
