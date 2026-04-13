namespace Match3.Data
{
    // Special = 단독 사용만 (차징, 보드 개입 등). 나머지는 최대 2종 조합 가능
    public enum EnemyActionType
    {
        Attack,           // Value=데미지
        Defense,
        Buff,             // 차지: 다음 Attack에 SecondaryValue% 배율
        Debuff,
        Special,
        SealGemColor,     // Value=GemColor(int), SecondaryValue=지속턴
        HealSelf,         // Value=회복량
        PoisonAttack,     // Value=데미지, SecondaryValue=독스택 (플레이어에 독 적용)
        WeakenPlayer,     // Value=약화%, SecondaryValue=지속턴
        IncreaseSkillCost,// Value=코스트증가, SecondaryValue=지속턴
        ShieldSelf,       // Value=방어막량
        SpawnCursedTile,  // Value=생성수
        SpawnRockTile,    // Value=생성수
        SpawnDecayTile,   // Value=생성수
        SpawnIceTile,     // Value=생성수
        WeakenAttack,     // 공격+플레이어약화 (Value=데미지, SecondaryValue=약화%)
        MirrorAttack,     // 플레이어 기본공격값만큼 데미지 (빙의된 갑옷)
        MirrorDefense,    // 플레이어 기본방어값만큼 방어막 (빙의된 갑옷)
        DemonKingCombo,   // 마왕 복합 패턴 (Value=공격값, SecondaryValue=방어막값)
    }
}
