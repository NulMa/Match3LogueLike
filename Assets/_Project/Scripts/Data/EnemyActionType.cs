namespace Match3.Data
{
    // Special = 단독 사용만 (차징, 보드 개입 등). 나머지는 최대 2종 조합 가능
    public enum EnemyActionType
    {
        Attack,
        Defense,
        Buff,         // 차지: 다음 Attack에 Value% 배율 적용
        Debuff,
        Special,
        SealGemColor, // 보드 개입: Value=GemColor(int), SecondaryValue=지속 턴
        HealSelf,     // 자가 회복: Value=회복량(flat)
    }
}
