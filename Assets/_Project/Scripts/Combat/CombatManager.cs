using Match3.Core;
using Match3.Data;
using UnityEngine;
using UnityHFSM;

namespace Match3.Combat
{
    public class CombatManager : MonoBehaviour
    {
        [SerializeField] private PlayerEntity _player;
        [SerializeField] private EnemyEntity _enemy;
        [SerializeField] private EnemyData _enemyData;

        private StateMachine _fsm;

        // 상태 전환 플래그
        private bool _chainCompleted;
        private bool _enemyActed;

        // ── Lifecycle ─────────────────────────────────────────────────────

        private void Awake()
        {
            BuildStateMachine();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<GemMatchedEvent>(OnGemMatched);
            EventBus.Subscribe<BoardChainCompletedEvent>(OnBoardChainCompleted);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<GemMatchedEvent>(OnGemMatched);
            EventBus.Unsubscribe<BoardChainCompletedEvent>(OnBoardChainCompleted);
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
            EmitEnemyCountdown();
        }

        private void Update()
        {
            _fsm.OnLogic();
        }

        // ── FSM ───────────────────────────────────────────────────────────

        private void BuildStateMachine()
        {
            _fsm = new StateMachine();

            _fsm.AddState("PlayerInput", new State(
                onEnter: _ => EnterPlayerInput()
            ));
            _fsm.AddState("PoisonTick", new State(
                onEnter: _ => EnterPoisonTick()
            ));
            _fsm.AddState("EnemyTurn", new State(
                onEnter: _ => EnterEnemyTurn()
            ));
            _fsm.AddState("CombatResult", new State(
                onEnter: _ => EnterCombatResult()
            ));

            // Board 연쇄 완료 → 독 틱
            _fsm.AddTransition("PlayerInput", "PoisonTick", _ => _chainCompleted);
            // 독 틱 완료 → 적 턴 (현재는 즉시)
            _fsm.AddTransition("PoisonTick", "EnemyTurn", _ => true);
            // 적 행동 완료 → 결과 판정 or 다음 플레이어 턴
            _fsm.AddTransition("EnemyTurn", "CombatResult",
                _ => _enemyActed && (!_player.IsAlive || !_enemy.IsAlive));
            _fsm.AddTransition("EnemyTurn", "PlayerInput",
                _ => _enemyActed && _player.IsAlive && _enemy.IsAlive);

            _fsm.SetStartState("PlayerInput");
        }

        // ── State handlers ────────────────────────────────────────────────

        private void EnterPlayerInput()
        {
            _chainCompleted = false;
            _player.ExpireShield();
        }

        private void EnterPoisonTick()
        {
            // Phase 1에서 독 스택 구현 예정 — 현재 즉시 통과
        }

        private void EnterEnemyTurn()
        {
            _enemyActed = false;

            if (_enemy.IsAlive)
            {
                _enemy.TickCountdown();
                if (_enemy.IsActionReady)
                    ExecuteEnemyAction();
            }

            _enemyActed = true;
        }

        private void EnterCombatResult()
        {
            bool victory = !_enemy.IsAlive;
            EventBus.Emit(new RunEndEvent
            {
                IsVictory  = victory,
                GoldEarned = victory ? _enemy.Data?.GoldDrop ?? 0 : 0,
            });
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

                // Phase 1: BoardIntervention, Buff, Debuff 구현 예정
            }

            _enemy.AdvanceAction();
            EmitEnemyCountdown();
        }

        private void EmitEnemyCountdown()
        {
            var action = _enemy.CurrentAction;
            EventBus.Emit(new EnemyCountdownChangedEvent
            {
                Countdown   = _enemy.Countdown,
                ActionType  = action?.ActionType ?? EnemyActionType.Attack,
                ActionValue = action?.Value ?? 0,
            });
        }

        // ── EventBus handlers ─────────────────────────────────────────────

        private void OnGemMatched(GemMatchedEvent evt)
        {
            // Phase 1에서 GemColorData SO 조회로 교체
            int dmg = evt.Count * 5;
            if (evt.IsCombo) dmg += evt.Count * 2;

            _enemy.TakeDamage(dmg);
            EventBus.Emit(new DamageEvent { Amount = dmg, IsToPlayer = false });
            EventBus.Emit(new EnemyHpChangedEvent
            {
                CurrentHp = _enemy.CurrentHp,
                MaxHp     = _enemy.MaxHp,
            });
        }

        private void OnBoardChainCompleted(BoardChainCompletedEvent _)
        {
            _chainCompleted = true;
        }
    }
}
