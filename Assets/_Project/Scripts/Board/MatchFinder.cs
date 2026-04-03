using System.Collections.Generic;
using UnityEngine;

namespace Match3.Board
{
    public class MatchFinder
    {
        public HashSet<Vector2Int> FindAllMatches(Gem[,] grid, int cols, int rows)
        {
            var matched = new HashSet<Vector2Int>();

            // 가로
            for (int row = 0; row < rows; row++)
            {
                int col = 0;
                while (col < cols)
                {
                    var gem = grid[col, row];
                    if (gem == null) { col++; continue; }

                    int len = 1;
                    while (col + len < cols && grid[col + len, row]?.Color == gem.Color)
                        len++;

                    if (len >= 3)
                        for (int i = 0; i < len; i++)
                            matched.Add(new Vector2Int(col + i, row));

                    col += len;
                }
            }

            // 세로
            for (int col = 0; col < cols; col++)
            {
                int row = 0;
                while (row < rows)
                {
                    var gem = grid[col, row];
                    if (gem == null) { row++; continue; }

                    int len = 1;
                    while (row + len < rows && grid[col, row + len]?.Color == gem.Color)
                        len++;

                    if (len >= 3)
                        for (int i = 0; i < len; i++)
                            matched.Add(new Vector2Int(col, row + i));

                    row += len;
                }
            }

            return matched;
        }

        // 실제 스왑 없이 매치 여부만 확인 (교착 감지·힌트용)
        public bool WouldCreateMatch(Gem[,] grid, int cols, int rows, Vector2Int a, Vector2Int b)
        {
            (grid[a.x, a.y], grid[b.x, b.y]) = (grid[b.x, b.y], grid[a.x, a.y]);
            bool hasMatch = FindAllMatches(grid, cols, rows).Count > 0;
            (grid[a.x, a.y], grid[b.x, b.y]) = (grid[b.x, b.y], grid[a.x, a.y]);
            return hasMatch;
        }
    }
}
