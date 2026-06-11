namespace Match3.Core
{
    public enum EnemyAnimationState
    {
        Idle,
        Attack,
        Death,
    }

    public struct EnemyAnimationRequestedEvent
    {
        public string EnemyName;
        public EnemyAnimationState State;
        public float FrameSeconds;
        public bool HoldLastFrame;
    }
}
