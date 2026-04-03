using Match3.Data;

namespace Match3.Core
{
    public struct EnemyCountdownChangedEvent
    {
        public int Countdown;
        public EnemyActionType ActionType;
        public int ActionValue;
    }
}
