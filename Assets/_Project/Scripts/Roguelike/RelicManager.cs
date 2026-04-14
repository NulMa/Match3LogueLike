using System.Collections.Generic;
using Match3.Data;
using UnityEngine;

namespace Match3.Roguelike
{
    public static class RelicManager
    {
        private static readonly List<RelicData> _owned = new List<RelicData>();

        public static IReadOnlyList<RelicData> OwnedRelics => _owned;

        public static void AddRelic(RelicData relic)
        {
            if (relic == null || _owned.Contains(relic)) return;
            _owned.Add(relic);

            // 획득 즉시 적용되는 영구 효과
            switch (relic.EffectType)
            {
                case RelicEffectType.MaxHpUp:
                    RunManager.AddMaxHp((int)relic.Value);
                    break;
                case RelicEffectType.AttackBonus when relic.SecondaryValue < 0:
                    RunManager.AddMaxHp((int)relic.SecondaryValue); // HP 패널티
                    break;
                case RelicEffectType.CostReductionAll when relic.SecondaryValue < 0:
                    RunManager.AddMaxHp((int)relic.SecondaryValue); // HP 패널티
                    break;
            }
        }

        public static bool HasRelic(RelicData relic) => _owned.Contains(relic);

        public static void Clear() => _owned.Clear();

        // ══════════════════════════════════════════════════════════════════
        // 보석 스폰 가중치
        // ══════════════════════════════════════════════════════════════════

        public static Dictionary<GemColor, float> GetGemColorWeights()
        {
            var result = new Dictionary<GemColor, float>();
            foreach (var r in _owned)
            {
                if (r.EffectType != RelicEffectType.GemColorWeight || r.Value <= 0) continue;
                if (!result.ContainsKey(r.TargetColor)) result[r.TargetColor] = 0f;
                result[r.TargetColor] += r.Value;
            }
            return result;
        }

        // ══════════════════════════════════════════════════════════════════
        // 전투 시작 세팅 (CombatSetup에서 조회)
        // ══════════════════════════════════════════════════════════════════

        public static int   GetStartShield()          => SumInt(RelicEffectType.StartShield);
        public static int   GetSwapBonus()            => SumInt(RelicEffectType.SwapsPerTurn);
        public static int   GetPoisonOnHit()          => SumInt(RelicEffectType.PoisonOnHit);
        public static int   GetHealAtCombatStart()    => SumInt(RelicEffectType.HealAtCombatStart);   // 전투 시작 고정 HP 회복
        public static int   GetEnterWeakenTurns()     => SumInt(RelicEffectType.EnterWeakenEnemy);    // 전투 시작 적 약화 턴 수
        public static int   GetFirstTurnCostDown()    => SumInt(RelicEffectType.FirstTurnCostDown);   // 첫 턴 코스트 -N
        public static int   GetStartResourceBonus()   => SumInt(RelicEffectType.StartResourceBonus);  // 전투 시작 랜덤 자원 +N

        // ══════════════════════════════════════════════════════════════════
        // 런 레이어 (RunManager·ShopManager에서 조회)
        // ══════════════════════════════════════════════════════════════════

        public static int   GetMaxHpBonus()           => SumInt(RelicEffectType.MaxHpUp);
        public static float GetGoldPercentBonus()     => SumFloat(RelicEffectType.GoldPercentBonus);
        public static float GetHealAfterCombatPct()   => SumFloat(RelicEffectType.HealAfterCombat);
        public static int   GetGoldPerUnusedGem()     => SumInt(RelicEffectType.GoldPerUnusedGem);    // 소멸 자원당 골드
        public static float GetShopDiscount()         => SumFloat(RelicEffectType.ShopDiscount);      // % 합산 (최대 100 클램프는 호출부에서)

        // ══════════════════════════════════════════════════════════════════
        // 스킬 / 전투 패시브 (CombatManager·SkillExecutor에서 조회)
        // ══════════════════════════════════════════════════════════════════

        public static int   GetHealSkillBonus()       => SumInt(RelicEffectType.HealSkillBonus);      // 힐 스킬 회복량 +N
        public static int   GetPoisonSkillBonus()     => SumInt(RelicEffectType.PoisonSkillBonus);    // 독 스킬 독 스택 +N
        public static int   GetAttackBonusPerHit()    => SumInt(RelicEffectType.AttackBonusPerHit);   // 타격마다 TurnAttackBonus +N
        public static int   GetShieldFlatBonus()      => SumInt(RelicEffectType.ShieldFlatBonus);     // 방어막 흡수 +N
        public static int   GetLowHpDmgReduction()    => SumInt(RelicEffectType.LowHpDmgReduction);   // HP 20% 이하 피해 -N
        public static int   GetSkillResourceBonus()   => SumInt(RelicEffectType.SkillResourceBonus);  // 스킬 사용 시 빨강 자원 +N
        public static float GetHealOnUnblockedDmgPct()=> SumFloat(RelicEffectType.HealOnUnblockedDmg);// 막히지 않은 피해의 N% 회복
        public static float GetAttackBonusPct()       => SumFloat(RelicEffectType.AttackBonus);       // 스킬 공격력 +N%
        public static int   GetCostReductionAll()     => SumInt(RelicEffectType.CostReductionAll);    // 모든 스킬 코스트 -N

        // SkillHpCost: 스킬 사용 시 HP -Value, 효과 ×SecondaryValue
        public static int   GetSkillHpCost()
        {
            int sum = 0;
            foreach (var r in _owned)
                if (r.EffectType == RelicEffectType.SkillHpCost) sum += (int)r.Value;
            return sum;
        }
        public static float GetSkillHpCostMultiplier()
        {
            float mult = 1f;
            foreach (var r in _owned)
                if (r.EffectType == RelicEffectType.SkillHpCost && r.SecondaryValue > 0)
                    mult *= r.SecondaryValue;
            return mult;
        }

        // BonusSwapInterval: 가장 작은 간격(가장 유리) 반환. 없으면 0.
        public static int GetBonusSwapInterval()
        {
            int min = int.MaxValue;
            foreach (var r in _owned)
                if (r.EffectType == RelicEffectType.BonusSwapInterval && r.Value > 0)
                    min = Mathf.Min(min, (int)r.Value);
            return min == int.MaxValue ? 0 : min;
        }

        // ChainCostReduction: 가장 낮은 연쇄 임계값 반환. 없으면 0.
        public static int GetChainCostReductionThreshold()
        {
            int min = int.MaxValue;
            foreach (var r in _owned)
                if (r.EffectType == RelicEffectType.ChainCostReduction && r.Value > 0)
                    min = Mathf.Min(min, (int)r.Value);
            return min == int.MaxValue ? 0 : min;
        }

        // SwapCarryover: 최대 이월량 반환 (SecondaryValue 우선, 없으면 기본 ×2 상한)
        public static int GetSwapCarryoverMax()
        {
            int max = 0;
            foreach (var r in _owned)
                if (r.EffectType == RelicEffectType.SwapCarryover)
                    max = Mathf.Max(max, (int)r.SecondaryValue);
            return max;
        }

        // ══════════════════════════════════════════════════════════════════
        // 불리언 플래그
        // ══════════════════════════════════════════════════════════════════

        public static bool HasSwapCarryover()
        {
            foreach (var r in _owned)
                if (r.EffectType == RelicEffectType.SwapCarryover) return true;
            return false;
        }

        public static bool HasWeaknessImmunity()
        {
            foreach (var r in _owned)
                if (r.EffectType == RelicEffectType.WeaknessImmunity) return true;
            return false;
        }

        public static bool HasDotDoubleTick()
        {
            foreach (var r in _owned)
                if (r.EffectType == RelicEffectType.DotDoubleTick) return true;
            return false;
        }

        // ══════════════════════════════════════════════════════════════════
        // 유틸
        // ══════════════════════════════════════════════════════════════════

        private static int SumInt(RelicEffectType type)
        {
            int sum = 0;
            foreach (var r in _owned)
                if (r.EffectType == type) sum += (int)r.Value;
            return sum;
        }

        private static float SumFloat(RelicEffectType type)
        {
            float sum = 0f;
            foreach (var r in _owned)
                if (r.EffectType == type) sum += r.Value;
            return sum;
        }
    }
}
