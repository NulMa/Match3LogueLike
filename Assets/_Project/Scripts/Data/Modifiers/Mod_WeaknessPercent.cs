using UnityEngine;

namespace Match3.Data
{
    [CreateAssetMenu(menuName = "Match3/Modifiers/WeaknessPercent")]
    public class Mod_WeaknessPercent : SkillModifierData
    {
        public int Amount;

        public override void Apply(ref ComputedSkill result, CombatContext ctx)
            => result.WeaknessPercent += Amount;
    }
}
