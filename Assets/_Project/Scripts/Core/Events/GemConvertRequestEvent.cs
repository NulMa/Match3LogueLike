using Match3.Data;

namespace Match3.Core
{
    // CombatManager → BoardController: 랜덤 Normal 보석 1개를 지정 색으로 변환 요청
    public struct GemConvertRequestEvent
    {
        public GemColor TargetColor;
        public int Count;
    }
}
