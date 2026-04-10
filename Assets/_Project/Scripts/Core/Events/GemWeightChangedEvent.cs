using Match3.Data;

namespace Match3.Core
{
    // 스킬 발동으로 인한 전투 중 보석 스폰 가중치 일시 증가
    public struct GemWeightChangedEvent
    {
        public GemColor Color;
        public float    Delta;
    }
}
