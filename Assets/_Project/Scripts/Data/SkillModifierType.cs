namespace Match3.Data
{
    // 적용 순서: Conditional → Flat → Multiplier → Secondary
    public enum SkillModifierType
    {
        // ── Conditional (메커니즘 변경) ───────────────────────────────────
        CostMultiplierForDamageBonus,   // 코스트×Value → 딜×Value2
        // ── Flat ─────────────────────────────────────────────────────────
        DamageFlat,                     // 딜 +Value
        CostFlat,                       // 코스트 -Value (음수 가능)
        HitsFlat,                       // 타수 +Value
        // ── Multiplier ───────────────────────────────────────────────────
        DamageMultiplier,               // 딜 ×Value
        // ── Secondary (부가 효과) ─────────────────────────────────────────
        BurnPerDamage,                  // Value 딜마다 화상 1스택 추가
    }
}
