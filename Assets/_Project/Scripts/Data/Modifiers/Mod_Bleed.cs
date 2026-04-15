using UnityEngine;

namespace Match3.Data
{
    [CreateAssetMenu(menuName = "Match3/Modifiers/Bleed")]
    public class Mod_Bleed : SkillModifierData
    {
        public int RawAmount = 5; // raw값 누적 (실효% = raw/(raw+100)*100)

        public override void Apply(ref ComputedSkill result, CombatContext ctx)
            => result.BleedRawPercent += RawAmount;
    }
}
