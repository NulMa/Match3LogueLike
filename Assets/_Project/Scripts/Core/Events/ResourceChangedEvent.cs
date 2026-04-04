using System.Collections.Generic;
using Match3.Data;

namespace Match3.Core
{
    // 자원 현황 갱신 시 발행 → UI 갱신용
    public struct ResourceChangedEvent
    {
        public IReadOnlyDictionary<GemColor, int> Resources;
    }
}
