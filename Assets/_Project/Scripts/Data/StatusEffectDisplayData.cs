using UnityEngine;

namespace Match3.Data
{
    [CreateAssetMenu(fileName = "StatusEffect_New", menuName = "Match3/HUD/StatusEffectDisplay")]
    public class StatusEffectDisplayData : ScriptableObject
    {
        public StatusEffectType Type;
        public Sprite           Icon;
        public string           TitleKey;
        public string           BodyKey;
    }
}
