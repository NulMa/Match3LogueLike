using UnityEngine;

namespace Match3.Data
{
    [CreateAssetMenu(fileName = "Relic_Common_Name", menuName = "Match3/RelicData")]
    public class RelicData : ScriptableObject
    {
        public string          RelicName;
        [TextArea(2, 4)]
        public string          Description;
        public Sprite          Icon;
        public RelicRarity     Rarity;
        public RelicEffectType EffectType;
        public float           Value;
        public float           SecondaryValue; // 저주 유물 패널티 or 복합 효과 보조값
        public GemColor        TargetColor;    // GemColorWeight 유물일 때만 사용
    }
}
