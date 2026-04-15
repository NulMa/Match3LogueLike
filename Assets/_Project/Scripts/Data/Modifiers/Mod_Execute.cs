using UnityEngine;

namespace Match3.Data
{
    [CreateAssetMenu(menuName = "Match3/Modifiers/Execute")]
    public class Mod_Execute : SkillModifierData
    {
        public float Multiplier = 1.5f;

        public override void Apply(ref ComputedSkill result, CombatContext ctx)
            => result.ExecuteMultiplier = UnityEngine.Mathf.Max(result.ExecuteMultiplier, Multiplier);
    }
}
