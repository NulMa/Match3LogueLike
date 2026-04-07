using System.Collections.Generic;
using Match3.Data;

namespace Match3.Roguelike
{
    public static class MapGenerator
    {
        // 시스템별 시드 분리 상수
        private const int SEED_NODE_TYPE = 0x1111_1111;
        private const int SEED_ENEMY     = 0x2222_2222;
        private const int COLS         = ActMap.COLS;
        private const int REGULAR_ROWS = ActMap.REGULAR_ROWS;
        private const int TOTAL_ROWS   = ActMap.TOTAL_ROWS;
        private const int REST_ROW     = ActMap.REST_ROW;
        private const int BOSS_ROW     = ActMap.BOSS_ROW;
        private const int EARLY_ROW_MAX     = 3;  // row 0~2: 전투/이벤트/상점만
        private const int MAX_SHOPS_PER_ACT = 2;

        public static ActMap Generate(int seed, int actIndex, ActEnemyPool pool = null)
        {
            var rng      = new System.Random(seed ^ SEED_NODE_TYPE);
            var enemyRng = new System.Random(seed ^ SEED_ENEMY);
            var map      = new ActMap { Nodes = new MapNode[TOTAL_ROWS][] };

            int shopCount = 0;
            var prevTypes = new NodeType?[COLS];

            // 일반 행 (0 ~ REGULAR_ROWS-1)
            for (int row = 0; row < REGULAR_ROWS; row++)
            {
                map.Nodes[row] = new MapNode[COLS];
                var curTypes = new NodeType?[COLS];

                for (int col = 0; col < COLS; col++)
                {
                    var type     = PickNodeType(rng, row, col, prevTypes, ref shopCount);
                    int nodeSeed = seed ^ (row * 997 + col * 31) ^ (int)type;
                    var node     = new MapNode { Type = type, Row = row, Col = col, NodeSeed = nodeSeed };
                    AssignEnemy(node, pool, enemyRng);
                    map.Nodes[row][col] = node;
                    curTypes[col] = type;
                }

                prevTypes = curTypes;
            }

            // 보스 행
            int bossSeed = seed ^ (BOSS_ROW * 997) ^ (int)NodeType.Boss;
            var bossNode = new MapNode { Type = NodeType.Boss, Row = BOSS_ROW, Col = 0, NodeSeed = bossSeed };
            if (pool?.Boss != null) bossNode.Enemy = pool.Boss;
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

        // ── 노드 타입 선택 ────────────────────────────────────────────────

        private static NodeType PickNodeType(
            System.Random rng, int row, int col,
            NodeType?[] prevTypes, ref int shopCount)
        {
            // 보스 직전 행: 전부 휴식
            if (row == REST_ROW) return NodeType.Rest;

            bool isEarlyRow    = row < EARLY_ROW_MAX;
            bool prevWasEvent  = prevTypes[col] == NodeType.Event;
            bool shopAvailable = shopCount < MAX_SHOPS_PER_ACT;

            var pool = new List<(NodeType type, int weight)>
            {
                (NodeType.Combat, isEarlyRow ? 60 : 45),
            };

            if (!prevWasEvent)
                pool.Add((NodeType.Event, isEarlyRow ? 25 : 20));

            if (shopAvailable)
                pool.Add((NodeType.Shop, isEarlyRow ? 15 : 10));

            if (!isEarlyRow)
            {
                pool.Add((NodeType.Elite, 15));
                pool.Add((NodeType.Rest,  10));
            }

            var result = WeightedPick(rng, pool);
            if (result == NodeType.Shop) shopCount++;
            return result;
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
                // 가장 가까운 from 노드에서 연결 시도
                for (int dist = 0; dist <= cols; dist++)
                {
                    if (t - dist >= 0     && TryAdd(connections, t - dist, t)) break;
                    if (t + dist < cols   && TryAdd(connections, t + dist, t)) break;
                }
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

        private static int Clamp(int val, int min, int max)
            => val < min ? min : val > max ? max : val;
    }
}
