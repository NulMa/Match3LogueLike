using UnityEngine;
using Match3.Core;
using Match3.Data;
using Match3.Roguelike;
using Match3.Combat;

namespace Match3.UI
{
    // 씬 전환 조율. DontDestroyOnLoad.
    // NodeSelectedEvent → 적절한 씬 로드
    // RunEndEvent       → RunManager 갱신 후 MapScreen 복귀
    [DefaultExecutionOrder(-100)]
    public class GameFlowController : MonoBehaviour
    {
        [SerializeField] private SkillData[]    _startingSkills;
        [SerializeField] private ActEnemyPool[] _enemyPools;
        [SerializeField] private RelicDropConfig _relicDropConfig;
        [SerializeField] private SaveCatalog _saveCatalog;

        public static GameFlowController Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            if (!SaveManager.Load(_enemyPools))
                RunManager.StartRun(startingSkills: _startingSkills, enemyPools: _enemyPools);
        }

        // 승리 시 ModifierSelectedEvent 이후에 유물 보상 표시하기 위해 임시 저장
        private RelicData[] _pendingRelicChoices;
        private int         _pendingGoldEarned;
        private int         _pendingPlayerHp;

        private void OnEnable()
        {
            EventBus.Subscribe<NodeSelectedEvent>(OnNodeSelected);
            EventBus.Subscribe<RunEndEvent>(OnRunEnd);
            EventBus.Subscribe<ModifierSelectedEvent>(OnModifierSelected);
            EventBus.Subscribe<RelicAcquiredEvent>(OnRelicAcquired);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<NodeSelectedEvent>(OnNodeSelected);
            EventBus.Unsubscribe<RunEndEvent>(OnRunEnd);
            EventBus.Unsubscribe<ModifierSelectedEvent>(OnModifierSelected);
            EventBus.Unsubscribe<RelicAcquiredEvent>(OnRelicAcquired);
        }

        // ── 이벤트 ────────────────────────────────────────────────────────

        private void OnNodeSelected(NodeSelectedEvent evt)
        {
            switch (evt.Node.Type)
            {
                case NodeType.Combat:
                case NodeType.Elite:
                case NodeType.Boss:
                    CombatSetup.PendingEnemy     = evt.Node.Enemy;
                    CombatSetup.PendingNodeType  = evt.Node.Type;
                    CombatSetup.StartShieldBonus = RelicManager.GetStartShield();
                    CombatSetup.SwapBonus        = RelicManager.GetSwapBonus();
                    CombatSetup.PoisonOnHitBonus = RelicManager.GetPoisonOnHit();
                    CombatSetup.GemWeights       = RelicManager.GetGemColorWeights();
                    CombatSetup.SwapCarryover    = RelicManager.HasSwapCarryover();
                    CombatSetup.SwapCarryoverMax = RelicManager.GetSwapCarryoverMax();
                    CombatSetup.PlayerMaxHp      = RunManager.MaxHp;
                    CombatSetup.PlayerCurrentHp  = RunManager.CurrentHp;
                    // 전투 시작 즉시 적용
                    CombatSetup.HealAtCombatStart  = RelicManager.GetHealAtCombatStart();
                    CombatSetup.EnterWeakenTurns   = RelicManager.GetEnterWeakenTurns();
                    CombatSetup.StartResourceBonus = RelicManager.GetStartResourceBonus();
                    CombatSetup.FirstTurnCostDown  = RelicManager.GetFirstTurnCostDown();
                    // SkillExecutor 전달
                    CombatSetup.AttackBonusPct      = RelicManager.GetAttackBonusPct();
                    CombatSetup.AttackBonusPerHit   = RelicManager.GetAttackBonusPerHit();
                    CombatSetup.HealSkillBonus      = RelicManager.GetHealSkillBonus();
                    CombatSetup.PoisonSkillBonus    = RelicManager.GetPoisonSkillBonus();
                    CombatSetup.ShieldFlatBonus     = RelicManager.GetShieldFlatBonus();
                    CombatSetup.SkillResourceBonus  = RelicManager.GetSkillResourceBonus();
                    CombatSetup.SkillHpCost         = RelicManager.GetSkillHpCost();
                    CombatSetup.SkillHpCostMult     = RelicManager.GetSkillHpCostMultiplier();
                    CombatSetup.CostReductionAll    = RelicManager.GetCostReductionAll();
                    // CombatManager 직접 사용
                    CombatSetup.LowHpDmgReduction     = RelicManager.GetLowHpDmgReduction();
                    CombatSetup.HealOnUnblockedDmgPct = RelicManager.GetHealOnUnblockedDmgPct();
                    CombatSetup.BonusSwapInterval     = RelicManager.GetBonusSwapInterval();
                    CombatSetup.GoldPerUnusedGem      = RelicManager.GetGoldPerUnusedGem();
                    CombatSetup.WeaknessImmunity      = RelicManager.HasWeaknessImmunity();
                    CombatSetup.DotDoubleTick         = RelicManager.HasDotDoubleTick();
                    CombatSetup.ColorCarryover        = RelicManager.HasColorCarryover();
                    SceneLoader.Load(SceneLoader.BATTLE_SCREEN);
                    break;

                case NodeType.Rest:
                case NodeType.Event:
                case NodeType.Shop:
                    EventBus.Emit(new ShowNodeOverlayEvent { Type = evt.Node.Type, Node = evt.Node });
                    break;
            }
        }

        private void OnRunEnd(RunEndEvent evt)
        {
            if (evt.IsVictory)
            {
                // 스킬강화(ModifierRewardUI) 완료 후 유물 보상 표시 → OnModifierSelected에서 처리
                EmitModifierRewardCandidates();
                _pendingRelicChoices = PickRelics(3, RunManager.CurrentNode?.NodeSeed ?? 0);
                _pendingGoldEarned   = evt.GoldEarned;
                _pendingPlayerHp     = evt.PlayerHpRemaining;
            }
            // 패배는 GameOverUI가 RunEndEvent를 수신해 처리
        }

        // GameOverUI에서 호출 — 런 상태 초기화 후 새 런 시작
        public void RestartRun()
        {
            SaveManager.DeleteSave();
            RelicManager.Clear();
            RunState.Clear();
            RunManager.StartRun(startingSkills: _startingSkills, enemyPools: _enemyPools);
            SceneLoader.Load(SceneLoader.MAP_SCREEN);
        }

        private void OnModifierSelected(ModifierSelectedEvent _)
        {
            if (_pendingRelicChoices == null) return;
            var choices      = _pendingRelicChoices;
            _pendingRelicChoices = null;

            var nodeType = RunManager.CurrentNode?.Type ?? NodeType.Combat;
            if (nodeType == NodeType.Elite || nodeType == NodeType.Boss)
                EventBus.Emit(new ShowRelicRewardEvent { Choices = choices, GoldEarned = _pendingGoldEarned });
            else
                OnRelicAcquired(new RelicAcquiredEvent { Relic = null, GoldEarned = _pendingGoldEarned });
        }

        private void OnRelicAcquired(RelicAcquiredEvent evt)
        {
            RelicManager.AddRelic(evt.Relic);
            if (_pendingPlayerHp > 0)
            {
                RunManager.SetHp(_pendingPlayerHp);
                _pendingPlayerHp = 0;
            }
            RunManager.CompleteCurrentNode(evt.GoldEarned);
            SceneLoader.Load(SceneLoader.MAP_SCREEN);
        }

        private RelicData[] PickRelics(int count, int seed)
        {
            var all = UnityEngine.Resources.LoadAll<RelicData>("Relics");
            return RelicDropSystem.PickRelicsSeeded(all, count, seed ^ 0x7E1F_A3B2, _relicDropConfig);
        }

        private void EmitModifierRewardCandidates()
        {
            var catalog = _saveCatalog != null ? _saveCatalog : Resources.Load<SaveCatalog>("SaveCatalog");
            if (catalog == null || catalog.Skills == null)
                return;

            var candidates = SkillRewardSystem.PickUnlockCandidatesSeeded(
                catalog.Skills,
                RunManager.PlayerSkills,
                RunState.UnlockedSkills,
                3,
                (RunManager.CurrentNode?.NodeSeed ?? RunManager.Seed) ^ 0x51A7_2D3C);

            EventBus.Emit(new ModifierRewardCandidatesEvent { UnlockableSkills = candidates });
        }
    }
}
