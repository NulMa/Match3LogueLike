using Match3.Data;

namespace Match3.Core
{
    public struct StatusEffectEvent
    {
        public StatusEffectType Type;
        public int              Stacks;
        public bool             IsToPlayer;
    }
}
