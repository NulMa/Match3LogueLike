using UnityEngine;

namespace Match3.Data
{
    [CreateAssetMenu(menuName = "Match3/Modifiers/WeaknessStrike")]
    public class Mod_WeaknessStrike : SkillModifierData
    {
        public override void Apply(ref ComputedSkill result, CombatContext ctx)
            => result.WeaknessStrike = true;
    }
}
