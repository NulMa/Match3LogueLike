using Match3.Data;

namespace Match3.Combat
{
    public class EnemyEntity : BaseEntity
    {
        private EnemyData _data;
        private int _actionIndex;
        private int _countdown;

        public EnemyData Data => _data;
        public int Countdown => _countdown;
        public bool IsActionReady => _countdown <= 0;

        public EnemyActionData CurrentAction =>
            _data != null && _data.ActionSequence?.Length > 0
                ? _data.ActionSequence[_actionIndex % _data.ActionSequence.Length]
                : null;

        // Awake는 데이터가 없을 때 호출되므로 hp 초기화는 Initialize에서
        protected override void Awake() { }

        public void Initialize(EnemyData data)
        {
            _data         = data;
            _actionIndex  = 0;
            SetHp(data.BaseHp);
            ResetCountdown();
        }

        // 플레이어 턴 종료 후 호출
        public void TickCountdown()
        {
            _countdown--;
        }

        // 행동 실행 후 다음 행동으로 진행
        public void AdvanceAction()
        {
            _actionIndex = (_actionIndex + 1) % _data.ActionSequence.Length;
            ResetCountdown();
        }

        private void ResetCountdown()
        {
            _countdown = CurrentAction?.CountdownTurns ?? 1;
        }
    }
}
