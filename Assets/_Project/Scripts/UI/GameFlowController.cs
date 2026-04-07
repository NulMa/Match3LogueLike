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
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<NodeSelectedEvent>(OnNodeSelected);
            EventBus.Unsubscribe<RunEndEvent>(OnRunEnd);
        }

        // ── 이벤트 ────────────────────────────────────────────────────────

        private void OnNodeSelected(NodeSelectedEvent evt)
        {
            switch (evt.Node.Type)
            {
                case NodeType.Combat:
                case NodeType.Elite:
                case NodeType.Boss:
                    CombatSetup.PendingEnemy = evt.Node.Enemy;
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
                RunManager.CompleteCurrentNode(evt.GoldEarned);
                SceneLoader.Load(SceneLoader.MAP_SCREEN);
            }
            else
            {
                // TODO Phase 1: GameOver 오버레이 표시
                SceneLoader.Load(SceneLoader.MAP_SCREEN);
            }
        }
    }
}
