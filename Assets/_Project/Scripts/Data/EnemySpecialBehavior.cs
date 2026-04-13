using System;

namespace Match3.Data
{
    [Flags]
    public enum EnemySpecialBehavior
    {
        None                     = 0,
        HealHalfDamageTaken      = 1 << 0,  // 스켈레톤: 받은 피해의 50% 즉시 회복
        ReviveOnce               = 1 << 1,  // 좀비: 1회 부활(체력 30%), 1턴 내 미처치 시 폭발
        SelfHealUnblockedDmg     = 1 << 2,  // 화염 박쥐: 방어 못한 피해만큼 자힐
        HealWithPlayerHeal       = 1 << 3,  // 화염 골렘: 플레이어 회복 시 동반 회복
        BonusDmgVsShield         = 1 << 4,  // 드래곤 기사: 플레이어 방어막 보유 시 데미지 배율 적용
        ShieldAbsorb             = 1 << 5,  // 망령: 매 턴 플레이어 방어막 일부 흡수 → 자기 방어막으로
        FleeAtThreshold          = 1 << 6,  // 코볼트: HP 임계값 이하 시 스왑-1 + N턴 후 도주
        SpawnTilesAtHalfHp       = 1 << 7,  // 용암 슬라임: HP 50% 이하 시 매 턴 타일 생성
        PierceShield             = 1 << 8,  // 유령: 플레이어 방어막 무시 공격
        EscalatingAttacks        = 1 << 9,  // 늑대 무리 대장: 매 턴 타격 횟수 +1
        PoisonReflectOnHit       = 1 << 10, // 버섯 몬스터: 피격 시 플레이어에 독 1 스택 반사
        ReduceSkillGaugeOnAttack = 1 << 11, // 고블린 궁수: 공격 시 플레이어 스킬 게이지 감소
        IceOuterOnEnter          = 1 << 12, // 다크 나이트: 전투 시작 시 보드 외곽 얼음 타일 생성
        BossShieldPhase          = 1 << 13, // 마왕 2페이즈: 체력% 방어막 + 매 턴 재생 + 격파 시 즉사 차징
    }
}
