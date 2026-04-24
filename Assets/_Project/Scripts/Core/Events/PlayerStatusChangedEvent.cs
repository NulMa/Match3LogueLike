namespace Match3.Core
{
    public struct PlayerStatusChangedEvent
    {
        public int PoisonStacks;
        public int PoisonDmgPerStack;
        public int WeaknessPercent;   // 0 if immune or expired
        public int WeaknessDuration;
        public int SkillCostBonus;
        public int SkillCostDuration;
    }
}
