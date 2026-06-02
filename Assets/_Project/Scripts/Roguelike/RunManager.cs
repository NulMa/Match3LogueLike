using System.Collections.Generic;
using Match3.Core;
using Match3.Data;
using UnityEngine;

namespace Match3.Roguelike
{
    // 런 전체 상태. 씬 재로드 시에도 유지 (static).
    public static class RunManager
    {
        public static int      Seed        { get; private set; }
        public static int      CurrentAct  { get; private set; }
        public static int      CurrentHp   { get; private set; }
        public static int      MaxHp       { get; private set; }
        public static int      Gold        { get; private set; }
        public static ActMap[] Acts        { get; private set; }
        public static MapNode  CurrentNode { get; private set; }

        private static readonly HashSet<MapNode>  _availableNodes = new HashSet<MapNode>();
        private static readonly List<SkillData>   _playerSkills   = new List<SkillData>();

        public static IReadOnlyCollection<MapNode>  AvailableNodes => _availableNodes;
        public static IReadOnlyList<SkillData>      PlayerSkills   => _playerSkills;

        public static void AddSkill(SkillData skill)
        {
            if (skill != null && !_playerSkills.Contains(skill))
                _playerSkills.Add(skill);
        }

        // ── 런 시작 ───────────────────────────────────────────────────────

        public static void StartRun(int maxHp = 80, int seed = -1, ActEnemyPool[] enemyPools = null,
                                    SkillData[] startingSkills = null)
        {
            Seed        = seed < 0 ? Random.Range(0, int.MaxValue) : seed;
            CurrentAct  = 0;
            MaxHp       = maxHp;
            CurrentHp   = maxHp;
            Gold        = 0;
            CurrentNode = null;
            _playerSkills.Clear();
            RelicManager.Clear();
            if (startingSkills != null)
                foreach (var s in startingSkills)
                    if (s != null) _playerSkills.Add(s);

            Acts = new ActMap[3];
            for (int i = 0; i < 3; i++)
            {
                var pool = (enemyPools != null && i < enemyPools.Length) ? enemyPools[i] : null;
                Acts[i] = MapGenerator.Generate(Seed + i * 1000, i, pool);
            }

            RefreshAvailableNodes();
            EventBus.Emit(new RunStartedEvent { Seed = Seed, MaxHp = MaxHp });
        }

        // ── 노드 선택 ─────────────────────────────────────────────────────

        public static bool CanSelectNode(MapNode node) => _availableNodes.Contains(node);

        public static void SelectNode(MapNode node)
        {
            if (!CanSelectNode(node)) return;
            CurrentNode = node;
            _availableNodes.Clear();
            SaveManager.Save();
            EventBus.Emit(new NodeSelectedEvent { Node = node, StartsBattle = IsBattleNode(node) });
        }

        // ── 노드 완료 (전투 승리, 이벤트 처리, 상점 퇴장 등) ────────────

        public static void CompleteCurrentNode(int goldEarned = 0)
        {
            if (CurrentNode == null) return;

            CurrentNode.IsVisited = true;

            // 렐릭 골드 보너스 적용
            int finalGold = Mathf.RoundToInt(goldEarned * (1f + RelicManager.GetGoldPercentBonus() / 100f));
            AddGold(finalGold);

            // 렐릭 전투 후 회복
            float healPct = RelicManager.GetHealAfterCombatPct();
            if (healPct > 0f) HealPercent(healPct / 100f);

            if (CurrentNode.Type == NodeType.Boss)
            {
                if (CurrentAct < 2)
                {
                    CurrentAct++;
                    CurrentNode = null;
                    RefreshAvailableNodes();
                    SaveManager.Save();
                    EventBus.Emit(new ActClearedEvent { Act = CurrentAct - 1 });
                }
                else
                {
                    // 3 Act 전부 클리어
                    SaveManager.Save();
                    EventBus.Emit(new RunCompletedEvent { IsVictory = true, GoldEarned = Gold });
                }
                return;
            }

            RefreshAvailableNodes();
            SaveManager.Save();
            EventBus.Emit(new NodeCompletedEvent());
        }

        private static bool IsBattleNode(MapNode node)
        {
            return node != null
                && (node.Type == NodeType.Combat
                    || node.Type == NodeType.Elite
                    || node.Type == NodeType.Boss);
        }

        // ── HP ────────────────────────────────────────────────────────────

        public static void SetHp(int hp)
        {
            CurrentHp = Mathf.Clamp(hp, 0, MaxHp);
            EventBus.Emit(new RunHpChangedEvent { CurrentHp = CurrentHp, MaxHp = MaxHp });

            if (CurrentHp <= 0)
                EventBus.Emit(new RunEndEvent { IsVictory = false, GoldEarned = Gold });
        }

        public static void TakeDamage(int amount) => SetHp(CurrentHp - amount);

        public static void Heal(int amount)        => SetHp(CurrentHp + amount);

        public static void HealPercent(float pct)
            => Heal(Mathf.RoundToInt(MaxHp * pct));

        public static void AddMaxHp(int amount)
        {
            MaxHp    += amount;
            CurrentHp = Mathf.Min(CurrentHp + amount, MaxHp);
            EventBus.Emit(new RunHpChangedEvent { CurrentHp = CurrentHp, MaxHp = MaxHp });
        }

        // ── 골드 ─────────────────────────────────────────────────────────

        public static void AddGold(int amount)
        {
            if (amount <= 0) return;
            Gold += amount;
        }

        public static bool SpendGold(int amount)
        {
            if (Gold < amount) return false;
            Gold -= amount;
            return true;
        }

        // ── 저장/로드 복원용 (SaveManager 전용) ──────────────────────────

        public static void RestoreAct(int act)
        {
            CurrentAct = Mathf.Clamp(act, 0, Acts.Length - 1);
            RefreshAvailableNodes();
        }

        public static void RestoreCurrentNode(MapNode node)
        {
            CurrentNode = node;
            if (!node.IsVisited)
            {
                // 노드 선택 후 완료 전 종료 → 해당 노드 재진입 허용
                _availableNodes.Clear();
                _availableNodes.Add(node);
            }
            else
            {
                RefreshAvailableNodes();
            }
        }

        // ── 내부 ─────────────────────────────────────────────────────────

        private static void RefreshAvailableNodes()
        {
            _availableNodes.Clear();
            var act = Acts[CurrentAct];

            if (CurrentNode == null)
            {
                foreach (var node in act.Nodes[0])
                    _availableNodes.Add(node);
                return;
            }

            int nextRow = CurrentNode.Row + 1;
            if (nextRow >= ActMap.TOTAL_ROWS) return;

            var nextNodes = act.Nodes[nextRow];
            foreach (int col in CurrentNode.NextCols)
            {
                int safeCol = Mathf.Clamp(col, 0, nextNodes.Length - 1);
                _availableNodes.Add(nextNodes[safeCol]);
            }
        }
    }
}
