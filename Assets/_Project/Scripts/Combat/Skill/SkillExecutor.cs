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

        public SkillExecutor(PlayerEntity player, EnemyEntity enemy,
            int   poisonOnHitBonus  = 0,
            float attackBonusPct    = 0f,
            int   attackBonusPerHit = 0,
            int   healSkillBonus    = 0,
            int   poisonSkillBonus  = 0,
            int   shieldFlatBonus   = 0,
            int   skillResourceBonus = 0,
            int   skillHpCost       = 0,
            float skillHpCostMult   = 1f)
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
        }

        // 실행 가능 여부 (자원 충족 확인)
        public bool CanExecute(SkillInstance skill)
        {
            var computed = skill.Compute();
            return HasEnoughResources(skill, computed);
        }

        // 스킬 실행
        public void Execute(SkillInstance skill)
        {
            var computed = skill.Compute();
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

            // 스킬 사용 시 빨강 자원 +N
            if (_skillResourceBonus > 0)
            {
                _player.AddResource(GemColor.Red, _skillResourceBonus);
                EventBus.Emit(new ResourceChangedEvent { Resources = _player.Resources });
            }

            // 효과 실행
            switch (skill.Base.Category)
            {
                case SkillCategory.Attack:
                    ExecuteAttack(computed);
                    break;
                case SkillCategory.Defense:
                    ExecuteDefense(computed);
                    break;
                case SkillCategory.Heal:
                    ExecuteHeal(computed);
                    break;
                case SkillCategory.Buff:
                    ExecuteBuff(computed);
                    break;
                case SkillCategory.Debuff:
                    break;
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

        // ── 효과 처리 ─────────────────────────────────────────────────────

        private void ExecuteAttack(ComputedSkill c)
        {
            // 플레이어 약화 적용 (적 디버프에 의한)
            float weaknessReduction = 1f - _player.EnemyWeaknessPercent / 100f;
            float attackMult        = 1f + _attackBonusPct / 100f;
            int totalDmg = 0;
            for (int i = 0; i < c.Hits; i++)
            {
                int perHit = Mathf.Max(0, (int)((c.Damage + _player.TurnAttackBonus) * weaknessReduction * attackMult));
                _enemy.TakeDamage(perHit);
                totalDmg += perHit;
                EventBus.Emit(new DamageEvent { Amount = perHit, IsToPlayer = false });
                if (_attackBonusPerHit > 0) _player.AddTurnAttackBonus(_attackBonusPerHit);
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
        }

        private void ExecuteDefense(ComputedSkill c)
        {
            int shield = c.Shield + _shieldFlatBonus;
            if (shield > 0)
            {
                _player.AddShield(shield);
                EventBus.Emit(new PlayerHpChangedEvent { CurrentHp = _player.CurrentHp, MaxHp = _player.MaxHp, Shield = _player.Shield });
            }
        }

        private void ExecuteHeal(ComputedSkill c)
        {
            int heal = c.Heal + _healSkillBonus;
            if (heal > 0)
            {
                _player.Heal(heal);
                EventBus.Emit(new PlayerHpChangedEvent { CurrentHp = _player.CurrentHp, MaxHp = _player.MaxHp, Shield = _player.Shield });
                EventBus.Emit(new PlayerHealedEvent { Amount = heal });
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
            if (c.WeaknessPercent > 0 && c.WeaknessDuration > 0)
            {
                _enemy.ApplyWeakness(c.WeaknessPercent, c.WeaknessDuration);
                EventBus.Emit(new StatusEffectEvent { Type = StatusEffectType.Weakness, Stacks = c.WeaknessDuration, IsToPlayer = false });
                changed = true;
            }

            if (changed)
                EventBus.Emit(new EnemyHpChangedEvent { CurrentHp = _enemy.CurrentHp, MaxHp = _enemy.MaxHp });
        }

        private void ExecuteBuff(ComputedSkill c)
        {
            if (c.AttackBonus > 0)
                _player.AddTurnAttackBonus(c.AttackBonus);
        }

        // ── 유틸 ─────────────────────────────────────────────────────────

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
    }
}
