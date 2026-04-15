namespace Match3.Data
{
    public struct ComputedSkill
    {
        // ── 기본 ────────────────────────────────────────────────────────────
        public int   Damage;
        public int   Hits;
        public int   Shield;
        public int   Heal;
        public float CostScale;        // 코스트 전체 배율 (기본 1.0)
        public int   CostFlatDelta;    // 코스트 플랫 증감 (음수=감소)
        public float DamageMultiplier; // 누적 딜 배율 (기본 1.0, Compute 마지막에 적용)
        public int   BurnPerDamage;    // N딜마다 화상 1스택 (0=없음)

        // ── 상태이상 ────────────────────────────────────────────────────────
        public int   AttackBonus;      // 이번 턴 공격력 플랫 증가 (턴 종료 시 리셋)
        public int   PoisonStacks;     // 부여할 독 스택 수
        public int   PoisonDamage;     // 독 스택 1개당 틱 데미지 (기본 1)
        public int   BleedStacks;      // (레거시, 미사용)
        public int   BleedDamage;      // (레거시, 미사용)
        public int   WeaknessPercent;  // 약화 데미지 감소율 % (기본 20)
        public int   WeaknessDuration; // 약화 지속 턴 수

        // ── Phase 2 — Attack ────────────────────────────────────────────────
        public int   Lifesteal;            // 타격당 HP 회복 +N
        public bool  WeaknessStrike;       // 약화 중인 적에게 약화 지속 턴만큼 추가 데미지
        public int   ResourceOnHit;        // 타격마다 스킬 색 자원 +N
        public float ExecuteMultiplier;    // 적 HP 25% 이하 시 데미지 배율 (0=없음)
        public int   BleedRawPercent;      // 출혈 raw값 (수익체감 공식 적용, 스택 누적)

        // ── Phase 2 — Defense ───────────────────────────────────────────────
        public int   Thorns;               // 방어막 중 피격 시 반사 N
        public int   HealOnShield;         // 방어막 부여 시 HP +N
        public int   CounterAttack;        // 방어막 흡수 시 반격 N
        public bool  ShieldPersist;        // 턴 종료 시 방어막 절반 유지
        public int   ResourceOnShield;     // 방어막 부여 시 스킬 색 자원 +N

        // ── Phase 2 — Heal ──────────────────────────────────────────────────
        public int   HealShield;           // 힐 시 방어막 +N
        public float HealMultiplier;       // 회복량 배율 (기본 1.0, Compute 마지막에 적용)
        public bool  PoisonCleanse;        // 힐 시 독 1스택 제거
        public int   ResourceOnHeal;       // 힐 시 스킬 색 자원 +N
        public int   HealAttack;           // 힐 시 적에게도 N 데미지
        public float DoubleHealChance;     // 회복량 2배 확률 (0~1)

        // ── Phase 2 — Debuff ────────────────────────────────────────────────
        public int   VenomStrike;          // 독 중인 적에게 추가 데미지 +N
        public float CurseAmplify;         // 디버프 중인 적에게 스킬 데미지 +% (0~1)

        // ── Phase 2 — Buff ──────────────────────────────────────────────────
        public int   BuffDurationBonus;    // 버프 지속 +N턴
        public int   ResourceOnUse;        // 스킬 사용 시 스킬 색 자원 +N
        public int   ShieldOnBuff;         // 버프 사용 시 방어막 +N
        public int   HealOnBuff;           // 버프 사용 시 HP +N
        public float AttackBonusMultiplier;// 공격보너스 배율 (기본 1.0, Compute 마지막에 적용)
        public int   SwapOnBuff;           // 버프 사용 시 스왑 +N

        // ── Phase 2 — 공통 ─────────────────────────────────────────────────
        public int   GoldOnUse;            // 스킬 사용 시 골드 +N
        public int   ResourceReturn;       // 사용 후 해당 색 자원 +N 반환
        public float ComboBonus;           // 연쇄 중 사용 시 효과 +% (0~1)
        public int   SwapOnUse;            // 스킬 사용 시 스왑 +N
    }
}
