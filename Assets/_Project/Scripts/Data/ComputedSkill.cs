namespace Match3.Data
{
    public struct ComputedSkill
    {
        public int   Damage;
        public int   Hits;
        public int   Shield;
        public int   Heal;
        public float CostScale;        // 코스트 전체 배율 (기본 1.0)
        public int   CostFlatDelta;    // 코스트 플랫 증감 (음수=감소)
        public float DamageMultiplier; // 누적 딜 배율 (기본 1.0, Compute 마지막에 적용)
        public int   BurnPerDamage;    // N딜마다 화상 1스택 (0=없음)

        // 상태이상 적용 (스킬 발동 시 대상에게 부여)
        public int   AttackBonus;      // 이번 턴 공격력 플랫 증가 (턴 종료 시 리셋)
        public int   PoisonStacks;     // 부여할 독 스택 수 (틱당 PoisonDamage)
        public int   PoisonDamage;     // 독 스택 1개당 틱 데미지 (기본 1)
        public int   BleedStacks;      // 부여할 출혈 스택 수
        public int   BleedDamage;      // 출혈 스택 1개당 틱 데미지 (기본 1)
        public int   WeaknessPercent;  // 약화 데미지 감소율 % (기본 20)
        public int   WeaknessDuration; // 약화 지속 턴 수
    }
}
