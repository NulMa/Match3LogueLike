namespace Match3.Data
{
    // 한 Act의 맵 데이터
    // Nodes[row][col] — row 0 = 시작(하단), row BOSS_ROW = 보스
    // 보스 행은 col 0 하나만 유효 (중앙 배치)
    [System.Serializable]
    public class ActMap
    {
        public const int COLS         = 3;
        public const int REGULAR_ROWS = 12; // 보스 제외 행 수 (0~11)
        public const int TOTAL_ROWS   = 13; // 보스 포함 (0~12)
        public const int REST_ROW     = REGULAR_ROWS - 1; // row 11: 보스 직전 휴식 보장
        public const int BOSS_ROW     = TOTAL_ROWS - 1;   // row 12

        public MapNode[][] Nodes;
    }
}
