namespace Match3.Data
{
    // Apply() 호출 시 전달되는 전투 상태 스냅샷 (조건부 모디파이어용)
    public struct CombatContext
    {
        public int PlayerCurrentHp;
        public int PlayerMaxHp;
        public int EnemyCurrentHp;
        public int EnemyMaxHp;
    }
}
