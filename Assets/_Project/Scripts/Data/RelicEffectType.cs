namespace Match3.Data
{
    public enum RelicEffectType
    {
        MaxHpUp,            // 최대 HP +value
        StartShield,        // 전투 시작 시 방어막 +value
        SwapsPerTurn,       // 턴당 스왑 +value
        GoldPercentBonus,   // 골드 획득 +value%
        HealAfterCombat,    // 전투 후 HP +value% 회복
        PoisonOnHit,        // 스킬 타격 시 독 +value 스택
        ChainBonusFlat,     // 연쇄 보너스 추가 (미래 확장용)
        GemColorWeight,     // 특정 보석 색 스폰 가중치 +value (TargetColor 필드 사용)
        SwapCarryover,      // 미사용 스왑을 다음 턴으로 이월 (최대 SwapsPerTurn×2 상한)
    }
}
