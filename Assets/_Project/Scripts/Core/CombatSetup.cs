using Match3.Data;

namespace Match3.Core
{
    // UI(GameFlowController)가 씬 전환 전 적 데이터를 여기 저장,
    // CombatManager가 Start()에서 꺼내 사용 — 순환 참조 없이 연결
    public static class CombatSetup
    {
        public static EnemyData PendingEnemy { get; set; }
    }
}
