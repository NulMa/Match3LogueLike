namespace Match3.Core
{
    // CombatManager가 스왑 횟수 갱신 후 발행 → UI 갱신용
    public struct SwapUsedEvent
    {
        public int SwapsRemaining;
        public int SwapsPerTurn;
    }
}
