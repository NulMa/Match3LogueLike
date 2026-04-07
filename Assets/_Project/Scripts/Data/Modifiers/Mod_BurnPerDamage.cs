using UnityEngine;

namespace Match3.Data
{
    // N 데미지당 화상 1스택 부여
    [CreateAssetMenu(menuName = "Match3/Modifiers/BurnPerDamage")]
    public class Mod_BurnPerDamage : SkillModifierData
    {
        public int DamagePerStack = 5; // 이 수치만큼 딜할 때마다 화상 1스택

        public override void Apply(ref ComputedSkill result, CombatContext ctx)
            => result.BurnPerDamage = DamagePerStack;
    }
}
