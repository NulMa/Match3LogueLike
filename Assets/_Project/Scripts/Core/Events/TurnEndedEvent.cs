using System.Collections.Generic;
using Match3.Data;

namespace Match3.Core
{
    // 플레이어가 턴 종료 버튼 눌렀을 때 발행
    public struct TurnEndedEvent
    {
        public Dictionary<GemColor, int> UnusedResources;  // 이번 턴 미사용 자원
    }
}
