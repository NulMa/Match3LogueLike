using Match3.Data;

namespace Match3.Core
{
    // 적 다음 행동 예고. Actions[0] = 주 행동, Actions[1] = 보조 행동(콤보, optional)
    public struct EnemyCountdownChangedEvent
    {
        public EnemyActionData[] Actions;
        public int DisplayAttackValue; // 약화 적용 후 실제 표시할 공격력 (0 = 표시 안함)
    }
}
