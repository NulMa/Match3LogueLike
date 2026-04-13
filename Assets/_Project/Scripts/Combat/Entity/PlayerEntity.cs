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

        // ── 적에 의한 디버프 ──────────────────────────────────────────────
        private int _enemyWeaknessPercent;
        private int _enemyWeaknessDuration;
        private int _skillCostBonus;
        private int _skillCostBonusDuration;

        // 플레이어가 받은 독 (적 액션에 의한)
        private int _poisonStacks;
        private int _poisonDmgPerStack;

        public int EnemyWeaknessPercent => _enemyWeaknessDuration > 0 ? _enemyWeaknessPercent : 0;
        public int SkillCostBonus       => _skillCostBonusDuration > 0 ? _skillCostBonus : 0;
        public int PoisonStacks         => _poisonStacks;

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

        // 방어막 일부 흡수 (망령 등)
        public int AbsorbShield(int amount)
        {
            int actual = Mathf.Min(Shield, amount);
            Shield -= actual;
            return actual;
        }

        // 플레이어 턴 시작 시 방어막 소멸
        public void ExpireShield()
        {
            Shield = 0;
        }

        // 방어막 무시 피해 (유령)
        public void TakeDamagePiercing(int amount)
        {
            base.TakeDamage(amount);
        }

        // ── 디버프 적용 ───────────────────────────────────────────────────

        public void ApplyEnemyWeakness(int percent, int duration)
        {
            _enemyWeaknessPercent  = percent;
            _enemyWeaknessDuration = Mathf.Max(_enemyWeaknessDuration, duration);
        }

        public void ApplySkillCostIncrease(int amount, int duration)
        {
            _skillCostBonus         = Mathf.Max(_skillCostBonus, amount);
            _skillCostBonusDuration = Mathf.Max(_skillCostBonusDuration, duration);
        }

        public void ApplyPoison(int stacks, int dmgPerStack)
        {
            _poisonStacks      += stacks;
            _poisonDmgPerStack  = _poisonDmgPerStack == 0
                ? dmgPerStack
                : Mathf.Max(_poisonDmgPerStack, dmgPerStack);
        }

        // 디버프 턴 감소 (적 턴 종료 후 호출)
        public void TickPlayerDebuffs()
        {
            if (_enemyWeaknessDuration  > 0) _enemyWeaknessDuration--;
            if (_skillCostBonusDuration > 0) _skillCostBonusDuration--;
        }

        // 독 틱 (플레이어 턴 종료 후 호출). 반환값 = 실제 독 피해
        public int ProcessDotTick()
        {
            if (_poisonStacks <= 0) return 0;
            int dmg = _poisonStacks * _poisonDmgPerStack;
            _poisonStacks = Mathf.Max(0, _poisonStacks - 1);
            TakeDamage(dmg);
            return dmg;
        }

        // 스킬 게이지(자원) 전체 감소
        public void ReduceAllResources(int amount)
        {
            var keys = new System.Collections.Generic.List<Match3.Data.GemColor>(_resources.Keys);
            foreach (var key in keys)
                _resources[key] = Mathf.Max(0, _resources[key] - amount);
        }

        public void UseSwapForced()
        {
            SwapsRemaining = Mathf.Max(0, SwapsRemaining - 1);
        }
    }
}
