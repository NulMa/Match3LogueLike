using UnityEngine;
using Match3.Core;
using Match3.Data;
using Match3.Roguelike;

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

        public static GameFlowController Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            RunManager.StartRun(startingSkills: _startingSkills, enemyPools: _enemyPools);
        }

        private void OnEnable()
        {
            EventBus.Subscribe<NodeSelectedEvent>(OnNodeSelected);
            EventBus.Subscribe<RunEndEvent>(OnRunEnd);
            EventBus.Subscribe<RelicAcquiredEvent>(OnRelicAcquired);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<NodeSelectedEvent>(OnNodeSelected);
            EventBus.Unsubscribe<RunEndEvent>(OnRunEnd);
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
                // 렐릭 3택1 보상 먼저 → OnRelicAcquired에서 맵으로 이동
                var choices = PickRelics(3, RunManager.CurrentNode?.NodeSeed ?? 0);
                EventBus.Emit(new ShowRelicRewardEvent { Choices = choices, GoldEarned = evt.GoldEarned });
            }
            else
            {
                // TODO Phase 1: GameOver 오버레이 표시
                SceneLoader.Load(SceneLoader.MAP_SCREEN);
            }
        }

        private void OnRelicAcquired(RelicAcquiredEvent evt)
        {
            RelicManager.AddRelic(evt.Relic);
            RunManager.CompleteCurrentNode(evt.GoldEarned);
            SceneLoader.Load(SceneLoader.MAP_SCREEN);
        }

        private static RelicData[] PickRelics(int count, int seed)
        {
            var all  = UnityEngine.Resources.LoadAll<RelicData>("Relics");
            var list = new System.Collections.Generic.List<RelicData>(all);
            var rng  = new System.Random(seed ^ 0x7E1F_A3B2);
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
            count = UnityEngine.Mathf.Min(count, list.Count);
            var result = new RelicData[count];
            for (int i = 0; i < count; i++) result[i] = list[i];
            return result;
        }
    }
}
