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
                if (_data?.Phases != null && _data.Phases.Length > 0)
                    return _data.Phases[_phaseIndex].ActionSequence;
                return _data?.ActionSequence;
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
            if (_data?.ActionSequence?.Length > 0)
                _actionIndex = (_actionIndex + 1) % _data.ActionSequence.Length;

            // 약화 턴 감소
            foreach (var e in _statusEffects)
                if (e.Type == StatusEffectType.Weakness) e.TickDuration();
            _statusEffects.RemoveAll(e => e.IsExpired);
        }

        // ── 상태이상 적용 ─────────────────────────────────────────────────

        public void ApplyPoison(int stacks, int damagePerStack)
        {
            foreach (var e in _statusEffects) if (e.Type == StatusEffectType.Poison) { e.AddStacks(stacks); return; }
            _statusEffects.Add(new StatusEffect(StatusEffectType.Poison, damagePerStack, stacks: stacks));
        }

        public void ApplyBleed(int stacks, int damagePerStack)
        {
            foreach (var e in _statusEffects) if (e.Type == StatusEffectType.Bleed) { e.AddStacks(stacks); return; }
            _statusEffects.Add(new StatusEffect(StatusEffectType.Bleed, damagePerStack, stacks: stacks));
        }

        public void ApplyWeakness(int percent, int duration)
        {
            foreach (var e in _statusEffects) if (e.Type == StatusEffectType.Weakness) { e.AddDuration(duration); return; }
            _statusEffects.Add(new StatusEffect(StatusEffectType.Weakness, percent, duration: duration));
        }

        // ── DOT 틱 (플레이어 턴 종료 후 호출) ────────────────────────────

        // 반환값: (독 피해, 출혈 피해)
        public (int poisonDmg, int bleedDmg) ProcessDotTick()
        {
            int poison = 0, bleed = 0;

            foreach (var e in _statusEffects)
            {
                switch (e.Type)
                {
                    case StatusEffectType.Poison: poison += e.TickDot(); break;
                    case StatusEffectType.Bleed:  bleed  += e.TickDot(); break;
                }
            }

            _statusEffects.RemoveAll(e => e.IsExpired);

            if (poison > 0) TakeDamage(poison);
            if (bleed  > 0) TakeDamage(bleed);

            return (poison, bleed);
        }
    }
}
