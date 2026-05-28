using Match3.Data;

namespace Match3.Core
{
    public struct GemMatchedEvent
    {
        public GemColor Color;
        public int Count;
        public int ChainIndex;  // 0=첫 매치, 1+=연쇄 단계 (자원 배율 계산에 사용)
    }

    public struct SpecialGemActivatedEvent
    {
        public GemType Type;
    }
}
