using Match3.Data;

namespace Match3.Combat
{
    public class EnemyEntity : BaseEntity
    {
        private EnemyData _data;
        private int _actionIndex;

        public EnemyData Data => _data;

        public EnemyActionData CurrentAction =>
            _data != null && _data.ActionSequence?.Length > 0
                ? _data.ActionSequence[_actionIndex % _data.ActionSequence.Length]
                : null;

        protected override void Awake() { }

        public void Initialize(EnemyData data)
        {
            _data        = data;
            _actionIndex = 0;
            SetHp(data.BaseHp);
        }

        // 행동 실행 후 다음 행동으로 순환
        public void AdvanceAction()
        {
            if (_data?.ActionSequence?.Length > 0)
                _actionIndex = (_actionIndex + 1) % _data.ActionSequence.Length;
        }
    }
}
