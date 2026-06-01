using Match3.Data;

namespace Match3.Core
{
    // 모디파이어 3택 완료 시 발행 → CombatResultUI가 승리 화면 표시
    public struct ModifierSelectedEvent { }

    public struct ModifierRewardCandidatesEvent
    {
        public SkillData[] UnlockableSkills;
    }
}
