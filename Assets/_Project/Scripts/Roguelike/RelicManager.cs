using System.Collections.Generic;
using Match3.Data;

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

            if (relic.EffectType == RelicEffectType.MaxHpUp)
                RunManager.AddMaxHp((int)relic.Value);
        }

        public static bool HasRelic(RelicData relic) => _owned.Contains(relic);

        public static void Clear() => _owned.Clear();

        // ── 효과 합산 ─────────────────────────────────────────────────────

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

        public static bool  HasSwapCarryover()
        {
            foreach (var r in _owned)
                if (r.EffectType == RelicEffectType.SwapCarryover) return true;
            return false;
        }

        public static int   GetMaxHpBonus()         => SumInt(RelicEffectType.MaxHpUp);
        public static int   GetStartShield()         => SumInt(RelicEffectType.StartShield);
        public static int   GetSwapBonus()           => SumInt(RelicEffectType.SwapsPerTurn);
        public static float GetGoldPercentBonus()     => SumFloat(RelicEffectType.GoldPercentBonus);
        public static float GetHealAfterCombatPct()  => SumFloat(RelicEffectType.HealAfterCombat);
        public static int   GetPoisonOnHit()         => SumInt(RelicEffectType.PoisonOnHit);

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
