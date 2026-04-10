using System.Collections.Generic;
using Match3.Data;
using UnityEngine;

namespace Match3.Combat
{
    public class PlayerEntity : BaseEntity
    {
        public const int DEFAULT_SWAPS_PER_TURN = 4;

        public int SwapsPerTurn      { get; private set; } = DEFAULT_SWAPS_PER_TURN;
        public int SwapsRemaining    { get; private set; }
        public int Shield            { get; private set; }
        public int TurnAttackBonus   { get; private set; }

        private bool _swapCarryover;

        public IReadOnlyDictionary<GemColor, int> Resources => _resources;
        private readonly Dictionary<GemColor, int> _resources       = new();
        private readonly Dictionary<GemColor, int> _accumulatedUnused = new();

        // ── 런 HP 적용 ───────────────────────────────────────────────────

        public void InitFromRun(int maxHp, int currentHp)
        {
            _maxHp    = maxHp;
            CurrentHp = currentHp;
        }

        // ── 스왑 ──────────────────────────────────────────────────────────

        public void SetSwapCarryover(bool value) => _swapCarryover = value;

        public void ResetSwaps()
        {
            if (_swapCarryover)
                SwapsRemaining = Mathf.Min(SwapsRemaining + SwapsPerTurn, SwapsPerTurn * 2);
            else
                SwapsRemaining = SwapsPerTurn;
        }

        public void AddTurnAttackBonus(int amount) => TurnAttackBonus += amount;
        public void ResetTurnAttackBonus()         => TurnAttackBonus  = 0;

        public void AddSwapsPerTurn(int delta)
        {
            SwapsPerTurn = Mathf.Max(1, SwapsPerTurn + delta);
        }

        // 전투 시작 시 렐릭 보너스 스왑 추가
        public void AddSwapBonus(int bonus) => SwapsPerTurn += bonus;

        // 스왑 1회 소비. 0이어도 강제 종료는 없음 (UI에서 안내만)
        public void UseSwap()
        {
            if (SwapsRemaining > 0) SwapsRemaining--;
        }

        // ── 자원 ──────────────────────────────────────────────────────────

        public void AddResource(GemColor color, int amount)
        {
            _resources.TryGetValue(color, out int prev);
            _resources[color] = prev + amount;
        }

        public int GetResource(GemColor color)
        {
            _resources.TryGetValue(color, out int val);
            return val;
        }

        public void ConsumeResource(GemColor color, int amount)
        {
            _resources.TryGetValue(color, out int val);
            _resources[color] = Mathf.Max(0, val - amount);
        }


        // 턴 종료 시 미사용 자원 누적 후 초기화. 반환값 = 이번 턴 미사용량
        public Dictionary<GemColor, int> FlushResources()
        {
            var unused = new Dictionary<GemColor, int>(_resources);
            foreach (var kvp in _resources)
            {
                _accumulatedUnused.TryGetValue(kvp.Key, out int prev);
                _accumulatedUnused[kvp.Key] = prev + kvp.Value;
            }
            _resources.Clear();
            return unused;
        }

        public IReadOnlyDictionary<GemColor, int> GetAccumulatedUnused()
            => _accumulatedUnused;

        public void ClearAccumulatedUnused()
            => _accumulatedUnused.Clear();

        // ── 방어막 ────────────────────────────────────────────────────────

        public override void TakeDamage(int amount)
        {
            int absorbed = Mathf.Min(Shield, amount);
            Shield -= absorbed;
            base.TakeDamage(amount - absorbed);
        }

        public void AddShield(int amount)
        {
            Shield += amount;
        }

        // 플레이어 턴 시작 시 방어막 소멸
        public void ExpireShield()
        {
            Shield = 0;
        }
    }
}
