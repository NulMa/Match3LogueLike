namespace Match3.Core
{
    public struct CombatStartedEvent
    {
        public int PlayerMaxHp;
        public int PlayerCurrentHp;
        public int PlayerShield;
        public int EnemyMaxHp;
        public int EnemyCurrentHp;
        public string EnemyName;
    }
}
