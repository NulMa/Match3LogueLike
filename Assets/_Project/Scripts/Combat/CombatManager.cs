using System.Collections;
using System.Collections.Generic;
using Match3.Core;
using Match3.Data;
using UnityEngine;
using UnityHFSM;

namespace Match3.Combat
{
    public class CombatManager : MonoBehaviour
    {
        private static readonly bool DebugTurnFlow = false;
        private const float EnemyAttackImpactDelaySeconds = 0.28f;
        private const float EnemyAttackFrameSeconds = 0.07f;
        private const float EnemyDeathFrameSeconds = 0.10f;

        [SerializeField] private PlayerEntity _player;
        [SerializeField] private EnemyEntity  _enemy;
        [SerializeField] private EnemyData    _enemyData;
        [SerializeField] private SkillData[]  _startingSkills;

        private StateMachine         _fsm;
        private bool                 _endTurnPressed;
        private bool                 _enemyActed;
        private bool                 _firstPlayerTurn;
        private bool                 _colorCarryover;
        private GemColor?            _carryoverColor;   // 전 턴 마지막 매칭 색
        private GemColor             _lastMatchedColor; // 이번 턴 마지막 매칭 색
        private List<SkillInstance>  _skills;
        private SkillExecutor        _executor;
        private Coroutine            _enemyActionRoutine;
        private int                  _bossPhaseIndex;
        private float                _enemyChargeMult = 1f; // Buff(차지) 액션 배율
        private bool                 _enemyFled;            // 적 도주 여부
        private int                  _demonKingComboIndex;  // 마왕 콤보 순서

        // ── 렐릭 전투 효과 ────────────────────────────────────────────────
        private int   _lowHpDmgReduction;
        private float _healOnUnblockedDmgPct;
        private int   _bonusSwapInterval;
        private int   _goldPerUnusedGem;
        private bool  _dotDoubleTick;
        private int   _turnCount;          // 플레이어 턴 횟수 (BonusSwapInterval용)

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
            EventBus.Subscribe<BoardChainCompletedEvent>(OnBoardChainCompleted);
            EventBus.Subscribe<SkillUsedEvent>(OnSkillUsed);
        }

        private void OnDisable()
        {
            if (_enemyActionRoutine != null)
            {
                StopCoroutine(_enemyActionRoutine);
                _enemyActionRoutine = null;
            }

            EventBus.Unsubscribe<GemMatchedEvent>(OnGemMatched);
            EventBus.Unsubscribe<SwapExecutedEvent>(OnSwapExecuted);
            EventBus.Unsubscribe<PlayerHealedEvent>(OnPlayerHealed);
            EventBus.Unsubscribe<DamageEvent>(OnDamageDealt);
            EventBus.Unsubscribe<BoardChainCompletedEvent>(OnBoardChainCompleted);
            EventBus.Unsubscribe<SkillUsedEvent>(OnSkillUsed);
        }

        private void Start()
        {
            var pendingEnemy = CombatSetup.PendingEnemy;
            var enemyData = pendingEnemy != null ? pendingEnemy : _enemyData;
            float hpMult  = CombatSetup.PendingNodeType == NodeType.Elite ? 1.5f : 1.0f;
            int  startShield   = CombatSetup.StartShieldBonus;
            int  swapBonus     = CombatSetup.SwapBonus;
            int  poisonOnHit   = CombatSetup.PoisonOnHitBonus;
            bool swapCarryover  = CombatSetup.SwapCarryover;
            int  swapCarryoverMax = CombatSetup.SwapCarryoverMax;
            int  playerMaxHp    = CombatSetup.PlayerMaxHp;
            int  playerCurrentHp = CombatSetup.PlayerCurrentHp;
            // 전투 시작 즉시 적용
            int  healAtStart      = CombatSetup.HealAtCombatStart;
            int  enterWeaken      = CombatSetup.EnterWeakenTurns;
            int  startResource    = CombatSetup.StartResourceBonus;
            int  firstTurnCostDown = CombatSetup.FirstTurnCostDown;
            // SkillExecutor 전달
            float attackBonusPct    = CombatSetup.AttackBonusPct;
            int   attackBonusPerHit = CombatSetup.AttackBonusPerHit;
            int   healSkillBonus    = CombatSetup.HealSkillBonus;
            int   poisonSkillBonus  = CombatSetup.PoisonSkillBonus;
            int   shieldFlatBonus   = CombatSetup.ShieldFlatBonus;
            int   skillResourceBonus = CombatSetup.SkillResourceBonus;
            int   skillHpCost       = CombatSetup.SkillHpCost;
            float skillHpCostMult   = CombatSetup.SkillHpCostMult;
            int   costReductionAll  = CombatSetup.CostReductionAll;
            // CombatManager 전용
            _lowHpDmgReduction     = CombatSetup.LowHpDmgReduction;
            _healOnUnblockedDmgPct = CombatSetup.HealOnUnblockedDmgPct;
            _bonusSwapInterval     = CombatSetup.BonusSwapInterval;
            _goldPerUnusedGem      = CombatSetup.GoldPerUnusedGem;
            _dotDoubleTick         = CombatSetup.DotDoubleTick;
            _colorCarryover        = CombatSetup.ColorCarryover;
            bool weaknessImmunity  = CombatSetup.WeaknessImmunity;
            // CombatSetup 초기화
            CombatSetup.PendingEnemy          = null;
            CombatSetup.PendingNodeType       = NodeType.Combat;
            CombatSetup.StartShieldBonus      = 0;
            CombatSetup.SwapBonus             = 0;
            CombatSetup.PoisonOnHitBonus      = 0;
            CombatSetup.SwapCarryover         = false;
            CombatSetup.SwapCarryoverMax      = 0;
            CombatSetup.PlayerMaxHp           = 0;
            CombatSetup.PlayerCurrentHp       = 0;
            CombatSetup.HealAtCombatStart     = 0;
            CombatSetup.EnterWeakenTurns      = 0;
            CombatSetup.StartResourceBonus    = 0;
            CombatSetup.FirstTurnCostDown     = 0;
            CombatSetup.AttackBonusPct        = 0f;
            CombatSetup.AttackBonusPerHit     = 0;
            CombatSetup.HealSkillBonus        = 0;
            CombatSetup.PoisonSkillBonus      = 0;
            CombatSetup.ShieldFlatBonus       = 0;
            CombatSetup.SkillResourceBonus    = 0;
            CombatSetup.SkillHpCost           = 0;
            CombatSetup.SkillHpCostMult       = 1f;
            CombatSetup.CostReductionAll      = 0;
            CombatSetup.LowHpDmgReduction     = 0;
            CombatSetup.HealOnUnblockedDmgPct = 0f;
            CombatSetup.BonusSwapInterval     = 0;
            CombatSetup.GoldPerUnusedGem      = 0;
            CombatSetup.WeaknessImmunity      = false;
            CombatSetup.DotDoubleTick         = false;
            CombatSetup.ColorCarryover        = false;

            if (enemyData != null)
                _enemy.Initialize(enemyData, hpMult);

            _bossPhaseIndex      = 0;
            _enemyChargeMult     = 1f;
            _enemyFled           = false;
            _demonKingComboIndex = 0;
            _turnCount           = 0;

            if (playerMaxHp > 0)       _player.InitFromRun(playerMaxHp, playerCurrentHp);
            if (startShield > 0)       _player.AddShield(startShield);
            if (swapBonus   > 0)       _player.AddSwapBonus(swapBonus);
            if (swapCarryover)         _player.SetSwapCarryover(true);
            if (swapCarryoverMax > 0)  _player.SetSwapCarryoverMax(swapCarryoverMax);
            _player.SetWeaknessImmunity(weaknessImmunity);
            _player.SetDotDoubleTick(_dotDoubleTick);
            if (costReductionAll > 0)  _player.SetRelicCostReduction(costReductionAll);
            if (firstTurnCostDown > 0) _player.SetFirstTurnCostDown(firstTurnCostDown);
            _firstPlayerTurn = true;

            // 전투 시작 효과
            if (healAtStart > 0)
            {
                _player.Heal(healAtStart);
                EventBus.Emit(new PlayerHpChangedEvent { CurrentHp = _player.CurrentHp, MaxHp = _player.MaxHp, Shield = _player.Shield });
            }
            if (enterWeaken > 0 && enemyData != null)
                _enemy.ApplyWeakness(20, enterWeaken);
            if (startResource > 0)
            {
                var colors = new[] { GemColor.Red, GemColor.Blue, GemColor.Green, GemColor.Yellow, GemColor.Purple };
                var rndColor = colors[UnityEngine.Random.Range(0, colors.Length)];
                _player.AddResource(rndColor, startResource);
                EmitResourceChanged();
            }

            _executor = new SkillExecutor(_player, _enemy,
                poisonOnHit, attackBonusPct, attackBonusPerHit,
                healSkillBonus, poisonSkillBonus, shieldFlatBonus,
                skillResourceBonus, skillHpCost, skillHpCostMult,
                CheckBossPhaseTransition);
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
                EnemyName       = enemyData != null ? enemyData.EnemyName : string.Empty,
                EnemySprite     = enemyData != null ? enemyData.EnemySprite : null,
                EnemyIdleFrames = enemyData != null ? enemyData.IdleFrames : null,
                EnemyIdleFrameSeconds = enemyData != null ? enemyData.IdleFrameSeconds : 0.16f,
                EnemyTraits     = enemyData != null ? enemyData.SpecialBehavior : EnemySpecialBehavior.None,
            });
            EmitEnemyStatusChanged();
            EmitSwapCount();
            EmitEnemyNextAction();
            EventBus.Emit(new SkillsReadyEvent { Skills = _skills, Executor = _executor });
        }

        private void Update()
        {
            if (_fsm == null || _player == null || _enemy == null) return;
            _fsm.OnLogic();
        }

        // ── UI 버튼에서 호출 ──────────────────────────────────────────────

        public void OnEndTurnPressed()
        {
            if (DebugTurnFlow)
                Debug.Log($"[TurnFlow] EndTurn pressed. activeState={_fsm.ActiveStateName}, swaps={_player.SwapsRemaining}/{_player.SwapsPerTurn}, playerAlive={_player.IsAlive}, enemyAlive={_enemy.IsAlive}");
            if (_fsm.ActiveStateName != "PlayerInput")
            {
                if (DebugTurnFlow)
                    Debug.Log($"[TurnFlow] EndTurn rejected. activeState={_fsm.ActiveStateName}");
                return;
            }

            if (_colorCarryover) _carryoverColor = _lastMatchedColor;

            var unused = _player.FlushResources();
            EventBus.Emit(new TurnEndedEvent { UnusedResources = unused });
            EventBus.Emit(new ResourceChangedEvent { Resources = _player.Resources });
            _endTurnPressed = true;
            if (DebugTurnFlow)
                Debug.Log("[TurnFlow] EndTurn accepted. TurnEnded emitted.");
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
            if (DebugTurnFlow)
                Debug.Log($"[TurnFlow] EnterPlayerInput start. turn={_turnCount}, first={_firstPlayerTurn}, swapsBefore={_player.SwapsRemaining}/{_player.SwapsPerTurn}");
            _endTurnPressed = false;
            _executor?.SetComboActive(false);
            _player.ResetSwaps();
            _player.ResetTurnAttackBonus();
            _player.TickPlayerDebuffs();
            EmitPlayerStatusChanged();

            // 첫 플레이어 턴은 방어막 유지 (전투 시작 방어막 보호), 이후 소멸
            if (_firstPlayerTurn)
            {
                _firstPlayerTurn = false;
            }
            else
            {
                // ShieldPersist 모디파이어: 방어막 절반 유지, 없으면 전부 소멸
                if (_executor?.HasShieldPersist == true)
                    _player.HalveShield();
                else
                    _player.ExpireShield();
                _executor?.ResetReactiveDefense();
                _player.ClearFirstTurnCostDown();
                _turnCount++;
            }

            // BonusSwapInterval: N턴마다 스왑 +1
            if (_bonusSwapInterval > 0 && _turnCount > 0 && _turnCount % _bonusSwapInterval == 0)
                _player.AddBonusSwap(1);

            EventBus.Emit(new PlayerHpChangedEvent
            {
                CurrentHp = _player.CurrentHp,
                MaxHp     = _player.MaxHp,
                Shield    = _player.Shield,
            });

            EmitSwapCount();
            if (DebugTurnFlow)
                Debug.Log($"[TurnFlow] EnterPlayerInput complete. turn={_turnCount}, swaps={_player.SwapsRemaining}/{_player.SwapsPerTurn}");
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
            EmitPlayerStatusChanged();

            if (!_enemy.IsAlive) return;

            var (poisonDmg, bleedDmg) = _enemy.ProcessDotTick(_dotDoubleTick);

            if (poisonDmg > 0)
                EventBus.Emit(new DamageEvent { Amount = poisonDmg, IsToPlayer = false });
            if (bleedDmg > 0)
                EventBus.Emit(new DamageEvent { Amount = bleedDmg, IsToPlayer = false });
            if (poisonDmg > 0 || bleedDmg > 0)
                EventBus.Emit(new EnemyHpChangedEvent { CurrentHp = _enemy.CurrentHp, MaxHp = _enemy.MaxHp });
            EmitEnemyStatusChanged();
        }

        private void EnterEnemyTurn()
        {
            if (DebugTurnFlow)
                Debug.Log($"[TurnFlow] EnterEnemyTurn start. playerAlive={_player.IsAlive}, enemyAlive={_enemy.IsAlive}");
            _enemyActed = false;
            if (_enemyActionRoutine != null)
            {
                StopCoroutine(_enemyActionRoutine);
                _enemyActionRoutine = null;
            }

            if (_enemy.IsAlive)
            {
                CheckBossPhaseTransition();
                HandlePreTurnSpecialBehaviors();

                if (_enemyFled || !_player.IsAlive) { CompleteEnemyTurn(); return; }

                // 부활 폭발 처리 (좀비)
                if (_enemy.ReviveExplodePending)
                {
                    _enemy.ClearReviveExplode();
                    EnemyData enemyData = _enemy.Data;
                    EnemyActionData[] actionSequence = enemyData != null ? enemyData.ActionSequence : null;
                    int baseExplosionDamage = actionSequence != null && actionSequence.Length > 0
                        ? actionSequence[0].Value
                        : 10;
                    float explosionMultiplier = enemyData != null
                        ? enemyData.ReviveExplosionMultiplier
                        : 3f;
                    int explosionDmg = Mathf.RoundToInt(
                        baseExplosionDamage * explosionMultiplier);
                    _player.TakeDamage(explosionDmg);
                    EventBus.Emit(new DamageEvent { Amount = explosionDmg, IsToPlayer = true });
                    EventBus.Emit(new PlayerHpChangedEvent { CurrentHp = _player.CurrentHp, MaxHp = _player.MaxHp, Shield = _player.Shield });
                }
                else if (_enemy.IsAlive)
                {
                    if (_enemy.CurrentAction == null)
                    {
                        CompleteEnemyTurn();
                        return;
                    }

                    EmitEnemyAnimation(EnemyAnimationState.Attack, EnemyAttackFrameSeconds, false);
                    _enemyActionRoutine = StartCoroutine(ExecuteEnemyActionAfterAnimation());
                    return;
                }
            }

            CompleteEnemyTurn();
        }

        private IEnumerator ExecuteEnemyActionAfterAnimation()
        {
            yield return new WaitForSeconds(EnemyAttackImpactDelaySeconds);

            _enemyActionRoutine = null;

            if (_enemy == null || _player == null)
            {
                CompleteEnemyTurn();
                yield break;
            }

            if (_enemyFled || !_player.IsAlive || !_enemy.IsAlive || _enemy.CurrentAction == null)
            {
                CompleteEnemyTurn();
                yield break;
            }

            try
            {
                ExecuteEnemyAction();

                if (!_enemy.IsAlive)
                    EmitEnemyAnimation(EnemyAnimationState.Death, EnemyDeathFrameSeconds, true);
                else if (_player.IsAlive && !_enemyFled)
                    EmitEnemyAnimation(EnemyAnimationState.Idle, ResolveEnemyIdleFrameSeconds(), false);
            }
            catch (System.Exception ex)
            {
                var currentAction = _enemy != null ? _enemy.CurrentAction : null;
                string actionName = currentAction != null ? currentAction.ActionType.ToString() : "null";
                Debug.LogError($"[TurnFlow] Enemy action failed. action={actionName}");
                Debug.LogException(ex);
            }

            CompleteEnemyTurn();
        }

        private void CompleteEnemyTurn()
        {
            _enemyActed = true;
            if (DebugTurnFlow)
                Debug.Log($"[TurnFlow] EnterEnemyTurn complete. enemyActed={_enemyActed}, playerAlive={_player.IsAlive}, enemyAlive={_enemy.IsAlive}");
        }

        private void HandlePreTurnSpecialBehaviors()
        {
            EnemyData enemyData = _enemy.Data;
            var sb = enemyData != null ? enemyData.SpecialBehavior : EnemySpecialBehavior.None;

            // 보스 방어막 재생
            if (sb.HasFlag(EnemySpecialBehavior.BossShieldPhase) && _enemy.BossShieldHp > 0)
            {
                float regenPercent = enemyData != null ? enemyData.BossShieldRegenPercent : 0.05f;
                int regen = Mathf.RoundToInt(_enemy.MaxHp * regenPercent);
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
                int pct     = enemyData != null ? enemyData.ShieldAbsorbPercent : 50;
                int absorb  = Mathf.CeilToInt(_player.Shield * pct / 100f);
                int actual  = _player.AbsorbShield(absorb);
                if (actual > 0)
                {
                    _enemy.AddShield(actual);
                    EventBus.Emit(new PlayerHpChangedEvent { CurrentHp = _player.CurrentHp, MaxHp = _player.MaxHp, Shield = _player.Shield });
                }
            }

            // 용암 슬라임: HP 50% 이하 시 타일 생성
            if (_enemy.TryConsumeHalfHpTileSpawn())
            {
                EventBus.Emit(new SpawnBoardTileEvent
                {
                    TileType = enemyData != null ? enemyData.SpawnTileType : BoardTileType.Rock,
                    Count    = enemyData != null ? enemyData.SpawnTileCount : 2,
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
                EnemyData enemyData = _enemy.Data;
                gold = enemyData != null ? enemyData.GoldDrop : 0;
                if (_goldPerUnusedGem > 0)
                {
                    foreach (var kvp in _player.GetAccumulatedUnused())
                        gold += kvp.Value * _goldPerUnusedGem;
                }
                _player.ClearAccumulatedUnused();
            }
            // GoldOnUse 모디파이어 누적분 합산 (승패 무관)
            if (_executor != null)
                gold += _executor.ConsumePendingGold();
            EventBus.Emit(new RunEndEvent { IsVictory = victory, GoldEarned = gold, PlayerHpRemaining = _player.CurrentHp });
        }

        // ── Enemy action ──────────────────────────────────────────────────

        private void ExecuteEnemyAction()
        {
            var action = _enemy.CurrentAction;
            if (action == null) return;

            EnemyData enemyData = _enemy.Data;
            var sb = enemyData != null ? enemyData.SpecialBehavior : EnemySpecialBehavior.None;
            ExecuteEnemyActionPayload(action, sb);
            if (action.SubAction != null)
                ExecuteEnemyActionPayload(action.SubAction, sb);

            _enemy.AdvanceAction();
            EmitEnemyStatusChanged();
            EmitEnemyNextAction();
        }

        private void ExecuteEnemyActionPayload(EnemyActionData action, EnemySpecialBehavior sb)
        {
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
                    {
                        EnemyData enemyData = _enemy.Data;
                        ReducePlayerSkillGauge(enemyData != null ? enemyData.SkillGaugeReduceAmount : 2);
                    }
                    break;
                }

                case EnemyActionType.PoisonAttack:
                {
                    DoEnemyAttack(action.Value, sb);
                    int stacks = action.SecondaryValue > 0 ? action.SecondaryValue : 1;
                    _player.ApplyPoison(stacks, 1);
                    EventBus.Emit(new StatusEffectEvent { Type = StatusEffectType.Poison, Stacks = stacks, IsToPlayer = true });
                    EmitPlayerStatusChanged();
                    if (sb.HasFlag(EnemySpecialBehavior.ReduceSkillGaugeOnAttack))
                    {
                        EnemyData enemyData = _enemy.Data;
                        ReducePlayerSkillGauge(enemyData != null ? enemyData.SkillGaugeReduceAmount : 2);
                    }
                    break;
                }

                case EnemyActionType.WeakenAttack:
                {
                    DoEnemyAttack(action.Value, sb);
                    int weakPct = action.SecondaryValue > 0 ? action.SecondaryValue : 20;
                    _player.ApplyEnemyWeakness(weakPct, 2);
                    EventBus.Emit(new StatusEffectEvent { Type = StatusEffectType.Weakness, Stacks = 2, IsToPlayer = true });
                    EmitPlayerStatusChanged();
                    break;
                }

                case EnemyActionType.WeakenPlayer:
                {
                    int pct      = action.Value > 0 ? action.Value : 20;
                    int duration = action.SecondaryValue > 0 ? action.SecondaryValue : 2;
                    _player.ApplyEnemyWeakness(pct, duration);
                    EventBus.Emit(new StatusEffectEvent { Type = StatusEffectType.Weakness, Stacks = duration, IsToPlayer = true });
                    EmitPlayerStatusChanged();
                    break;
                }

                case EnemyActionType.IncreaseSkillCost:
                {
                    int amount   = action.Value > 0 ? action.Value : 1;
                    int duration = action.SecondaryValue > 0 ? action.SecondaryValue : 2;
                    _player.ApplySkillCostIncrease(amount, duration);
                    EmitPlayerStatusChanged();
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
                    EventBus.Emit(new SpawnBoardTileEvent
                    {
                        TileType       = BoardTileType.Decay,
                        Count          = action.Value,
                        InitialCounter = action.SecondaryValue,
                    });
                    break;

                case EnemyActionType.SpawnIceTile:
                    EventBus.Emit(new SpawnBoardTileEvent { TileType = BoardTileType.Ice, Count = action.Value });
                    break;

                case EnemyActionType.FloodGemColor:
                {
                    int count = action.SecondaryValue > 0 ? action.SecondaryValue : 1;
                    EventBus.Emit(new GemConvertRequestEvent
                    {
                        TargetColor = ResolveEnemyActionGemColor(action.Value),
                        Count       = count,
                    });
                    EventBus.Emit(new StatusEffectEvent
                    {
                        Type       = StatusEffectType.ColorFlood,
                        Stacks     = count,
                        IsToPlayer = true,
                    });
                    break;
                }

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
                            EmitPlayerStatusChanged();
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
                        Color    = ResolveEnemyActionGemColor(action.Value),
                        Duration = sealDuration,
                    });
                    EventBus.Emit(new StatusEffectEvent
                    {
                        Type       = StatusEffectType.ColorSeal,
                        Stacks     = sealDuration,
                        IsToPlayer = true,
                    });
                    break;

                case EnemyActionType.Defense:
                case EnemyActionType.Debuff:
                case EnemyActionType.Special:
                    break;
            }
        }

        // 적의 단일 타격 (공통 처리)
        private static GemColor ResolveEnemyActionGemColor(int value)
        {
            if (value < (int)GemColor.Red || value > (int)GemColor.Rainbow)
                return GemColor.Red;
            return (GemColor)value;
        }

        private void DoEnemyAttack(int baseValue, EnemySpecialBehavior sb)
        {
            int dmg = Mathf.FloorToInt(baseValue * _enemyChargeMult * (1f - _enemy.WeaknessPercent / 100f));
            _enemyChargeMult = 1f;

            // 보스 방어막 검사 — 플레이어가 boss shield를 깰 때는 SkillExecutor 쪽에서 처리
            // 적이 공격할 때는 플레이어 방어막 체크
            if (sb.HasFlag(EnemySpecialBehavior.BonusDmgVsShield) && _player.Shield > 0)
            {
                EnemyData enemyData = _enemy.Data;
                float multiplier = enemyData != null ? enemyData.BonusDmgMultiplier : 1.5f;
                dmg = Mathf.RoundToInt(dmg * multiplier);
            }

            // LowHpDmgReduction: HP 20% 이하 시 받는 피해 감소
            if (_lowHpDmgReduction > 0 && _player.CurrentHp <= Mathf.RoundToInt(_player.MaxHp * 0.2f))
                dmg = Mathf.Max(0, dmg - _lowHpDmgReduction);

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

            // HealOnUnblockedDmgPct: 방어막 미차단 피해의 N% 회복 (사망 시 무효)
            if (_healOnUnblockedDmgPct > 0 && hpDmg > 0 && _player.IsAlive)
            {
                int healAmt = Mathf.Max(1, Mathf.RoundToInt(hpDmg * _healOnUnblockedDmgPct / 100f));
                _player.Heal(healAmt);
                EventBus.Emit(new PlayerHpChangedEvent { CurrentHp = _player.CurrentHp, MaxHp = _player.MaxHp, Shield = _player.Shield });
            }

            if (_enemy.IsAlive)
            {
                // Thorns: 방어막 있을 때 피격 시 반사 (관통 공격 제외)
                if (_executor != null && _executor.ActiveThorns > 0
                    && prevShield > 0 && !sb.HasFlag(EnemySpecialBehavior.PierceShield))
                {
                    _enemy.TakeDamage(_executor.ActiveThorns);
                    EventBus.Emit(new DamageEvent { Amount = _executor.ActiveThorns, IsToPlayer = false });
                    EventBus.Emit(new EnemyHpChangedEvent { CurrentHp = _enemy.CurrentHp, MaxHp = _enemy.MaxHp });
                }

                // CounterAttack: 방어막 흡수 발생 시 반격
                if (_executor != null && _executor.ActiveCounterAttack > 0 && shieldAbsorbed > 0)
                {
                    _enemy.TakeDamage(_executor.ActiveCounterAttack);
                    EventBus.Emit(new DamageEvent { Amount = _executor.ActiveCounterAttack, IsToPlayer = false });
                    EventBus.Emit(new EnemyHpChangedEvent { CurrentHp = _enemy.CurrentHp, MaxHp = _enemy.MaxHp });
                }
            }
        }

        private void EmitEnemyAnimation(EnemyAnimationState state, float frameSeconds, bool holdLastFrame)
        {
            EnemyData enemyData = _enemy != null ? _enemy.Data : null;
            EventBus.Emit(new EnemyAnimationRequestedEvent
            {
                EnemyName     = enemyData != null ? enemyData.EnemyName : string.Empty,
                State         = state,
                FrameSeconds  = frameSeconds,
                HoldLastFrame = holdLastFrame,
            });
        }

        private float ResolveEnemyIdleFrameSeconds()
        {
            EnemyData enemyData = _enemy != null ? _enemy.Data : null;
            return enemyData != null && enemyData.IdleFrameSeconds > 0f
                ? enemyData.IdleFrameSeconds
                : 0.16f;
        }

        private void EmitEnemyNextAction()
        {
            var action = _enemy.CurrentAction;
            if (action == null)
            {
                EventBus.Emit(new EnemyCountdownChangedEvent { Actions = System.Array.Empty<EnemyActionData>(), DisplayAttackValue = 0 });
                return;
            }
            var actions = action.SubAction != null
                ? new[] { action, action.SubAction }
                : new[] { action };

            int displayAtk = ResolveDisplayAttackValue(actions);

            EventBus.Emit(new EnemyCountdownChangedEvent { Actions = actions, DisplayAttackValue = displayAtk });
        }

        private int ResolveDisplayAttackValue(EnemyActionData[] actions)
        {
            if (actions == null || actions.Length == 0) return 0;

            float chargeMult = _enemyChargeMult;
            for (int i = 0; i < actions.Length; i++)
            {
                var action = actions[i];
                if (action == null) continue;

                if (action.ActionType == EnemyActionType.Buff)
                {
                    chargeMult = action.SecondaryValue > 0
                        ? 1f + action.SecondaryValue / 100f
                        : 2f;
                    continue;
                }

                if (action.ActionType == EnemyActionType.Attack && action.Value > 0)
                {
                    return Mathf.Max(1, Mathf.FloorToInt(
                        action.Value * chargeMult * (1f - _enemy.WeaknessPercent / 100f)));
                }
            }

            return 0;
        }

        private void EmitEnemyStatusChanged()
        {
            var list     = _enemy.StatusEffects;
            var snapshot = new StatusEffect[list.Count];
            for (int i = 0; i < list.Count; i++) snapshot[i] = list[i];
            EventBus.Emit(new EnemyStatusChangedEvent { ActiveEffects = snapshot });
        }

        private void EmitPlayerStatusChanged()
        {
            if (_player == null) return;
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

        private void ReducePlayerSkillGauge(int amount)
        {
            _player.ReduceAllResources(amount);
            EmitResourceChanged();
        }

        private void EmitResourceChanged()
        {
            EventBus.Emit(new ResourceChangedEvent { Resources = _player.Resources });
        }

        private void EmitSwapCount()
        {
            if (DebugTurnFlow)
                Debug.Log($"[TurnFlow] EmitSwapCount. remaining={_player.SwapsRemaining}, perTurn={_player.SwapsPerTurn}, activeState={_fsm.ActiveStateName}");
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
            // 자원 누적 (연쇄 배율 적용, 보석 1개 = 10 자원)
            int amount = Mathf.Max(1, Mathf.RoundToInt(evt.Count * 10 * ChainMultiplier(evt.ChainIndex)));
            _player.AddResource(evt.Color, amount);
            EventBus.Emit(new ResourceChangedEvent { Resources = _player.Resources });

            // 매치 기본 데미지: 매치 보석 수 × 연쇄 배율
            if (_enemy.IsAlive)
            {
                int swapDmg = Mathf.Max(1, Mathf.RoundToInt(evt.Count * 0.5f * ChainMultiplier(evt.ChainIndex)));
                _enemy.TakeDamage(swapDmg);
                EventBus.Emit(new DamageEvent { Amount = swapDmg, IsToPlayer = false });
                EventBus.Emit(new EnemyHpChangedEvent { CurrentHp = _enemy.CurrentHp, MaxHp = _enemy.MaxHp });
            }

            // ColorCarryover: 이번 턴 마지막 매칭 색 추적 + 전 턴 carryover 변환 요청
            _lastMatchedColor = evt.Color;
            if (_colorCarryover && _carryoverColor.HasValue)
                EventBus.Emit(new GemConvertRequestEvent { TargetColor = _carryoverColor.Value });
        }

        private void OnBoardChainCompleted(BoardChainCompletedEvent _)
            => _executor?.SetComboActive(true);

        private void OnSwapExecuted(SwapExecutedEvent _)
        {
            if (DebugTurnFlow)
                Debug.Log($"[TurnFlow] SwapExecuted received. swapsBefore={_player.SwapsRemaining}/{_player.SwapsPerTurn}");
            _player.UseSwap();
            EmitSwapCount();
            if (DebugTurnFlow)
                Debug.Log($"[TurnFlow] SwapExecuted applied. swapsAfter={_player.SwapsRemaining}/{_player.SwapsPerTurn}");
        }

        private void OnPlayerHealed(PlayerHealedEvent evt)
        {
            // HealWithPlayerHeal (화염 골렘): 플레이어가 회복하면 적도 동량 회복
            if (!_enemy.IsAlive) return;
            EnemyData enemyData = _enemy.Data;
            if (enemyData != null
                && enemyData.SpecialBehavior.HasFlag(EnemySpecialBehavior.HealWithPlayerHeal))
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
            EnemyData enemyData = _enemy.Data;
            if (enemyData != null
                && enemyData.SpecialBehavior.HasFlag(EnemySpecialBehavior.PoisonReflectOnHit))
            {
                _player.ApplyPoison(1, 1);
                EventBus.Emit(new StatusEffectEvent { Type = StatusEffectType.Poison, Stacks = 1, IsToPlayer = true });
                EmitPlayerStatusChanged();
            }
        }

        // 스킬 사용 후 intent 표시 갱신 (약화 적용 시 공격력 수치 반영)
        private void OnSkillUsed(SkillUsedEvent _) => EmitEnemyNextAction();
    }
}
