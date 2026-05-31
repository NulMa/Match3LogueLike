using System.Collections.Generic;
using Match3.Data;
using UnityEngine;

namespace Match3.Roguelike
{
    public static class MapGenerator
    {
        // 시스템별 시드 분리 상수
        private const int SEED_NODE_TYPE = 0x1111_1111;
        private const int SEED_ENEMY     = 0x2222_2222;
        private const int SEED_EVENT     = 0x3333_3333;
        private const int COLS         = ActMap.COLS;
        private const int REGULAR_ROWS = ActMap.REGULAR_ROWS;
        private const int TOTAL_ROWS   = ActMap.TOTAL_ROWS;
        private const int REST_ROW     = ActMap.REST_ROW;
        private const int BOSS_ROW     = ActMap.BOSS_ROW;
        private const int EARLY_ROW_MAX     = 3;  // row 0~2: 전투/이벤트/상점만
        // 경로별 노드 타입 상한 (열 단위 근사)
        private const int MAX_ELITE_PER_COL = 4;
        private const int MAX_REST_PER_COL  = 2; // REST_ROW 강제 1 별도이므로 합산 3
        private const int MAX_SHOP_PER_COL  = 3;

        public static ActMap Generate(int seed, int actIndex, ActEnemyPool pool = null)
        {
            var rng       = new System.Random(seed ^ SEED_NODE_TYPE);
            var enemyRng  = new System.Random(seed ^ SEED_ENEMY);
            var eventRng  = new System.Random(seed ^ SEED_EVENT);
            var map       = new ActMap { Nodes = new MapNode[TOTAL_ROWS][] };
            var eventPool = UnityEngine.Resources.LoadAll<EventData>("Events");

            // 열 수를 시드 기반으로 3~5 랜덤 결정
            int cols = ActMap.COLS + rng.Next(0, 3);

            var prevTypes  = new NodeType?[cols];
            var eliteCount = new int[cols];
            var restCount  = new int[cols];
            var shopCount  = new int[cols];

            // 일반 행 (0 ~ REGULAR_ROWS-1)
            for (int row = 0; row < REGULAR_ROWS; row++)
            {
                map.Nodes[row] = new MapNode[cols];
                var curTypes = new NodeType?[cols];

                for (int col = 0; col < cols; col++)
                {
                    var type = PickNodeType(rng, row, col, prevTypes,
                                           eliteCount[col], restCount[col], shopCount[col]);
                    if (type == NodeType.Elite) eliteCount[col]++;
                    if (type == NodeType.Rest)  restCount[col]++;
                    if (type == NodeType.Shop)  shopCount[col]++;

                    int nodeSeed = seed ^ (row * 997 + col * 31) ^ (int)type;
                    var node     = new MapNode { Type = type, Row = row, Col = col, NodeSeed = nodeSeed };
                    AssignEnemy(node, pool, enemyRng);
                    AssignEvent(node, eventPool, eventRng);
                    map.Nodes[row][col] = node;
                    curTypes[col] = type;
                }

                prevTypes = curTypes;
            }

            // 보스 행 — 풀에서 시드 기반으로 1종 선택
            int bossSeed = seed ^ (BOSS_ROW * 997) ^ (int)NodeType.Boss;
            var bossNode = new MapNode { Type = NodeType.Boss, Row = BOSS_ROW, Col = 0, NodeSeed = bossSeed };
            if (pool != null && pool.Bosses != null && pool.Bosses.Length > 0)
                bossNode.Enemy = pool.Bosses[new System.Random(bossSeed).Next(pool.Bosses.Length)];
            map.Nodes[BOSS_ROW] = new MapNode[] { bossNode };

            // 연결 생성: row 0 ~ REST_ROW-1
            for (int row = 0; row < REST_ROW; row++)
                BuildConnections(rng, map.Nodes[row], map.Nodes[row + 1]);

            // 보스 직전 행(REST_ROW) → 보스 연결
            foreach (var node in map.Nodes[REST_ROW])
                node.NextCols.Add(0);

            return map;
        }

        // ── 적 배치 ───────────────────────────────────────────────────────

        private static void AssignEnemy(MapNode node, ActEnemyPool pool, System.Random rng)
        {
            if (pool == null) return;

            switch (node.Type)
            {
                case NodeType.Combat when pool.CombatEnemies?.Length > 0:
                    node.Enemy = pool.CombatEnemies[rng.Next(pool.CombatEnemies.Length)];
                    break;
                case NodeType.Elite when pool.EliteEnemies?.Length > 0:
                    node.Enemy = pool.EliteEnemies[rng.Next(pool.EliteEnemies.Length)];
                    break;
            }
        }

        // ── 이벤트 배치 ───────────────────────────────────────────────────

        private static void AssignEvent(MapNode node, EventData[] pool, System.Random rng)
        {
            if (node.Type != NodeType.Event) return;
            if (pool == null || pool.Length == 0) return;
            node.EventData = pool[rng.Next(pool.Length)];
        }

        // ── 노드 타입 선택 ────────────────────────────────────────────────

        private static NodeType PickNodeType(
            System.Random rng, int row, int col, NodeType?[] prevTypes,
            int colElite, int colRest, int colShop)
        {
            // 보스 직전 행: 전부 휴식
            if (row == REST_ROW) return NodeType.Rest;

            bool isEarlyRow = row < EARLY_ROW_MAX;
            var  prev       = prevTypes[col];

            var pool = new List<(NodeType type, int weight)>
            {
                (NodeType.Combat, isEarlyRow ? 60 : 20),
            };

            // Event: 연속 금지
            if (prev != NodeType.Event)
                pool.Add((NodeType.Event, isEarlyRow ? 35 : 30));

            // Elite: 초반 금지, 연속 금지, 경로 상한 4
            if (!isEarlyRow && prev != NodeType.Elite && colElite < MAX_ELITE_PER_COL)
                pool.Add((NodeType.Elite, 30));

            // Rest: 초반 금지, 연속 금지, 경로 상한 2 (REST_ROW 별도)
            if (!isEarlyRow && prev != NodeType.Rest && colRest < MAX_REST_PER_COL)
                pool.Add((NodeType.Rest, 10));

            // Shop: 연속 금지, 경로 상한 3
            if (prev != NodeType.Shop && colShop < MAX_SHOP_PER_COL)
                pool.Add((NodeType.Shop, isEarlyRow ? 15 : 10));

            return WeightedPick(rng, pool);
        }

        private static NodeType WeightedPick(System.Random rng, List<(NodeType type, int weight)> pool)
        {
            int total = 0;
            foreach (var (_, w) in pool) total += w;

            int roll = rng.Next(total);
            int acc  = 0;
            foreach (var (type, w) in pool)
            {
                acc += w;
                if (roll < acc) return type;
            }
            return pool[0].type;
        }

        // ── 연결 생성 ─────────────────────────────────────────────────────
        // 규칙: 각 노드 1~2개 연결, 교차 없음, 고립 없음

        private static void BuildConnections(System.Random rng, MapNode[] from, MapNode[] to)
        {
            int cols        = from.Length;
            int toCols      = to.Length;
            var connections = new List<(int f, int t)>();

            // 1. 각 노드 기본 연결 1개 (±1 범위)
            for (int c = 0; c < cols; c++)
            {
                int delta  = rng.Next(3) - 1; // -1, 0, 1
                int target = Clamp(c + delta, 0, toCols - 1);
                TryAdd(connections, c, target);
            }

            // 2. to 쪽 고립 노드 보완
            for (int t = 0; t < toCols; t++)
            {
                if (HasIncoming(connections, t)) continue;
                for (int dist = 0; dist <= cols; dist++)
                {
                    if (t - dist >= 0   && TryAdd(connections, t - dist, t)) break;
                    if (t + dist < cols && TryAdd(connections, t + dist, t)) break;
                }
            }

            // 2b. from 쪽 고립 노드 보완 (교차 체크로 연결 못 받은 경우)
            for (int f = 0; f < cols; f++)
            {
                if (HasOutgoing(connections, f)) continue;
                for (int dist = 0; dist <= toCols; dist++)
                {
                    if (f - dist >= 0      && TryAdd(connections, f, Clamp(f - dist, 0, toCols - 1))) break;
                    if (f + dist < toCols  && TryAdd(connections, f, Clamp(f + dist, 0, toCols - 1))) break;
                }
                // 교차 불가 시 교차 허용하고 강제 연결
                if (!HasOutgoing(connections, f))
                    connections.Add((f, Clamp(f, 0, toCols - 1)));
            }

            // 3. 추가 연결 (40% 확률, ±1 범위)
            for (int c = 0; c < cols; c++)
            {
                if (rng.NextDouble() > 0.4) continue;
                int delta  = rng.Next(2) == 0 ? -1 : 1;
                int target = Clamp(c + delta, 0, toCols - 1);
                TryAdd(connections, c, target);
            }

            // 적용
            foreach (var (f, t) in connections)
                if (!from[f].NextCols.Contains(t))
                    from[f].NextCols.Add(t);
        }

        private static bool TryAdd(List<(int f, int t)> connections, int f, int t)
        {
            if (connections.Contains((f, t))) return false;
            if (IsCrossing(connections, f, t)) return false;
            connections.Add((f, t));
            return true;
        }

        // 교차 판정: (f1→t1)과 (f→t)가 X자로 겹치면 true
        private static bool IsCrossing(List<(int f, int t)> existing, int newF, int newT)
        {
            foreach (var (f, t) in existing)
            {
                if (f == newF || t == newT) continue;
                if ((f < newF && t > newT) || (f > newF && t < newT)) return true;
            }
            return false;
        }

        private static bool HasIncoming(List<(int f, int t)> connections, int t)
        {
            foreach (var (_, to) in connections)
                if (to == t) return true;
            return false;
        }

        private static bool HasOutgoing(List<(int f, int t)> connections, int f)
        {
            foreach (var (from, _) in connections)
                if (from == f) return true;
            return false;
        }

        private static int Clamp(int val, int min, int max)
            => val < min ? min : val > max ? max : val;
    }
}
