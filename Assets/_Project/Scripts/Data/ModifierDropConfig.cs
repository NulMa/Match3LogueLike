using UnityEngine;

namespace Match3.Data
{
    [CreateAssetMenu(menuName = "Match3/ModifierDropConfig")]
    public class ModifierDropConfig : ScriptableObject
    {
        [Tooltip("Number of modifier choices shown after selecting a skill to upgrade.")]
        public int ModifierChoiceCount = 3;
        [Tooltip("Number of locked skill unlock choices offered after combat.")]
        public int UnlockSkillChoiceCount = 3;
        [Tooltip("Common modifier base weight")]
        public float CommonWeight = 90f;
        [Tooltip("Rare modifier base weight")]
        public float RareWeight = 10f;
        [Tooltip("Additional weight per owned modifier with the same build tag.")]
        public float TagBonusPerStack = 0.5f;
    }

    [CreateAssetMenu(menuName = "Match3/RelicDropConfig")]
    public class RelicDropConfig : ScriptableObject
    {
        [Tooltip("Number of relic reward choices shown after elite or boss combat.")]
        public int RewardChoiceCount = 3;
        [Tooltip("Common relic base weight")]
        public float CommonWeight = 80f;
        [Tooltip("Rare relic base weight")]
        public float RareWeight = 20f;
        [Tooltip("Cursed relic base weight. Standard rewards keep cursed relics excluded unless explicitly requested.")]
        public float CursedWeight = 0f;
    }
}
