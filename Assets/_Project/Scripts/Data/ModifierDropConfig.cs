using UnityEngine;

namespace Match3.Data
{
    [CreateAssetMenu(menuName = "Match3/ModifierDropConfig")]
    public class ModifierDropConfig : ScriptableObject
    {
        [Tooltip("Common 기본 가중치")]
        public float CommonWeight    = 90f;
        [Tooltip("Rare 기본 가중치")]
        public float RareWeight      = 10f;
        [Tooltip("같은 카테고리 모디파이어 1개 보유당 추가 가중치 (수익 체감)")]
        public float TagBonusPerStack = 0.5f;
    }
}
