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

        private StateMachine _fsm;
        private bool _endTurnPressed;
        private bool _enemyActed;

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
            if (_enemyData != null)
                _enemy.Initialize(_enemyData);
            _fsm.Init();

            EventBus.Emit(new CombatStartedEvent
            {
                PlayerMaxHp     = _player.MaxHp,
                PlayerCurrentHp = _player.CurrentHp,
                EnemyMaxHp      = _enemy.MaxHp,
                EnemyCurrentHp  = _enemy.CurrentHp,
                EnemyName       = _enemyData?.EnemyName ?? "???",
            });
            EmitSwapCount();
            EmitEnemyNextAction();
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
            _player.ExpireShield();
            _player.ResetSwaps();
            EmitSwapCount();
        }

        private void EnterPoisonTick()
        {
            // Phase 1에서 독 스택 구현 예정 — 현재 즉시 통과
        }

        private void EnterEnemyTurn()
        {
            _enemyActed = false;

            if (_enemy.IsAlive)
                ExecuteEnemyAction();

            _enemyActed = true;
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
            EventBus.Emit(new RunEndEvent { IsVictory = victory, GoldEarned = gold });
        }

        // ── Enemy action ──────────────────────────────────────────────────

        private void ExecuteEnemyAction()
        {
            var action = _enemy.CurrentAction;
            if (action == null) return;

            switch (action.ActionType)
            {
                case EnemyActionType.Attack:
                    _player.TakeDamage(action.Value);
                    EventBus.Emit(new DamageEvent { Amount = action.Value, IsToPlayer = true });
                    EventBus.Emit(new PlayerHpChangedEvent
                    {
                        CurrentHp = _player.CurrentHp,
                        MaxHp     = _player.MaxHp,
                        Shield    = _player.Shield,
                    });
                    break;

                case EnemyActionType.Defense:
                case EnemyActionType.Buff:
                case EnemyActionType.Debuff:
                case EnemyActionType.Special:
                    // Phase 1에서 구현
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

            // Phase 0 임시: 스킬 미구현 기간 동안 매치 → 직접 데미지 (스킬 구현 후 제거)
            int dmg = evt.Count * 3;
            _enemy.TakeDamage(dmg);
            EventBus.Emit(new DamageEvent { Amount = dmg, IsToPlayer = false });
            EventBus.Emit(new EnemyHpChangedEvent
            {
                CurrentHp = _enemy.CurrentHp,
                MaxHp     = _enemy.MaxHp,
            });
        }

        private void OnSwapExecuted(SwapExecutedEvent _)
        {
            _player.UseSwap();
            EmitSwapCount();
        }
    }
}
