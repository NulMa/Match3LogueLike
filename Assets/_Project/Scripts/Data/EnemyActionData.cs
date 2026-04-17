using UnityEngine;

namespace Match3.Data
{
    [CreateAssetMenu(fileName = "EnemyAction_New", menuName = "Match3/EnemyActionData")]
    public class EnemyActionData : ScriptableObject
    {
        public EnemyActionType ActionType;
        public string ActionDescription;
        public Sprite ActionIcon;
        public int Value;          // 주 수치 (공격력, 회복량, SealGemColor 시 GemColor int 등)
        public int SecondaryValue; // 부가 수치 (SealGemColor 지속 턴, Buff 배율 % 등)
        public bool IsSpecial;     // true면 단독 사용만 (Phase 1: Effects[] 조합으로 확장 예정)
        public EnemyActionData SubAction; // 콤보 보조 행동 (null = 단일 행동)
    }
}
