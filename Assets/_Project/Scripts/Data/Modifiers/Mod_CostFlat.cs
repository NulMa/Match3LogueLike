using UnityEngine;

namespace Match3.Data
{
    [CreateAssetMenu(menuName = "Match3/Modifiers/CostFlat")]
    public class Mod_CostFlat : SkillModifierData
    {
        public int Delta; // 음수 = 코스트 감소

        public override void Apply(ref ComputedSkill result, CombatContext ctx)
            => result.CostFlatDelta += Delta;
    }
}
