using System.Collections.Generic;
using Match3.Data;

namespace Match3.Core
{
    // UI(GameFlowController)가 씬 전환 전 적 데이터를 여기 저장,
    // CombatManager/BoardController가 Start()에서 꺼내 사용 — 순환 참조 없이 연결
    public static class CombatSetup
    {
        public static EnemyData PendingEnemy    { get; set; }
        public static NodeType  PendingNodeType { get; set; } = NodeType.Combat;

        // 렐릭 효과 중 전투 시스템이 필요한 값 (Match3.Combat이 Roguelike 참조 불가로 브릿지)
        public static int StartShieldBonus { get; set; }
        public static int SwapBonus        { get; set; }
        public static int PoisonOnHitBonus { get; set; }

        // 유물 보석 스폰 가중치 보정 — BoardController가 Start()에서 읽고 null로 초기화
        public static Dictionary<GemColor, float> GemWeights { get; set; }

        // 미사용 스왑 이월 유물 여부 — CombatManager가 Start()에서 읽고 초기화
        public static bool SwapCarryover    { get; set; }
        public static int  SwapCarryoverMax { get; set; } // 최대 이월량 (0 = 기본 ×2)

        // RunManager HP → 배틀씬 브릿지
        public static int PlayerMaxHp     { get; set; }
        public static int PlayerCurrentHp { get; set; }

        // ── 전투 시작 즉시 적용 ───────────────────────────────────────────
        public static int HealAtCombatStart  { get; set; } // 고정 HP 회복
        public static int EnterWeakenTurns   { get; set; } // 적 약화 턴 수
        public static int StartResourceBonus { get; set; } // 랜덤 1색 자원 +N
        public static int FirstTurnCostDown  { get; set; } // 첫 턴 스킬 코스트 -N

        // ── SkillExecutor 전달 ────────────────────────────────────────────
        public static float AttackBonusPct      { get; set; } // 공격 스킬 대미지 +N%
        public static int   AttackBonusPerHit   { get; set; } // 타격마다 TurnAttackBonus +N
        public static int   HealSkillBonus      { get; set; } // 힐 스킬 회복량 +N
        public static int   PoisonSkillBonus    { get; set; } // 독 스킬 스택 +N
        public static int   ShieldFlatBonus     { get; set; } // 방어막 +N
        public static int   SkillResourceBonus  { get; set; } // 스킬 사용 시 빨강 자원 +N
        public static int   SkillHpCost         { get; set; } // 스킬 사용 시 HP -N
        public static float SkillHpCostMult     { get; set; } = 1f; // 스킬 효과 배율
        public static int   CostReductionAll    { get; set; } // 모든 스킬 코스트 -N (영구)

        // ── CombatManager 직접 사용 ───────────────────────────────────────
        public static int   LowHpDmgReduction     { get; set; } // HP 20% 이하 피해 -N
        public static float HealOnUnblockedDmgPct { get; set; } // 막히지 않은 피해의 N% 회복
        public static int   BonusSwapInterval     { get; set; } // N턴마다 스왑 +1
        public static int   GoldPerUnusedGem      { get; set; } // 소멸 자원당 골드 +N
        public static bool  WeaknessImmunity      { get; set; } // 약화 무효
        public static bool  DotDoubleTick         { get; set; } // DoT 틱 2스택 소모
        public static bool  ColorCarryover        { get; set; } // 전 턴 마지막 매칭 색 → 다음 턴 매칭마다 랜덤 보석 변환
    }
}
