using UnityEngine;

namespace Match3.Data
{
    [CreateAssetMenu(menuName = "Match3/Modifiers/PoisonCleanse")]
    public class Mod_PoisonCleanse : SkillModifierData
    {
        public override void Apply(ref ComputedSkill result, CombatContext ctx)
            => result.PoisonCleanse = true;
    }
}
