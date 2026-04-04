using UnityEngine;

namespace Match3.Data
{
    [CreateAssetMenu(fileName = "EnemyAction_New", menuName = "Match3/EnemyActionData")]
    public class EnemyActionData : ScriptableObject
    {
        public EnemyActionType ActionType;
        public string ActionDescription;
        public Sprite ActionIcon;
        public int Value;
        public bool IsSpecial;  // true면 단독 사용만 (Phase 1: Effects[] 조합으로 확장 예정)
    }
}
