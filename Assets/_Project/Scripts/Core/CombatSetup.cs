using Match3.Data;

namespace Match3.Core
{
    // UI(GameFlowController)가 씬 전환 전 적 데이터를 여기 저장,
    // CombatManager가 Start()에서 꺼내 사용 — 순환 참조 없이 연결
    public static class CombatSetup
    {
        public static EnemyData PendingEnemy    { get; set; }
        public static NodeType  PendingNodeType { get; set; } = NodeType.Combat;

        // 렐릭 효과 중 전투 시스템이 필요한 값 (Match3.Combat이 Roguelike 참조 불가로 브릿지)
        public static int StartShieldBonus { get; set; }
        public static int SwapBonus        { get; set; }
        public static int PoisonOnHitBonus { get; set; }
    }
}
