using System;
using Match3.Core;
using Match3.Data;
using UnityEngine;

namespace Match3.Combat
{
    // 스킬 실행: 코스트 검증 → 소비 → 효과 적용 → 이벤트 발행
    public class SkillExecutor
    {
        public  int           PlayerRelicCostDelta => _player.RelicCostDelta;
        private readonly PlayerEntity _player;
        private readonly EnemyEntity  _enemy;
        private readonly int          _poisonOnHitBonus;
        private readonly float        _attackBonusPct;
        private readonly int          _attackBonusPerHit;
        private readonly int          _healSkillBonus;
        private readonly int          _poisonSkillBonus;
        private readonly int          _shieldFlatBonus;
        private readonly int          _skillResourceBonus;
        private readonly int          _skillHpCost;
        private readonly float        _skillHpCostMult;
        private readonly Action       _afterEnemyHpDamage;

        // ── ComboBonus ────────────────────────────────────────────────────
        private bool _isComboActive;
        public void SetComboActive(bool v) => _isComboActive = v;

        // ── GoldOnUse 누적 (CombatManager가 전투 종료 시 소비) ────────────
        private int _pendingGold;
        public int ConsumePendingGold() { int g = _pendingGold; _pendingGold = 0; return g; }

        // ── 반응형 방어 효과 (CombatManager 피격/턴 전환 처리에서 사용) ─────
        public int  ActiveThorns        { get; private set; }
        public int  ActiveCounterAttack { get; private set; }
        public bool HasShieldPersist    { get; private set; }

        public SkillExecutor(PlayerEntity player, EnemyEntity enemy,
            int   poisonOnHitBonus  = 0,
            float attackBonusPct    = 0f,
            int   attackBonusPerHit = 0,
            int   healSkillBonus    = 0,
            int   poisonSkillBonus  = 0,
            int   shieldFlatBonus   = 0,
            int   skillResourceBonus = 0,
            int   skillHpCost       = 0,
            float skillHpCostMult   = 1f,
            Action afterEnemyHpDamage = null)
        {
            _player             = player;
            _enemy              = enemy;
            _poisonOnHitBonus   = poisonOnHitBonus;
            _attackBonusPct     = attackBonusPct;
            _attackBonusPerHit  = attackBonusPerHit;
            _healSkillBonus     = healSkillBonus;
            _poisonSkillBonus   = poisonSkillBonus;
            _shieldFlatBonus    = shieldFlatBonus;
            _skillResourceBonus = skillResourceBonus;
            _skillHpCost        = skillHpCost;
            _skillHpCostMult    = skillHpCostMult;
            _afterEnemyHpDamage = afterEnemyHpDamage;
        }

        // 실행 가능 여부 (자원 충족 확인)
        public bool CanExecute(SkillInstance skill)
        {
            var computed = skill.Compute(MakeContext());
            return HasEnoughResources(skill, computed);
        }

        // 스킬 실행
        public void Execute(SkillInstance skill)
        {
            var computed = skill.Compute(MakeContext());
            if (!HasEnoughResources(skill, computed)) return;

            // 코스트 소비
            if (skill.Base.Costs == null) return;
            foreach (var cost in skill.Base.Costs)
            {
                int required = ScaleCost(cost.Amount, computed.CostScale, computed.CostFlatDelta + _player.SkillCostBonus + _player.RelicCostDelta);
                _player.ConsumeResource(cost.Color, required);
            }

            // 저주 유물 HP 코스트 + 효과 배율
            if (_skillHpCost > 0)
            {
                _player.TakeDamage(_skillHpCost);
                EventBus.Emit(new PlayerHpChangedEvent { CurrentHp = _player.CurrentHp, MaxHp = _player.MaxHp, Shield = _player.Shield });
                if (_skillHpCostMult != 1f)
                {
                    computed.Damage       = Mathf.RoundToInt(computed.Damage       * _skillHpCostMult);
                    computed.Heal         = Mathf.RoundToInt(computed.Heal         * _skillHpCostMult);
                    computed.Shield       = Mathf.RoundToInt(computed.Shield       * _skillHpCostMult);
                    computed.PoisonStacks = Mathf.RoundToInt(computed.PoisonStacks * _skillHpCostMult);
                    computed.BleedStacks  = Mathf.RoundToInt(computed.BleedStacks  * _skillHpCostMult);
                }
            }

            // ComboBonus: 연쇄 중이면 주요 수치 스케일업
            if (_isComboActive && computed.ComboBonus > 0)
            {
                float scale          = 1f + computed.ComboBonus;
                computed.Damage      = Mathf.RoundToInt(computed.Damage      * scale);
                computed.Heal        = Mathf.RoundToInt(computed.Heal        * scale);
                computed.Shield      = Mathf.RoundToInt(computed.Shield      * scale);
                computed.AttackBonus = Mathf.RoundToInt(computed.AttackBonus * scale);
            }

            // 스킬 사용 시 빨강 자원 +N (렐릭 효과)
            if (_skillResourceBonus > 0)
            {
                _player.AddResource(GemColor.Red, _skillResourceBonus);
                EventBus.Emit(new ResourceChangedEvent { Resources = _player.Resources });
            }

            // ResourceOnUse: 스킬 사용 시 주색 자원 +N
            if (computed.ResourceOnUse > 0)
            {
                _player.AddResource(PrimaryColor(skill), computed.ResourceOnUse);
                EventBus.Emit(new ResourceChangedEvent { Resources = _player.Resources });
            }

            // GoldOnUse: 스킬 사용 시 골드 누적 (EnterCombatResult에서 정산)
            if (computed.GoldOnUse > 0)
                _pendingGold += computed.GoldOnUse;

            // SwapOnUse: 스킬 사용 시 스왑 +N
            if (computed.SwapOnUse > 0)
            {
                _player.AddBonusSwap(computed.SwapOnUse);
                EventBus.Emit(new SwapUsedEvent { SwapsRemaining = _player.SwapsRemaining, SwapsPerTurn = _player.SwapsPerTurn });
            }

            // 효과 실행
            switch (skill.Base.Category)
            {
                case SkillCategory.Attack:
                    ExecuteAttack(computed, skill);
                    break;
                case SkillCategory.Defense:
                    ExecuteDefense(computed, skill);
                    break;
                case SkillCategory.Heal:
                    ExecuteHeal(computed, skill);
                    break;
                case SkillCategory.Buff:
                    ExecuteBuff(computed);
                    break;
                case SkillCategory.Debuff:
                    break; // 상태이상은 아래 ApplyStatusEffects에서 처리
            }

            // ResourceReturn: 사용 후 주색 자원 +N 반환
            if (computed.ResourceReturn > 0)
            {
                _player.AddResource(PrimaryColor(skill), computed.ResourceReturn);
                EventBus.Emit(new ResourceChangedEvent { Resources = _player.Resources });
            }

            // 상태이상은 카테고리와 무관하게 ComputedSkill 값이 있으면 항상 적용
            ApplyStatusEffects(computed);

            if (skill.Base.WeightBonusAmount > 0)
                EventBus.Emit(new GemWeightChangedEvent
                {
                    Color = skill.Base.WeightBonusColor,
                    Delta = skill.Base.WeightBonusAmount,
                });

            EventBus.Emit(new SkillUsedEvent());
            EventBus.Emit(new ResourceChangedEvent { Resources = _player.Resources });
        }

        // 턴 전환 시 반응형 효과 초기화 (CombatManager → EnterPlayerInput에서 호출)
        public void ResetReactiveDefense()
        {
            ActiveThorns        = 0;
            ActiveCounterAttack = 0;
            HasShieldPersist    = false;
        }

        // ── 효과 처리 ─────────────────────────────────────────────────────

        private void ExecuteAttack(ComputedSkill c, SkillInstance skill)
        {
            // 플레이어 약화 적용 (적 디버프에 의한)
            float weaknessReduction = 1f - _player.EnemyWeaknessPercent / 100f;
            float attackMult        = 1f + _attackBonusPct / 100f;

            // CurseAmplify: 디버프 중인 적에게 데미지 증폭
            float curseAmp = c.CurseAmplify > 0 && EnemyHasAnyDebuff() ? 1f + c.CurseAmplify : 1f;

            // ExecuteMultiplier: 적 HP 25% 이하 시 처형 배율
            float execMult = c.ExecuteMultiplier > 0 && _enemy.CurrentHp <= _enemy.MaxHp * 0.25f
                ? c.ExecuteMultiplier : 1f;

            int totalDmg = 0;
            for (int i = 0; i < c.Hits; i++)
            {
                int perHit = Mathf.Max(0, (int)((c.Damage + _player.TurnAttackBonus) * weaknessReduction * attackMult * curseAmp * execMult));
                ApplyDamageToEnemy(perHit);
                totalDmg += perHit;
                EventBus.Emit(new DamageEvent { Amount = perHit, IsToPlayer = false });
                if (_attackBonusPerHit > 0) _player.AddTurnAttackBonus(_attackBonusPerHit);

                // Lifesteal: 타격마다 HP 회복
                if (c.Lifesteal > 0)
                {
                    _player.Heal(c.Lifesteal);
                    EventBus.Emit(new PlayerHpChangedEvent { CurrentHp = _player.CurrentHp, MaxHp = _player.MaxHp, Shield = _player.Shield });
                }

                // ResourceOnHit: 타격마다 주색 자원 +N (루프 후 이벤트 일괄 발행)
                if (c.ResourceOnHit > 0)
                    _player.AddResource(PrimaryColor(skill), c.ResourceOnHit);
            }

            // VenomStrike: 독 중인 적에게 추가 플랫 데미지
            if (c.VenomStrike > 0 && EnemyIsPoisoned())
            {
                ApplyDamageToEnemy(c.VenomStrike);
                totalDmg += c.VenomStrike;
                EventBus.Emit(new DamageEvent { Amount = c.VenomStrike, IsToPlayer = false });
            }

            // WeaknessStrike: 약화 중인 적에게 약화 남은 턴만큼 추가 데미지
            if (c.WeaknessStrike && _enemy.WeaknessPercent > 0)
            {
                int bonus = GetEnemyWeaknessDuration();
                if (bonus > 0)
                {
                    ApplyDamageToEnemy(bonus);
                    totalDmg += bonus;
                    EventBus.Emit(new DamageEvent { Amount = bonus, IsToPlayer = false });
                }
            }

            EventBus.Emit(new EnemyHpChangedEvent { CurrentHp = _enemy.CurrentHp, MaxHp = _enemy.MaxHp });

            // BurnPerDamage 처리
            if (c.BurnPerDamage > 0)
            {
                int burnStacks = totalDmg / c.BurnPerDamage;
                if (burnStacks > 0)
                    EventBus.Emit(new StatusEffectEvent { Type = StatusEffectType.Burn, Stacks = burnStacks, IsToPlayer = false });
            }

            // 렐릭 PoisonOnHit 처리 (타격 횟수 × 보너스)
            if (_poisonOnHitBonus > 0)
            {
                int poisonStacks = c.Hits * _poisonOnHitBonus;
                _enemy.ApplyPoison(poisonStacks, 1);
                EventBus.Emit(new StatusEffectEvent { Type = StatusEffectType.Poison, Stacks = poisonStacks, IsToPlayer = false });
            }

            // ResourceOnHit 자원 변경 이벤트 (루프 중 누적분 일괄 알림)
            if (c.ResourceOnHit > 0)
                EventBus.Emit(new ResourceChangedEvent { Resources = _player.Resources });
        }

        private void ExecuteDefense(ComputedSkill c, SkillInstance skill)
        {
            int shield = c.Shield + _shieldFlatBonus;
            if (shield > 0)
            {
                _player.AddShield(shield);
                EventBus.Emit(new PlayerHpChangedEvent { CurrentHp = _player.CurrentHp, MaxHp = _player.MaxHp, Shield = _player.Shield });

                // HealOnShield: 방어막 부여 시 HP 회복
                if (c.HealOnShield > 0)
                {
                    _player.Heal(c.HealOnShield);
                    EventBus.Emit(new PlayerHpChangedEvent { CurrentHp = _player.CurrentHp, MaxHp = _player.MaxHp, Shield = _player.Shield });
                }

                // ResourceOnShield: 방어막 부여 시 주색 자원 +N
                if (c.ResourceOnShield > 0)
                {
                    _player.AddResource(PrimaryColor(skill), c.ResourceOnShield);
                    EventBus.Emit(new ResourceChangedEvent { Resources = _player.Resources });
                }
            }

            // 반응형 방어 효과 누적 (CombatManager 피격 시 사용)
            if (c.Thorns > 0)        ActiveThorns        += c.Thorns;
            if (c.CounterAttack > 0) ActiveCounterAttack += c.CounterAttack;
            if (c.ShieldPersist)     HasShieldPersist     = true;
        }

        private void ExecuteHeal(ComputedSkill c, SkillInstance skill)
        {
            int heal = c.Heal + _healSkillBonus;

            // DoubleHealChance: 확률로 회복량 2배
            if (c.DoubleHealChance > 0 && UnityEngine.Random.Range(0f, 1f) < c.DoubleHealChance)
                heal *= 2;

            if (heal > 0)
            {
                _player.Heal(heal);
                EventBus.Emit(new PlayerHpChangedEvent { CurrentHp = _player.CurrentHp, MaxHp = _player.MaxHp, Shield = _player.Shield });
                EventBus.Emit(new PlayerHealedEvent { Amount = heal });

                // HealShield: 힐 시 방어막 +N
                if (c.HealShield > 0)
                {
                    _player.AddShield(c.HealShield);
                    EventBus.Emit(new PlayerHpChangedEvent { CurrentHp = _player.CurrentHp, MaxHp = _player.MaxHp, Shield = _player.Shield });
                }

                // ResourceOnHeal: 힐 시 주색 자원 +N
                if (c.ResourceOnHeal > 0)
                {
                    _player.AddResource(PrimaryColor(skill), c.ResourceOnHeal);
                    EventBus.Emit(new ResourceChangedEvent { Resources = _player.Resources });
                }

                // HealAttack: 힐 시 적에게도 N 데미지
                if (c.HealAttack > 0)
                {
                    ApplyDamageToEnemy(c.HealAttack);
                    EventBus.Emit(new DamageEvent { Amount = c.HealAttack, IsToPlayer = false });
                    EventBus.Emit(new EnemyHpChangedEvent { CurrentHp = _enemy.CurrentHp, MaxHp = _enemy.MaxHp });
                }
            }

            // PoisonCleanse: 힐 시 플레이어 독 1스택 제거
            if (c.PoisonCleanse)
            {
                int previousPoisonStacks = _player.PoisonStacks;
                _player.CleansePoisonStack(1);
                if (_player.PoisonStacks != previousPoisonStacks)
                    EmitPlayerStatusChanged();
            }
        }

        private void ApplyStatusEffects(ComputedSkill c)
        {
            bool changed = false;

            if (c.PoisonStacks > 0 || _poisonSkillBonus > 0)
            {
                int stacks = c.PoisonStacks + _poisonSkillBonus;
                if (stacks > 0)
                {
                    _enemy.ApplyPoison(stacks, c.PoisonDamage > 0 ? c.PoisonDamage : 1);
                    EventBus.Emit(new StatusEffectEvent { Type = StatusEffectType.Poison, Stacks = stacks, IsToPlayer = false });
                    changed = true;
                }
            }
            if (c.BleedStacks > 0)
            {
                _enemy.ApplyBleed(c.BleedStacks, c.BleedDamage);
                EventBus.Emit(new StatusEffectEvent { Type = StatusEffectType.Bleed, Stacks = c.BleedStacks, IsToPlayer = false });
                changed = true;
            }
            if (c.BleedRawPercent > 0)
            {
                _enemy.ApplyBleedRaw(c.BleedRawPercent);
                EventBus.Emit(new StatusEffectEvent { Type = StatusEffectType.Bleed, Stacks = c.BleedRawPercent, IsToPlayer = false });
                changed = true;
            }
            if (c.WeaknessPercent > 0 && c.WeaknessDuration > 0)
            {
                _enemy.ApplyWeakness(c.WeaknessPercent, c.WeaknessDuration);
                EventBus.Emit(new StatusEffectEvent { Type = StatusEffectType.Weakness, Stacks = c.WeaknessDuration, IsToPlayer = false });
                changed = true;
            }

            if (changed)
            {
                EventBus.Emit(new EnemyHpChangedEvent { CurrentHp = _enemy.CurrentHp, MaxHp = _enemy.MaxHp });
                var list     = _enemy.StatusEffects;
                var snapshot = new StatusEffect[list.Count];
                for (int i = 0; i < list.Count; i++) snapshot[i] = list[i];
                EventBus.Emit(new EnemyStatusChangedEvent { ActiveEffects = snapshot });
            }
        }

        private void EmitPlayerStatusChanged()
        {
            EventBus.Emit(new PlayerStatusChangedEvent
            {
                PoisonStacks       = _player.PoisonStacks,
                PoisonDmgPerStack  = _player.PoisonDmgPerStack,
                WeaknessPercent    = _player.EnemyWeaknessPercent,
                WeaknessDuration   = _player.WeaknessDuration,
                SkillCostBonus     = _player.SkillCostBonus,
                SkillCostDuration  = _player.SkillCostBonusDuration,
            });
        }

        private void ExecuteBuff(ComputedSkill c)
        {
            if (c.AttackBonus > 0)
                _player.AddTurnAttackBonus(c.AttackBonus, c.BuffDurationBonus);

            // ShieldOnBuff: 버프 사용 시 방어막 +N
            if (c.ShieldOnBuff > 0)
            {
                _player.AddShield(c.ShieldOnBuff);
                EventBus.Emit(new PlayerHpChangedEvent { CurrentHp = _player.CurrentHp, MaxHp = _player.MaxHp, Shield = _player.Shield });
            }

            // HealOnBuff: 버프 사용 시 HP +N
            if (c.HealOnBuff > 0)
            {
                _player.Heal(c.HealOnBuff);
                EventBus.Emit(new PlayerHpChangedEvent { CurrentHp = _player.CurrentHp, MaxHp = _player.MaxHp, Shield = _player.Shield });
            }

            // SwapOnBuff: 버프 사용 시 스왑 +N
            if (c.SwapOnBuff > 0)
            {
                _player.AddBonusSwap(c.SwapOnBuff);
                EventBus.Emit(new SwapUsedEvent { SwapsRemaining = _player.SwapsRemaining, SwapsPerTurn = _player.SwapsPerTurn });
            }
        }

        // ── 유틸 ─────────────────────────────────────────────────────────

        private void ApplyDamageToEnemy(int amount)
        {
            int damage = Mathf.Max(0, amount);
            if (damage <= 0)
                return;

            int hpBefore = _enemy.CurrentHp;
            _enemy.TakeDamage(damage);
            if (_enemy.IsAlive && _enemy.CurrentHp < hpBefore)
                _afterEnemyHpDamage?.Invoke();
        }

        private bool HasEnoughResources(SkillInstance skill, ComputedSkill computed)
        {
            if (skill.Base.Costs == null) return true;
            foreach (var cost in skill.Base.Costs)
            {
                int required = ScaleCost(cost.Amount, computed.CostScale, computed.CostFlatDelta + _player.SkillCostBonus + _player.RelicCostDelta);
                if (_player.GetResource(cost.Color) < required) return false;
            }
            return true;
        }

        public static int ScaleCost(int baseCost, float scale, int flatDelta)
        {
            if (baseCost <= 0) return 0;
            int scaled = (int)(baseCost * scale) + flatDelta;
            return Mathf.Max(1, scaled);
        }

        private CombatContext MakeContext() => new CombatContext
        {
            PlayerCurrentHp = _player.CurrentHp,
            PlayerMaxHp     = _player.MaxHp,
            EnemyCurrentHp  = _enemy.CurrentHp,
            EnemyMaxHp      = _enemy.MaxHp,
        };

        private static GemColor PrimaryColor(SkillInstance skill)
            => skill.Base.Costs != null && skill.Base.Costs.Length > 0
                ? skill.Base.Costs[0].Color
                : GemColor.Red;

        private bool EnemyIsPoisoned()
        {
            foreach (var e in _enemy.StatusEffects)
                if (e.Type == StatusEffectType.Poison && !e.IsExpired) return true;
            return false;
        }

        private bool EnemyHasAnyDebuff()
        {
            foreach (var e in _enemy.StatusEffects)
                if (!e.IsExpired) return true;
            return false;
        }

        private int GetEnemyWeaknessDuration()
        {
            int max = 0;
            foreach (var e in _enemy.StatusEffects)
                if (e.Type == StatusEffectType.Weakness && !e.IsExpired)
                    max = Mathf.Max(max, e.Duration);
            return max;
        }
    }
}
