using System.Collections.Generic;
using Match3.Data;
using UnityEngine;

namespace Match3.Board
{
    public class MatchFinder
    {
        // ── 공개 API ──────────────────────────────────────────────────────

        // 매치 그룹 목록 반환 (특수 젬 생성 정보 포함)
        public List<MatchGroup> FindMatchGroups(Gem[,] grid, int cols, int rows)
        {
            var hRuns = FindRuns(grid, cols, rows, horizontal: true);
            var vRuns = FindRuns(grid, cols, rows, horizontal: false);

            var result  = new List<MatchGroup>();
            var usedH   = new HashSet<int>();
            var usedV   = new HashSet<int>();

            // L / T 형태 감지: 같은 색 H-run과 V-run이 교차하면 합산
            for (int h = 0; h < hRuns.Count; h++)
            {
                List<int> crossingV = null;
                Vector2Int intersect = default;

                for (int v = 0; v < vRuns.Count; v++)
                {
                    if (vRuns[v].Color != hRuns[h].Color) continue;
                    var pt = FindIntersection(hRuns[h].Positions, vRuns[v].Positions);
                    if (!pt.HasValue) continue;

                    crossingV ??= new List<int>();
                    crossingV.Add(v);
                    intersect = pt.Value;
                }

                if (crossingV == null) continue;

                var group = new MatchGroup { Color = hRuns[h].Color };
                group.Positions.AddRange(hRuns[h].Positions);

                foreach (int v in crossingV)
                {
                    foreach (var p in vRuns[v].Positions)
                        if (!group.Positions.Contains(p)) group.Positions.Add(p);
                    usedV.Add(v);
                }

                usedH.Add(h);

                if (group.Positions.Count >= 5)
                {
                    group.SpecialToSpawn  = GemType.Rainbow;
                    group.SpecialSpawnPos = intersect;
                }
                result.Add(group);
            }

            // 남은 H-run
            for (int h = 0; h < hRuns.Count; h++)
            {
                if (usedH.Contains(h)) continue;
                result.Add(ClassifySingleRun(hRuns[h], isHorizontal: true));
            }

            // 남은 V-run
            for (int v = 0; v < vRuns.Count; v++)
            {
                if (usedV.Contains(v)) continue;
                result.Add(ClassifySingleRun(vRuns[v], isHorizontal: false));
            }

            return result;
        }

        // 기존 호환용: 모든 매치 위치를 HashSet으로 반환 (Rainbow 젬 제외)
        public HashSet<Vector2Int> FindAllMatches(Gem[,] grid, int cols, int rows)
        {
            var groups = FindMatchGroups(grid, cols, rows);
            var all    = new HashSet<Vector2Int>();
            foreach (var g in groups)
                foreach (var p in g.Positions)
                    all.Add(p);
            return all;
        }

        // 교착 감지 · 힌트용 (Rainbow 젬 포함 시도)
        public bool WouldCreateMatch(Gem[,] grid, int cols, int rows, Vector2Int a, Vector2Int b)
        {
            (grid[a.x, a.y], grid[b.x, b.y]) = (grid[b.x, b.y], grid[a.x, a.y]);
            bool hasMatch = FindAllMatches(grid, cols, rows).Count > 0;
            (grid[a.x, a.y], grid[b.x, b.y]) = (grid[b.x, b.y], grid[a.x, a.y]);
            return hasMatch;
        }

        // ── 내부 구조 ─────────────────────────────────────────────────────

        private struct Run
        {
            public List<Vector2Int> Positions;
            public GemColor Color;
        }

        private static List<Run> FindRuns(Gem[,] grid, int cols, int rows, bool horizontal)
        {
            var runs = new List<Run>();
            int outer = horizontal ? rows : cols;
            int inner = horizontal ? cols : rows;

            for (int o = 0; o < outer; o++)
            {
                int i = 0;
                while (i < inner)
                {
                    var gem = horizontal ? grid[i, o] : grid[o, i];

                    // Rainbow는 색 매칭 대상 아님
                    if (gem == null || gem.GemType == GemType.Rainbow) { i++; continue; }

                    int len = 1;
                    while (i + len < inner)
                    {
                        var next = horizontal ? grid[i + len, o] : grid[o, i + len];
                        if (next == null || next.GemType == GemType.Rainbow || next.Color != gem.Color) break;
                        len++;
                    }

                    if (len >= 3)
                    {
                        var run = new Run
                        {
                            Positions = new List<Vector2Int>(len),
                            Color     = gem.Color,
                        };
                        for (int k = 0; k < len; k++)
                            run.Positions.Add(horizontal
                                ? new Vector2Int(i + k, o)
                                : new Vector2Int(o, i + k));
                        runs.Add(run);
                    }
                    i += len;
                }
            }
            return runs;
        }

        private static MatchGroup ClassifySingleRun(Run run, bool isHorizontal)
        {
            var group = new MatchGroup { Color = run.Color };
            group.Positions.AddRange(run.Positions);
            int len = run.Positions.Count;
            int mid = len / 2;

            if (len >= 5)
            {
                group.SpecialToSpawn  = GemType.Rainbow;
                group.SpecialSpawnPos = run.Positions[mid];
            }
            else if (len == 4)
            {
                group.SpecialToSpawn  = isHorizontal ? GemType.CrossH : GemType.CrossV;
                group.SpecialSpawnPos = run.Positions[mid];
            }
            return group;
        }

        private static Vector2Int? FindIntersection(List<Vector2Int> a, List<Vector2Int> b)
        {
            foreach (var p in a)
                if (b.Contains(p)) return p;
            return null;
        }
    }
}
