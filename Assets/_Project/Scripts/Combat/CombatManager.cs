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
        private List<SkillInstance>  _skills;
        private SkillExecutor        _executor;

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
            float hpMult  = CombatSetup.PendingNodeType switch
            {
                NodeType.Elite => 1.5f,
                NodeType.Boss  => 3.0f,
                _              => 1.0f,
            };
            int startShield    = CombatSetup.StartShieldBonus;
            int swapBonus      = CombatSetup.SwapBonus;
            int poisonOnHit    = CombatSetup.PoisonOnHitBonus;
            CombatSetup.PendingEnemy     = null;
            CombatSetup.PendingNodeType  = NodeType.Combat;
            CombatSetup.StartShieldBonus = 0;
            CombatSetup.SwapBonus        = 0;
            CombatSetup.PoisonOnHitBonus = 0;

            if (enemyData != null)
                _enemy.Initialize(enemyData, hpMult);

            if (startShield > 0) _player.AddShield(startShield);
            if (swapBonus   > 0) _player.AddSwapBonus(swapBonus);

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

            // 방어막은 적 공격을 받은 후 다음 플레이어 턴 시작 시 소멸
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
                    // 약화는 타격당 내림 적용 — 소수점은 버림 (타격 판정은 유지)
                    int attackDmg = UnityEngine.Mathf.FloorToInt(action.Value * (1f - _enemy.WeaknessPercent / 100f));
                    _player.TakeDamage(attackDmg);
                    EventBus.Emit(new DamageEvent { Amount = attackDmg, IsToPlayer = true });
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
        }

        private void OnSwapExecuted(SwapExecutedEvent _)
        {
            _player.UseSwap();
            EmitSwapCount();
        }
    }
}
