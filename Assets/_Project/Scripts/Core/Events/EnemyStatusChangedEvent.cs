using Match3.Data;

namespace Match3.Core
{
    // 적 상태이상 목록이 변경될 때마다 발행 (적용·틱·만료 모두 포함)
    public struct EnemyStatusChangedEvent
    {
        public StatusEffect[] ActiveEffects; // 현재 활성 상태이상 스냅샷
    }
}
