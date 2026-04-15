using UnityEngine;

namespace Match3.Data
{
    [CreateAssetMenu(menuName = "Match3/Modifiers/WeaknessDuration")]
    public class Mod_WeaknessDuration : SkillModifierData
    {
        public int Amount;

        public override void Apply(ref ComputedSkill result, CombatContext ctx)
            => result.WeaknessDuration += Amount;
    }
}
