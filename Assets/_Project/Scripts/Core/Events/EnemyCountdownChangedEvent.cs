using Match3.Data;

namespace Match3.Core
{
    // 적 다음 행동 예고 (카운트다운 제거 — 적은 매 턴 행동)
    public struct EnemyCountdownChangedEvent
    {
        public EnemyActionType ActionType;
        public int ActionValue;
    }
}
