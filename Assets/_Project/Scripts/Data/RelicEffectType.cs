namespace Match3.Data
{
    public enum RelicEffectType
    {
        // ── 기존 ─────────────────────────────────────────────────────────
        MaxHpUp            = 0,  // 최대 HP +value
        StartShield        = 1,  // 전투 시작 방어막 +value
        SwapsPerTurn       = 2,  // 턴당 스왑 +value
        GoldPercentBonus   = 3,  // 골드 획득 +value%
        HealAfterCombat    = 4,  // 전투 후 HP +value% 회복
        PoisonOnHit        = 5,  // 스킬 타격 시 독 +value 스택
        ChainBonusFlat     = 6,  // 연쇄 보너스 (미래 확장용)
        GemColorWeight     = 7,  // 특정 색 스폰 가중치 +value (TargetColor 사용)
        SwapCarryover      = 8,  // 미사용 스왑 이월 (SecondaryValue = 최대 이월량)

        // ── Common 신규 ───────────────────────────────────────────────────
        HealSkillBonus     = 9,  // 힐 스킬 회복량 +value
        BonusSwapInterval  = 10, // value턴마다 스왑 +1
        HealAtCombatStart  = 11, // 전투 시작 시 HP +value 고정 회복
        ShopDiscount       = 12, // 상점 가격 ×(1 - value/100)
        PoisonSkillBonus   = 13, // 독 스킬 사용 시 독 스택 +value
        AttackBonusPerHit  = 14, // 스킬 타격마다 해당 턴 TurnAttackBonus +value
        GoldPerUnusedGem   = 15, // 턴 종료 소멸 자원 1단위당 골드 +value
        LowHpDmgReduction  = 16, // HP 20% 이하 시 받는 피해 -value
        StartResourceBonus = 17, // 전투 시작 랜덤 1색 자원 +value
        SkillResourceBonus = 18, // 스킬 사용 시 빨강 자원 +value
        ShieldFlatBonus    = 19, // 방어막 흡수 시 +value 추가 흡수
        EnterWeakenEnemy   = 20, // 전투 시작 적에게 약화 value턴 적용

        // ── Rare 신규 ────────────────────────────────────────────────────
        WeaknessImmunity   = 21, // 약화 디버프 무효
        DotDoubleTick      = 22, // 독·출혈 틱 1회당 스택 2 소모 (2회 피해)
        HealOnUnblockedDmg = 23, // 방어막 미차단 피해의 value% HP 회복 (사망 시 무효)
        FirstTurnCostDown  = 25, // 전투 첫 턴 모든 스킬 코스트 -value

        // ── Cursed 신규 ──────────────────────────────────────────────────
        AttackBonus        = 26, // 스킬 공격력 ×(1 + value/100), SecondaryValue = 전투 시작 HP 패널티
        SkillHpCost        = 27, // 스킬 사용 시 HP -value, 효과 ×SecondaryValue
        CostReductionAll   = 28, // 모든 스킬 코스트 -value (최소 1), SecondaryValue = 최대 HP 패널티
        ColorCarryover     = 29, // 턴 종료 시 마지막 매칭 색 기억 → 다음 턴 매칭마다 랜덤 보석 1개 해당 색으로 변환
    }
}
