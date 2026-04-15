using UnityEngine;

namespace Match3.Data
{
    [CreateAssetMenu(menuName = "Match3/Modifiers/ShieldPersist")]
    public class Mod_ShieldPersist : SkillModifierData
    {
        public override void Apply(ref ComputedSkill result, CombatContext ctx)
            => result.ShieldPersist = true;
    }
}
