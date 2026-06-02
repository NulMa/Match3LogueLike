namespace Match3.Core
{
    public struct RunEndEvent
    {
        public bool IsVictory;
        public int  GoldEarned;
        public int  PlayerHpRemaining;
    }

    public struct RunCompletedEvent
    {
        public bool IsVictory;
        public int  GoldEarned;
    }
}
