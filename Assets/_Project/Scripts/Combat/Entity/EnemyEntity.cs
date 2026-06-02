using System.Collections.Generic;
using Match3.Data;

namespace Match3.Combat
{
    public class EnemyEntity : BaseEntity
    {
        private EnemyData _data;
        private int       _actionIndex;
        private int       _phaseIndex;

        // 상태이상 목록 (DOT + 약화)
        private readonly List<StatusEffect> _statusEffects = new();

        // 출혈 raw 누적 (수익체감 공식, 틱당 raw 1 감소)
        private int _bleedRawTotal;

        // ── 적 방어막 (ShieldSelf, MirrorDefense, BossShieldPhase) ───────
        private int  _shield;
        private bool _shieldJustBroke;
        public  int  Shield         => _shield;
        public  bool ShieldJustBroke => _shieldJustBroke;
        public  void ClearShieldBroke() => _shieldJustBroke = false;

        // ── 특수 행동 상태 ────────────────────────────────────────────────
        // ReviveOnce
        private bool _hasRevived;
        private bool _reviveExplodePending;
        public  bool ReviveExplodePending => _reviveExplodePending;
        public  void ClearReviveExplode() => _reviveExplodePending = false;

        // FleeAtThreshold
        private bool _fleeStarted;
        private int  _fleeTurnsRemaining;
        public  bool IsFleeStarted => _fleeStarted;

        // EscalatingAttacks
        private int _attackCount;
        public  int CurrentAttackCount => _attackCount;

        private bool _halfHpTileSpawnConsumed;

        // BossShieldPhase
        private int  _bossShieldHp;
        private int  _bossChargeturnsLeft = -1;
        public  int  BossShieldHp    => _bossShieldHp;
        public  bool IsBossCharging  => _bossChargeturnsLeft > 0;
        public  bool BossChargeReady => _bossChargeturnsLeft == 0;

        public EnemyData Data => _data;

        public EnemyActionData CurrentAction
        {
            get
            {
                var seq = ActiveSequence;
                return seq != null && seq.Length > 0
                    ? seq[_actionIndex % seq.Length]
                    : null;
            }
        }

        private EnemyActionData[] ActiveSequence
        {
            get
            {
                if (_data != null && _data.Phases != null && _data.Phases.Length > 0)
                    return _data.Phases[_phaseIndex].ActionSequence;
                return _data != null ? _data.ActionSequence : null;
            }
        }

        public int PhaseIndex => _phaseIndex;

        // 현재 약화로 인한 데미지 감소율 % (복수 약화 합산, 최대 100)
        public int WeaknessPercent
        {
            get
            {
                int total = 0;
                foreach (var e in _statusEffects)
                    if (e.Type == StatusEffectType.Weakness && !e.IsExpired)
                        total += e.Value;
                return UnityEngine.Mathf.Min(total, 100);
            }
        }

        public IReadOnlyList<StatusEffect> StatusEffects => _statusEffects;

        protected override void Awake() { }

        public void Initialize(EnemyData data, float hpMultiplier = 1f)
        {
            _data        = data;
            _actionIndex = 0;
            _phaseIndex  = 0;
            _statusEffects.Clear();

            _shield           = 0;
            _shieldJustBroke  = false;
            _hasRevived       = false;
            _reviveExplodePending = false;
            _fleeStarted      = false;
            _fleeTurnsRemaining = 0;
            _attackCount      = 1;
            _halfHpTileSpawnConsumed = false;
            _bossShieldHp     = 0;
            _bossChargeturnsLeft = -1;
            _bleedRawTotal    = 0;

            SetHp(UnityEngine.Mathf.RoundToInt(data.BaseHp * hpMultiplier));
        }

        // 보스 페이즈 전환 (CombatManager에서 HP 임계값 확인 후 호출)
        public void SetPhase(int index)
        {
            _phaseIndex  = UnityEngine.Mathf.Clamp(index, 0, _data.Phases.Length - 1);
            _actionIndex = 0;
        }

        // 행동 실행 후 다음 행동으로 순환
        public void AdvanceAction()
        {
            var seq = ActiveSequence;
            if (seq != null && seq.Length > 0)
                _actionIndex = (_actionIndex + 1) % seq.Length;

            // 약화 턴 감소
            foreach (var e in _statusEffects)
                if (e.Type == StatusEffectType.Weakness) e.TickDuration();
            _statusEffects.RemoveAll(e => e.IsExpired);
        }

        // ── 방어막 ────────────────────────────────────────────────────────

        public void AddShield(int amount) => _shield += amount;

        // ── 특수 행동 메서드 ──────────────────────────────────────────────

        // FleeAtThreshold: HP가 임계값 이하이고 아직 도주 안 시작한 경우 도주 개시. 반환 true = 이번 턴 시작.
        public bool TryStartFlee()
        {
            if (_fleeStarted) return false;
            float hpPct = (float)CurrentHp / MaxHp;
            if (_data == null || !_data.SpecialBehavior.HasFlag(EnemySpecialBehavior.FleeAtThreshold)) return false;
            if (hpPct > _data.FleeHpThreshold) return false;
            _fleeStarted        = true;
            _fleeTurnsRemaining = _data.FleeCountdownTurns;
            return true;
        }

        // 도주 턴 감소. 반환 true = 탈출 완료.
        public bool TickFlee()
        {
            if (!_fleeStarted) return false;
            _fleeTurnsRemaining--;
            return _fleeTurnsRemaining <= 0;
        }

        // EscalatingAttacks: 타격 횟수 1 증가
        public void AdvanceAttackCount() => _attackCount++;

        public bool TryConsumeHalfHpTileSpawn()
        {
            if (_halfHpTileSpawnConsumed) return false;
            if (_data == null || !_data.SpecialBehavior.HasFlag(EnemySpecialBehavior.SpawnTilesAtHalfHp)) return false;
            if ((float)CurrentHp / MaxHp > 0.5f) return false;

            _halfHpTileSpawnConsumed = true;
            return true;
        }

        // BossShieldPhase
        public void InitBossShield(int amount)
        {
            _bossShieldHp        = amount;
            _bossChargeturnsLeft = -1;
        }

        public void RegenBossShield(int amount) => _bossShieldHp += amount;

        // 보스 방어막에 피해 흡수. 반환 true = 방어막 격파.
        public bool AbsorbBossShield(ref int damage)
        {
            if (_bossShieldHp <= 0 || damage <= 0) return false;
            int before = _bossShieldHp;
            int absorbed = UnityEngine.Mathf.Min(_bossShieldHp, damage);
            _bossShieldHp -= absorbed;
            damage        -= absorbed;
            return before > 0 && _bossShieldHp <= 0;
        }

        public void StartBossCharge(int turns) => _bossChargeturnsLeft = turns;

        // 차징 카운트다운. 반환 true = 즉사 발동.
        public bool TickBossCharge()
        {
            if (_bossChargeturnsLeft <= 0) return false;
            _bossChargeturnsLeft--;
            return _bossChargeturnsLeft == 0;
        }

        // ── TakeDamage override ───────────────────────────────────────────

        public override void TakeDamage(int amount)
        {
            _shieldJustBroke = false;
            if (amount <= 0) return;

            bool hasBossShieldPhase = _data != null
                && _data.SpecialBehavior.HasFlag(EnemySpecialBehavior.BossShieldPhase);
            if (hasBossShieldPhase && _bossShieldHp > 0)
            {
                bool brokeShield = AbsorbBossShield(ref amount);
                if (brokeShield)
                    StartBossCharge(UnityEngine.Mathf.Max(1, _data.BossChargeturns));
            }

            if (amount <= 0) return;

            // 일반 방어막 흡수
            if (_shield > 0)
            {
                int absorbed = UnityEngine.Mathf.Min(_shield, amount);
                _shield  -= absorbed;
                amount   -= absorbed;
                if (_shield == 0 && absorbed > 0) _shieldJustBroke = true;
            }

            if (amount <= 0) return;

            // ReviveOnce: 치명타 차단
            bool hasRevive = _data != null
                && _data.SpecialBehavior.HasFlag(EnemySpecialBehavior.ReviveOnce);
            if (hasRevive && !_hasRevived && CurrentHp > 0 && amount >= CurrentHp)
            {
                _hasRevived           = true;
                _reviveExplodePending = true;
                CurrentHp = UnityEngine.Mathf.Max(1, UnityEngine.Mathf.RoundToInt(_data.ReviveHpPercent * MaxHp));
                return;
            }

            int before = CurrentHp;
            base.TakeDamage(amount);
            int actualDmg = before - CurrentHp;

            // HealHalfDamageTaken
            if (actualDmg > 0 && IsAlive
                && _data != null
                && _data.SpecialBehavior.HasFlag(EnemySpecialBehavior.HealHalfDamageTaken))
                Heal(actualDmg / 2);
        }

        // ── 상태이상 적용 ─────────────────────────────────────────────────

        public void ApplyPoison(int stacks, int damagePerStack)
        {
            for (int i = 0; i < _statusEffects.Count; i++)
            {
                StatusEffect effect = _statusEffects[i];
                if (effect.Type != StatusEffectType.Poison)
                    continue;

                _statusEffects[i] = new StatusEffect(
                    StatusEffectType.Poison,
                    UnityEngine.Mathf.Max(effect.Value, damagePerStack),
                    stacks: effect.Stacks + stacks);
                return;
            }

            _statusEffects.Add(new StatusEffect(StatusEffectType.Poison, damagePerStack, stacks: stacks));
        }

        public void ApplyBleedRaw(int rawAmount) => _bleedRawTotal += rawAmount;

        public void ApplyBleed(int stacks, int damagePerStack)
        {
            for (int i = 0; i < _statusEffects.Count; i++)
            {
                StatusEffect effect = _statusEffects[i];
                if (effect.Type != StatusEffectType.Bleed)
                    continue;

                _statusEffects[i] = new StatusEffect(
                    StatusEffectType.Bleed,
                    UnityEngine.Mathf.Max(effect.Value, damagePerStack),
                    stacks: effect.Stacks + stacks);
                return;
            }

            _statusEffects.Add(new StatusEffect(StatusEffectType.Bleed, damagePerStack, stacks: stacks));
        }

        public void ApplyWeakness(int percent, int duration)
        {
            for (int i = 0; i < _statusEffects.Count; i++)
            {
                StatusEffect effect = _statusEffects[i];
                if (effect.Type != StatusEffectType.Weakness)
                    continue;

                _statusEffects[i] = new StatusEffect(
                    StatusEffectType.Weakness,
                    UnityEngine.Mathf.Max(effect.Value, percent),
                    duration: effect.Duration + duration);
                return;
            }

            _statusEffects.Add(new StatusEffect(StatusEffectType.Weakness, percent, duration: duration));
        }

        // ── DOT 틱 (플레이어 턴 종료 후 호출) ────────────────────────────

        // 반환값: (독 피해, 출혈 피해). dotDoubleTick=true 시 틱당 스택 2 소모·피해 2배
        public (int poisonDmg, int bleedDmg) ProcessDotTick(bool dotDoubleTick = false)
        {
            int poison = 0, bleed = 0;

            foreach (var e in _statusEffects)
            {
                switch (e.Type)
                {
                    case StatusEffectType.Poison:
                        poison += e.TickDot();
                        if (dotDoubleTick && e.Stacks > 0) poison += e.TickDot();
                        break;
                    case StatusEffectType.Bleed:
                        bleed += e.TickDot();
                        if (dotDoubleTick && e.Stacks > 0) bleed += e.TickDot();
                        break;
                }
            }

            // BleedRaw 수익체감 틱: 실효% = raw/(raw+100), MaxHp 기반 피해, raw 1 감소
            if (_bleedRawTotal > 0)
            {
                int rawDmg = UnityEngine.Mathf.FloorToInt(_bleedRawTotal / (_bleedRawTotal + 100f) * MaxHp);
                bleed += rawDmg;
                _bleedRawTotal = UnityEngine.Mathf.Max(0, _bleedRawTotal - 1);
            }

            _statusEffects.RemoveAll(e => e.IsExpired);

            if (poison > 0) TakeDamage(poison);
            if (bleed  > 0) TakeDamage(bleed);

            return (poison, bleed);
        }
    }
}
