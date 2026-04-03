using UnityEngine;

namespace Match3.Board
{
    public class BoardSolver
    {
        private readonly MatchFinder _matchFinder;

        public BoardSolver(MatchFinder matchFinder)
        {
            _matchFinder = matchFinder;
        }

        public bool HasValidMove(Gem[,] grid, int cols, int rows)
            => FindHint(grid, cols, rows).HasValue;

        // 첫 번째로 유효한 스왑 위치 반환. 없으면 null.
        public (Vector2Int a, Vector2Int b)? FindHint(Gem[,] grid, int cols, int rows)
        {
            for (int col = 0; col < cols; col++)
            {
                for (int row = 0; row < rows; row++)
                {
                    if (col + 1 < cols)
                    {
                        var a = new Vector2Int(col, row);
                        var b = new Vector2Int(col + 1, row);
                        if (_matchFinder.WouldCreateMatch(grid, cols, rows, a, b))
                            return (a, b);
                    }
                    if (row + 1 < rows)
                    {
                        var a = new Vector2Int(col, row);
                        var b = new Vector2Int(col, row + 1);
                        if (_matchFinder.WouldCreateMatch(grid, cols, rows, a, b))
                            return (a, b);
                    }
                }
            }
            return null;
        }
    }
}
