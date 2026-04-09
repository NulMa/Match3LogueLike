using System.Collections.Generic;

namespace Match3.Data
{
    [System.Serializable]
    public class MapNode
    {
        public NodeType      Type;
        public int           Row;
        public int           Col;
        public bool          IsVisited;
        public List<int>     NextCols = new List<int>();

        // 시드 기반 결정론적 RNG — 시스템별 xor 상수로 분리
        public int           NodeSeed;
        public EnemyData     Enemy;     // Combat/Elite/Boss 노드에만 할당
        public EventData     EventData; // Event 노드에만 할당

        public const int SEED_SHOP   = 0x1A2B_3C4;
        public const int SEED_EVENT  = 0x5E6F_7A8;
        public const int SEED_REWARD = 0x4C0D_1E2F;
    }
}
