using UnityEngine;

namespace Match3.Data
{
    [CreateAssetMenu(menuName = "Match3/Modifiers/ComboBonus")]
    public class Mod_ComboBonus : SkillModifierData
    {
        public float Percent = 0.20f; // 0~1

        public override void Apply(ref ComputedSkill result, CombatContext ctx)
            => result.ComboBonus += Percent;
    }
}
