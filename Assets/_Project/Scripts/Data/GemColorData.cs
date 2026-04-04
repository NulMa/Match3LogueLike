using UnityEngine;

namespace Match3.Data
{
    [CreateAssetMenu(fileName = "GemColor_New", menuName = "Match3/GemColorData")]
    public class GemColorData : ScriptableObject
    {
        public GemColor Color;
        public Sprite Icon;
        public Sprite Symbol;       // 색맹 접근성용 심볼
        public float SpawnWeight;   // 기본 스폰 가중치 (White=0.75, 나머지=1.0)
    }
}
