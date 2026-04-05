using System.Collections.Generic;
using Match3.Data;
using UnityEngine;

namespace Match3.Board
{
    public class MatchGroup
    {
        public List<Vector2Int> Positions = new();
        public GemColor Color;
        public GemType SpecialToSpawn;   // Normal = 특수 젬 생성 없음
        public Vector2Int SpecialSpawnPos;
    }
}
