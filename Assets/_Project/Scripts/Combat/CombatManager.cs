using System.Collections.Generic;
using Match3.Core;
using Match3.Data;
using UnityEngine;
using UnityHFSM;

namespace Match3.Combat
{
    public class CombatManager : MonoBehaviour
    {
        [SerializeField] private PlayerEntity _player;
        [SerializeField] private EnemyEntity  _enemy;
        [SerializeField] private EnemyData    _enemyData;
        [SerializeField] private SkillData[]  _startingSkills;

        private StateMachine         _fsm;
        private bool                 _endTurnPressed;
        private bool                 _enemyActed;
        private bool                 _firstPlayerTurn;
        private List<SkillInstance>  _skills;
        private SkillExecutor        _executor;
        private int                  _bossPhaseIndex;
        private float                _enemyChargeMult = 1f; // Buff(차지) 액션 배율
        private bool                 _enemyFled;            // 적 도주 여부
        private int                  _demonKingComboIndex;  // 마왕 콤보 순서

        // ── Lifecycle ─────────────────────────────────────────────────────

        private void Awake()
        {
            BuildStateMachine();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<GemMatchedEvent>(OnGemMatched);
            EventBus.Subscribe<SwapExecutedEvent>(OnSwapExecuted);
            EventBus.Subscribe<PlayerHealedEvent>(OnPlayerHealed);
            EventBus.Subscribe<DamageEvent>(OnDamageDealt);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<GemMatchedEvent>(OnGemMatched);
            EventBus.Unsubscribe<SwapExecutedEvent>(OnSwapExecuted);
            EventBus.Unsubscribe<PlayerHealedEvent>(OnPlayerHealed);
            EventBus.Unsubscribe<DamageEvent>(OnDamageDealt);
        }

        private void Start()
        {
            var enemyData = CombatSetup.PendingEnemy ?? _enemyData;
            float hpMult  = CombatSetup.PendingNodeType == NodeType.Elite ? 1.5f : 1.0f;
            int  startShield   = CombatSetup.StartShieldBonus;
            int  swapBonus     = CombatSetup.SwapBonus;
            int  poisonOnHit   = CombatSetup.PoisonOnHitBonus;
            bool swapCarryover  = CombatSetup.SwapCarryover;
            int  playerMaxHp    = CombatSetup.PlayerMaxHp;
            int  playerCurrentHp = CombatSetup.PlayerCurrentHp;
            CombatSetup.PendingEnemy     = null;
            CombatSetup.PendingNodeType  = NodeType.Combat;
            CombatSetup.StartShieldBonus = 0;
            CombatSetup.SwapBonus        = 0;
            CombatSetup.PoisonOnHitBonus = 0;
            CombatSetup.SwapCarryover    = false;
            CombatSetup.PlayerMaxHp      = 0;
            CombatSetup.PlayerCurrentHp  = 0;

            if (enemyData != null)
                _enemy.Initialize(enemyData, hpMult);

            _bossPhaseIndex      = 0;
            _enemyChargeMult     = 1f;
            _enemyFled           = false;
            _demonKingComboIndex = 0;

            if (playerMaxHp > 0)   _player.InitFromRun(playerMaxHp, playerCurrentHp);
            if (startShield > 0)   _player.AddShield(startShield);
            if (swapBonus   > 0)   _player.AddSwapBonus(swapBonus);
            if (swapCarryover)     _player.SetSwapCarryover(true);
            _firstPlayerTurn = true;

            _executor = new SkillExecutor(_player, _enemy, poisonOnHit);
            _skills   = new List<SkillInstance>();

            // 기본 스킬 + 런 중 해금된 스킬 합산
            var allSkillData = new List<SkillData>();
            if (_startingSkills != null)
                foreach (var d in _startingSkills)
                    if (d != null) allSkillData.Add(d);
            foreach (var d in RunState.UnlockedSkills)
                if (!allSkillData.Contains(d)) allSkillData.Add(d);

            foreach (var data in allSkillData)
            {
                var inst = new SkillInstance(data);
                foreach (var mod in RunState.GetModifiers(data))
                    inst.AddModifier(mod);
                _skills.Add(inst);
            }

            _fsm.Init();

            // IceOuterOnEnter: 전투 시작 시 외곽 얼음 타일 생성
            if (enemyData != null && enemyData.SpecialBehavior.HasFlag(EnemySpecialBehavior.IceOuterOnEnter))
                EventBus.Emit(new SpawnBoardTileEvent { TileType = BoardTileType.Ice, Count = 14 });

            EventBus.Emit(new CombatStartedEvent
            {
                PlayerMaxHp     = _player.MaxHp,
                PlayerCurrentHp = _player.CurrentHp,
                PlayerShield    = _player.Shield,
                EnemyMaxHp      = _enemy.MaxHp,
                EnemyCurrentHp  = _enemy.CurrentHp,
                EnemyName       = _enemyData?.EnemyName ?? "???",
            });
            EmitSwapCount();
            EmitEnemyNextAction();
            EventBus.Emit(new SkillsReadyEvent { Skills = _skills, Executor = _executor });
        }

        private void Update()
        {
            _fsm.OnLogic();
        }

        // ── UI 버튼에서 호출 ──────────────────────────────────────────────

        public void OnEndTurnPressed()
        {
            if (_fsm.ActiveStateName != "PlayerInput") return;

            var unused = _player.FlushResources();
            EventBus.Emit(new TurnEndedEvent { UnusedResources = unused });
            EventBus.Emit(new ResourceChangedEvent { Resources = _player.Resources });
            _endTurnPressed = true;
        }

        // ── FSM ───────────────────────────────────────────────────────────

        private void BuildStateMachine()
        {
            _fsm = new StateMachine();

            _fsm.AddState("PlayerInput",   new State(onEnter: _ => EnterPlayerInput()));
            _fsm.AddState("PoisonTick",    new State(onEnter: _ => EnterPoisonTick()));
            _fsm.AddState("EnemyTurn",     new State(onEnter: _ => EnterEnemyTurn()));
            _fsm.AddState("CombatResult",  new State(onEnter: _ => EnterCombatResult()));

            _fsm.AddTransition("PlayerInput",  "CombatResult", _ => !_enemy.IsAlive || !_player.IsAlive);
            _fsm.AddTransition("PlayerInput",  "PoisonTick",   _ => _endTurnPressed);
            _fsm.AddTransition("PoisonTick",   "EnemyTurn",    _ => true);
            _fsm.AddTransition("EnemyTurn",    "CombatResult",
                _ => _enemyActed && (!_player.IsAlive || !_enemy.IsAlive || _enemyFled));
            _fsm.AddTransition("EnemyTurn",    "PlayerInput",
                _ => _enemyActed && _player.IsAlive && _enemy.IsAlive && !_enemyFled);

            _fsm.SetStartState("PlayerInput");
        }

        // ── State handlers ────────────────────────────────────────────────

        private void EnterPlayerInput()
        {
            _endTurnPressed = false;
            _player.ResetSwaps();
            _player.ResetTurnAttackBonus();
            _player.TickPlayerDebuffs();

            // 첫 플레이어 턴은 방어막 유지 (전투 시작 방어막 보호), 이후 소멸
            if (_firstPlayerTurn)
                _firstPlayerTurn = false;
            else
                _player.ExpireShield();
            EventBus.Emit(new PlayerHpChangedEvent
            {
                CurrentHp = _player.CurrentHp,
                MaxHp     = _player.MaxHp,
                Shield    = _player.Shield,
            });

            EmitSwapCount();
        }

        private void EnterPoisonTick()
        {
            // 플레이어 독 틱
            int playerPoisonDmg = _player.ProcessDotTick();
            if (playerPoisonDmg > 0)
            {
                EventBus.Emit(new DamageEvent { Amount = playerPoisonDmg, IsToPlayer = true });
                EventBus.Emit(new PlayerHpChangedEvent { CurrentHp = _player.CurrentHp, MaxHp = _player.MaxHp, Shield = _player.Shield });
            }

            if (!_enemy.IsAlive) return;

            var (poisonDmg, bleedDmg) = _enemy.ProcessDotTick();

            if (poisonDmg > 0)
                EventBus.Emit(new DamageEvent { Amount = poisonDmg, IsToPlayer = false });
            if (bleedDmg > 0)
                EventBus.Emit(new DamageEvent { Amount = bleedDmg, IsToPlayer = false });
            if (poisonDmg > 0 || bleedDmg > 0)
                EventBus.Emit(new EnemyHpChangedEvent { CurrentHp = _enemy.CurrentHp, MaxHp = _enemy.MaxHp });
        }

        private void EnterEnemyTurn()
        {
            _enemyActed = false;

            if (_enemy.IsAlive)
            {
                CheckBossPhaseTransition();
                HandlePreTurnSpecialBehaviors();

                if (_enemyFled || !_player.IsAlive) { _enemyActed = true; return; }

                // 부활 폭발 처리 (좀비)
                if (_enemy.ReviveExplodePending)
                {
                    _enemy.ClearReviveExplode();
                    int explosionDmg = Mathf.RoundToInt(
                        (_enemy.Data?.ActionSequence?.Length > 0 ? _enemy.Data.ActionSequence[0].Value : 10)
                        * (_enemy.Data?.ReviveExplosionMultiplier ?? 3));
                    _player.TakeDamage(explosionDmg);
                    EventBus.Emit(new DamageEvent { Amount = explosionDmg, IsToPlayer = true });
                    EventBus.Emit(new PlayerHpChangedEvent { CurrentHp = _player.CurrentHp, MaxHp = _player.MaxHp, Shield = _player.Shield });
                }
                else if (_enemy.IsAlive)
                {
                    ExecuteEnemyAction();
                }
            }

            _enemyActed = true;
        }

        private void HandlePreTurnSpecialBehaviors()
        {
            var sb = _enemy.Data?.SpecialBehavior ?? EnemySpecialBehavior.None;

            // 보스 방어막 재생
            if (sb.HasFlag(EnemySpecialBehavior.BossShieldPhase) && _enemy.BossShieldHp > 0)
            {
                int regen = Mathf.RoundToInt(_enemy.MaxHp * (_enemy.Data?.BossShieldRegenPercent ?? 0.05f));
                _enemy.RegenBossShield(regen);
            }
            // 보스 즉사 차징 카운트다운
            if (_enemy.IsBossCharging && _enemy.TickBossCharge())
            {
                _player.TakeDamage(_player.MaxHp * 999);
                EventBus.Emit(new DamageEvent { Amount = _player.MaxHp, IsToPlayer = true });
                EventBus.Emit(new PlayerHpChangedEvent { CurrentHp = _player.CurrentHp, MaxHp = _player.MaxHp, Shield = _player.Shield });
                return;
            }

            // 방어막 흡수 (망령)
            if (sb.HasFlag(EnemySpecialBehavior.ShieldAbsorb) && _player.Shield > 0)
            {
                int pct     = _enemy.Data?.ShieldAbsorbPercent ?? 50;
                int absorb  = Mathf.CeilToInt(_player.Shield * pct / 100f);
                int actual  = _player.AbsorbShield(absorb);
                if (actual > 0)
                {
                    _enemy.AddShield(actual);
                    EventBus.Emit(new PlayerHpChangedEvent { CurrentHp = _player.CurrentHp, MaxHp = _player.MaxHp, Shield = _player.Shield });
                }
            }

            // 용암 슬라임: HP 50% 이하 시 타일 생성
            if (sb.HasFlag(EnemySpecialBehavior.SpawnTilesAtHalfHp)
                && (float)_enemy.CurrentHp / _enemy.MaxHp <= 0.5f)
            {
                EventBus.Emit(new SpawnBoardTileEvent
                {
                    TileType = _enemy.Data?.SpawnTileType ?? BoardTileType.Rock,
                    Count    = _enemy.Data?.SpawnTileCount ?? 2,
                });
            }

            // 코볼트 도주
            if (sb.HasFlag(EnemySpecialBehavior.FleeAtThreshold))
            {
                bool justStarted = _enemy.TryStartFlee();
                if (_enemy.IsFleeStarted)
                {
                    _player.UseSwapForced();
                    EmitSwapCount();
                    bool escaped = _enemy.TickFlee();
                    if (escaped)
                    {
                        _enemyFled = true;
                        EventBus.Emit(new EnemyFleeEvent());
                        return;
                    }
                }
            }
        }

        private void CheckBossPhaseTransition()
        {
            if (!_enemy.Data.IsBoss) return;
            var phases = _enemy.Data.Phases;
            float hpPct = (float)_enemy.CurrentHp / _enemy.MaxHp;

            for (int i = phases.Length - 1; i > _bossPhaseIndex; i--)
            {
                if (hpPct <= phases[i].HpThreshold)
                {
                    _bossPhaseIndex = i;
                    _enemy.SetPhase(i);
                    OnBossPhaseChanged(i);
                    break;
                }
            }
        }

        private void OnBossPhaseChanged(int phaseIndex)
        {
            // BossShieldPhase: 새 페이즈에서 방어막 초기화
            if (_enemy.Data.SpecialBehavior.HasFlag(EnemySpecialBehavior.BossShieldPhase) && phaseIndex > 0)
            {
                int shieldAmt = Mathf.RoundToInt(_enemy.MaxHp * _enemy.Data.BossShieldPercent);
                _enemy.InitBossShield(shieldAmt);
            }
        }

        private void EnterCombatResult()
        {
            bool victory = !_enemy.IsAlive;
            int gold = 0;
            if (victory)
            {
                gold = _enemy.Data?.GoldDrop ?? 0;
                _player.ClearAccumulatedUnused();
            }
            EventBus.Emit(new RunEndEvent { IsVictory = victory, GoldEarned = gold, PlayerHpRemaining = _player.CurrentHp });
        }

        // ── Enemy action ──────────────────────────────────────────────────

        private void ExecuteEnemyAction()
        {
            var action = _enemy.CurrentAction;
            if (action == null) return;

            var sb = _enemy.Data?.SpecialBehavior ?? EnemySpecialBehavior.None;

            switch (action.ActionType)
            {
                case EnemyActionType.Attack:
                {
                    int hits = sb.HasFlag(EnemySpecialBehavior.EscalatingAttacks)
                        ? _enemy.CurrentAttackCount : 1;
                    for (int h = 0; h < hits; h++)
                        DoEnemyAttack(action.Value, sb);
                    if (sb.HasFlag(EnemySpecialBehavior.EscalatingAttacks))
                        _enemy.AdvanceAttackCount();
                    if (sb.HasFlag(EnemySpecialBehavior.ReduceSkillGaugeOnAttack))
                        _player.ReduceAllResources(_enemy.Data?.SkillGaugeReduceAmount ?? 2);
                    break;
                }

                case EnemyActionType.PoisonAttack:
                {
                    DoEnemyAttack(action.Value, sb);
                    int stacks = action.SecondaryValue > 0 ? action.SecondaryValue : 1;
                    _player.ApplyPoison(stacks, 1);
                    EventBus.Emit(new StatusEffectEvent { Type = StatusEffectType.Poison, Stacks = stacks, IsToPlayer = true });
                    if (sb.HasFlag(EnemySpecialBehavior.ReduceSkillGaugeOnAttack))
                        _player.ReduceAllResources(_enemy.Data?.SkillGaugeReduceAmount ?? 2);
                    break;
                }

                case EnemyActionType.WeakenAttack:
                {
                    DoEnemyAttack(action.Value, sb);
                    int weakPct = action.SecondaryValue > 0 ? action.SecondaryValue : 20;
                    _player.ApplyEnemyWeakness(weakPct, 2);
                    EventBus.Emit(new StatusEffectEvent { Type = StatusEffectType.Weakness, Stacks = 2, IsToPlayer = true });
                    break;
                }

                case EnemyActionType.WeakenPlayer:
                {
                    int pct      = action.Value > 0 ? action.Value : 20;
                    int duration = action.SecondaryValue > 0 ? action.SecondaryValue : 2;
                    _player.ApplyEnemyWeakness(pct, duration);
                    EventBus.Emit(new StatusEffectEvent { Type = StatusEffectType.Weakness, Stacks = duration, IsToPlayer = true });
                    break;
                }

                case EnemyActionType.IncreaseSkillCost:
                {
                    int amount   = action.Value > 0 ? action.Value : 1;
                    int duration = action.SecondaryValue > 0 ? action.SecondaryValue : 2;
                    _player.ApplySkillCostIncrease(amount, duration);
                    break;
                }

                case EnemyActionType.ShieldSelf:
                    _enemy.AddShield(action.Value);
                    EventBus.Emit(new EnemyHpChangedEvent { CurrentHp = _enemy.CurrentHp, MaxHp = _enemy.MaxHp });
                    break;

                case EnemyActionType.SpawnCursedTile:
                    EventBus.Emit(new SpawnBoardTileEvent { TileType = BoardTileType.Cursed, Count = action.Value });
                    break;

                case EnemyActionType.SpawnRockTile:
                    EventBus.Emit(new SpawnBoardTileEvent { TileType = BoardTileType.Rock, Count = action.Value });
                    break;

                case EnemyActionType.SpawnDecayTile:
                    EventBus.Emit(new SpawnBoardTileEvent { TileType = BoardTileType.Decay, Count = action.Value });
                    break;

                case EnemyActionType.SpawnIceTile:
                    EventBus.Emit(new SpawnBoardTileEvent { TileType = BoardTileType.Ice, Count = action.Value });
                    break;

                case EnemyActionType.MirrorAttack:
                {
                    SkillInstance atkSkill = null;
                    foreach (var s in _skills) if (s.Base.Category == SkillCategory.Attack) { atkSkill = s; break; }
                    int dmg = atkSkill != null ? atkSkill.Compute().Damage : 10;
                    DoEnemyAttack(dmg, sb);
                    break;
                }

                case EnemyActionType.MirrorDefense:
                {
                    SkillInstance defSkill = null;
                    foreach (var s in _skills) if (s.Base.Category == SkillCategory.Defense) { defSkill = s; break; }
                    int shield = defSkill != null ? defSkill.Compute().Shield : 10;
                    _enemy.AddShield(shield);
                    EventBus.Emit(new EnemyHpChangedEvent { CurrentHp = _enemy.CurrentHp, MaxHp = _enemy.MaxHp });
                    break;
                }

                case EnemyActionType.DemonKingCombo:
                {
                    int combo = _demonKingComboIndex % 3;
                    _demonKingComboIndex++;
                    switch (combo)
                    {
                        case 0: // 공격 + 방어막
                            DoEnemyAttack(action.Value, sb);
                            _enemy.AddShield(action.SecondaryValue);
                            break;
                        case 1: // 차지 + 플레이어 약화
                            _enemyChargeMult = 2f;
                            _player.ApplyEnemyWeakness(20, 2);
                            EventBus.Emit(new StatusEffectEvent { Type = StatusEffectType.Weakness, Stacks = 2, IsToPlayer = true });
                            break;
                        case 2: // 차지 + 저주 타일
                            _enemyChargeMult = 2f;
                            EventBus.Emit(new SpawnBoardTileEvent { TileType = BoardTileType.Cursed, Count = 2 });
                            break;
                    }
                    break;
                }

                case EnemyActionType.Buff:
                    _enemyChargeMult = action.SecondaryValue > 0
                        ? 1f + action.SecondaryValue / 100f
                        : 2f;
                    break;

                case EnemyActionType.HealSelf:
                    _enemy.Heal(action.Value);
                    EventBus.Emit(new EnemyHpChangedEvent { CurrentHp = _enemy.CurrentHp, MaxHp = _enemy.MaxHp });
                    break;

                case EnemyActionType.SealGemColor:
                    int sealDuration = action.SecondaryValue > 0 ? action.SecondaryValue : 2;
                    EventBus.Emit(new GemColorSealedEvent
                    {
                        Color    = (GemColor)action.Value,
                        Duration = sealDuration,
                    });
                    break;

                case EnemyActionType.Defense:
                case EnemyActionType.Debuff:
                case EnemyActionType.Special:
                    break;
            }

            _enemy.AdvanceAction();
            EmitEnemyNextAction();
        }

        // 적의 단일 타격 (공통 처리)
        private void DoEnemyAttack(int baseValue, EnemySpecialBehavior sb)
        {
            int dmg = Mathf.FloorToInt(baseValue * _enemyChargeMult * (1f - _enemy.WeaknessPercent / 100f));
            _enemyChargeMult = 1f;

            // 보스 방어막 검사 — 플레이어가 boss shield를 깰 때는 SkillExecutor 쪽에서 처리
            // 적이 공격할 때는 플레이어 방어막 체크
            if (sb.HasFlag(EnemySpecialBehavior.BonusDmgVsShield) && _player.Shield > 0)
                dmg = Mathf.RoundToInt(dmg * (_enemy.Data?.BonusDmgMultiplier ?? 1.5f));

            int prevShield = _player.Shield;

            if (sb.HasFlag(EnemySpecialBehavior.PierceShield))
                _player.TakeDamagePiercing(dmg);
            else
                _player.TakeDamage(dmg);

            int shieldAbsorbed = prevShield - _player.Shield;
            int hpDmg          = dmg - shieldAbsorbed;

            // SelfHealUnblockedDmg (화염 박쥐)
            if (sb.HasFlag(EnemySpecialBehavior.SelfHealUnblockedDmg) && hpDmg > 0)
            {
                _enemy.Heal(hpDmg);
                EventBus.Emit(new EnemyHpChangedEvent { CurrentHp = _enemy.CurrentHp, MaxHp = _enemy.MaxHp });
            }

            EventBus.Emit(new DamageEvent { Amount = dmg, IsToPlayer = true });
            EventBus.Emit(new PlayerHpChangedEvent
            {
                CurrentHp = _player.CurrentHp,
                MaxHp     = _player.MaxHp,
                Shield    = _player.Shield,
            });
        }

        private void EmitEnemyNextAction()
        {
            var action = _enemy.CurrentAction;
            EventBus.Emit(new EnemyCountdownChangedEvent
            {
                ActionType  = action?.ActionType ?? EnemyActionType.Attack,
                ActionValue = action?.Value ?? 0,
            });
        }

        private void EmitSwapCount()
        {
            EventBus.Emit(new SwapUsedEvent
            {
                SwapsRemaining = _player.SwapsRemaining,
                SwapsPerTurn   = _player.SwapsPerTurn,
            });
        }

        // ── EventBus handlers ─────────────────────────────────────────────

        // 연쇄 배율: 1.0 → 1.5 → 2.0 → 2.0 고정 (플레이테스트 후 SO로 추출)
        private static float ChainMultiplier(int chainIndex) => chainIndex switch
        {
            0 => 1.0f,
            1 => 1.5f,
            _ => 2.0f,
        };

        private void OnGemMatched(GemMatchedEvent evt)
        {
            // 자원 누적 (연쇄 배율 적용)
            int amount = Mathf.Max(1, Mathf.RoundToInt(evt.Count * ChainMultiplier(evt.ChainIndex)));
            _player.AddResource(evt.Color, amount);
            EventBus.Emit(new ResourceChangedEvent { Resources = _player.Resources });
        }

        private void OnSwapExecuted(SwapExecutedEvent _)
        {
            _player.UseSwap();
            EmitSwapCount();
        }

        private void OnPlayerHealed(PlayerHealedEvent evt)
        {
            // HealWithPlayerHeal (화염 골렘): 플레이어가 회복하면 적도 동량 회복
            if (!_enemy.IsAlive) return;
            if (_enemy.Data?.SpecialBehavior.HasFlag(EnemySpecialBehavior.HealWithPlayerHeal) == true)
            {
                _enemy.Heal(evt.Amount);
                EventBus.Emit(new EnemyHpChangedEvent { CurrentHp = _enemy.CurrentHp, MaxHp = _enemy.MaxHp });
            }
        }

        private void OnDamageDealt(DamageEvent evt)
        {
            // PoisonReflectOnHit (버섯 몬스터): 적이 피해 받을 때 플레이어에 독 1스택 반사
            if (evt.IsToPlayer) return;
            if (!_enemy.IsAlive) return;
            if (_enemy.Data?.SpecialBehavior.HasFlag(EnemySpecialBehavior.PoisonReflectOnHit) == true)
            {
                _player.ApplyPoison(1, 1);
                EventBus.Emit(new StatusEffectEvent { Type = StatusEffectType.Poison, Stacks = 1, IsToPlayer = true });
            }
        }
    }
}
