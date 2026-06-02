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
        private int _carriedTurnAttackBonus;
        private int _carriedTurnAttackBonusTurns;

        private bool _swapCarryover;
        private int  _swapCarryoverMax; // 0 = 기본 SwapsPerTurn×2

        // ── 렐릭 플래그 ───────────────────────────────────────────────────
        private bool _weaknessImmunity;
        private bool _dotDoubleTick;
        // 렐릭 코스트 효과 (적 디버프와 별도)
        private int _relicCostReduction; // 영구 스킬 코스트 감소 (양수 = 감소)
        private int _firstTurnCostDown;  // 첫 턴에만 적용, EnterPlayerInput(2회차)에서 클리어

        public bool WeaknessImmunity  => _weaknessImmunity;
        public bool DotDoubleTick     => _dotDoubleTick;
        // 총 렐릭 코스트 감소 (SkillExecutor에서 flatDelta에 합산)
        public int RelicCostDelta     => -(_relicCostReduction + _firstTurnCostDown);

        public void SetWeaknessImmunity(bool val)  => _weaknessImmunity      = val;
        public void SetDotDoubleTick(bool val)      => _dotDoubleTick         = val;
        public void SetRelicCostReduction(int val)  => _relicCostReduction    = val;
        public void SetFirstTurnCostDown(int val)   => _firstTurnCostDown     = val;
        public void ClearFirstTurnCostDown()        => _firstTurnCostDown     = 0;
        public void SetSwapCarryoverMax(int val)    => _swapCarryoverMax      = val;

        // ── 적에 의한 디버프 ──────────────────────────────────────────────
        private int _enemyWeaknessPercent;
        private int _enemyWeaknessDuration;
        private int _skillCostBonus;
        private int _skillCostBonusDuration;

        // 플레이어가 받은 독 (적 액션에 의한)
        private int _poisonStacks;
        private int _poisonDmgPerStack;

        public int EnemyWeaknessPercent    => (!_weaknessImmunity && _enemyWeaknessDuration > 0) ? _enemyWeaknessPercent : 0;
        public int WeaknessDuration        => _enemyWeaknessDuration;
        public int SkillCostBonus          => _skillCostBonusDuration > 0 ? _skillCostBonus : 0;
        public int SkillCostBonusDuration  => _skillCostBonusDuration;
        public int PoisonStacks            => _poisonStacks;
        public int PoisonDmgPerStack       => _poisonDmgPerStack;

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
            {
                int cap = _swapCarryoverMax > 0 ? _swapCarryoverMax : SwapsPerTurn * 2;
                SwapsRemaining = Mathf.Min(SwapsRemaining + SwapsPerTurn, cap);
            }
            else
                SwapsRemaining = SwapsPerTurn;
        }

        public void AddBonusSwap(int amount) => SwapsRemaining += amount;

        public void AddTurnAttackBonus(int amount, int carryoverTurns = 0)
        {
            TurnAttackBonus += amount;
            if (carryoverTurns <= 0 || amount <= 0)
                return;

            _carriedTurnAttackBonus += amount;
            _carriedTurnAttackBonusTurns = Mathf.Max(_carriedTurnAttackBonusTurns, carryoverTurns);
        }

        public void ResetTurnAttackBonus()
        {
            if (_carriedTurnAttackBonusTurns > 0)
            {
                TurnAttackBonus = _carriedTurnAttackBonus;
                _carriedTurnAttackBonusTurns--;
                if (_carriedTurnAttackBonusTurns == 0)
                    _carriedTurnAttackBonus = 0;
                return;
            }

            TurnAttackBonus = 0;
        }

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
            _enemyWeaknessPercent  = Mathf.Max(_enemyWeaknessPercent, percent);
            _enemyWeaknessDuration += duration;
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
            if (_dotDoubleTick && _poisonStacks >= 2)
            {
                // 스택 2 소모, 2회 틱 피해
                _poisonStacks = Mathf.Max(0, _poisonStacks - 2);
                dmg *= 2;
            }
            else
            {
                _poisonStacks = Mathf.Max(0, _poisonStacks - 1);
            }
            TakeDamage(dmg);
            return dmg;
        }

        // 플레이어 독 스택 N개 제거 (PoisonCleanse 모디파이어용)
        public void CleansePoisonStack(int amount)
            => _poisonStacks = Mathf.Max(0, _poisonStacks - amount);

        // 방어막 절반 유지 (ShieldPersist 모디파이어용, ExpireShield 대신 호출)
        public void HalveShield() => Shield = Shield / 2;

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
