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

        // ── Lifecycle ─────────────────────────────────────────────────────

        private void Awake()
        {
            BuildStateMachine();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<GemMatchedEvent>(OnGemMatched);
            EventBus.Subscribe<SwapExecutedEvent>(OnSwapExecuted);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<GemMatchedEvent>(OnGemMatched);
            EventBus.Unsubscribe<SwapExecutedEvent>(OnSwapExecuted);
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

            _bossPhaseIndex = 0;
            _enemyChargeMult = 1f;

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
                _ => _enemyActed && (!_player.IsAlive || !_enemy.IsAlive));
            _fsm.AddTransition("EnemyTurn",    "PlayerInput",
                _ => _enemyActed && _player.IsAlive && _enemy.IsAlive);

            _fsm.SetStartState("PlayerInput");
        }

        // ── State handlers ────────────────────────────────────────────────

        private void EnterPlayerInput()
        {
            _endTurnPressed = false;
            _player.ResetSwaps();
            _player.ResetTurnAttackBonus();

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
                ExecuteEnemyAction();
            }

            _enemyActed = true;
        }

        private void CheckBossPhaseTransition()
        {
            if (!_enemy.Data.IsBoss) return;
            var phases = _enemy.Data.Phases;
            float hpPct = (float)_enemy.CurrentHp / _enemy.MaxHp;

            // 현재 페이즈보다 높은 인덱스 중 조건 만족하는 가장 높은 것으로 전환
            for (int i = phases.Length - 1; i > _bossPhaseIndex; i--)
            {
                if (hpPct <= phases[i].HpThreshold)
                {
                    _bossPhaseIndex = i;
                    _enemy.SetPhase(i);
                    // TODO: EventBus.Emit(new BossPhaseChangedEvent { Phase = i }); — UI 연출 Phase 2
                    break;
                }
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

            switch (action.ActionType)
            {
                case EnemyActionType.Attack:
                    // 차지 배율 + 약화 감소 적용
                    int attackDmg = UnityEngine.Mathf.FloorToInt(
                        action.Value * _enemyChargeMult * (1f - _enemy.WeaknessPercent / 100f));
                    _enemyChargeMult = 1f; // 차지 소비
                    _player.TakeDamage(attackDmg);
                    EventBus.Emit(new DamageEvent { Amount = attackDmg, IsToPlayer = true });
                    EventBus.Emit(new PlayerHpChangedEvent
                    {
                        CurrentHp = _player.CurrentHp,
                        MaxHp     = _player.MaxHp,
                        Shield    = _player.Shield,
                    });
                    break;

                case EnemyActionType.Buff:
                    // 차지: SecondaryValue가 있으면 배율%, 없으면 기본 2배
                    _enemyChargeMult = action.SecondaryValue > 0
                        ? 1f + action.SecondaryValue / 100f
                        : 2f;
                    break;

                case EnemyActionType.HealSelf:
                    _enemy.Heal(action.Value);
                    EventBus.Emit(new EnemyHpChangedEvent { CurrentHp = _enemy.CurrentHp, MaxHp = _enemy.MaxHp });
                    break;

                case EnemyActionType.SealGemColor:
                    int duration = action.SecondaryValue > 0 ? action.SecondaryValue : 2;
                    EventBus.Emit(new GemColorSealedEvent
                    {
                        Color    = (GemColor)action.Value,
                        Duration = duration,
                    });
                    break;

                case EnemyActionType.Defense:
                case EnemyActionType.Debuff:
                case EnemyActionType.Special:
                    // Phase 2에서 확장
                    break;
            }

            _enemy.AdvanceAction();
            EmitEnemyNextAction();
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
    }
}
