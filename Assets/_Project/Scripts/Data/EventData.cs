using UnityEngine;

namespace Match3.Data
{
    [CreateAssetMenu(fileName = "Event_New", menuName = "Match3/EventData")]
    public class EventData : ScriptableObject
    {
        public string    Title;
        public string    TitleKey;
        [TextArea(2, 5)]
        public string    Description;
        public string    DescriptionKey;
        public Sprite    Illustration;  // 이벤트 팝업 일러스트 (선택)
        public EventChoice[] Choices;

        [System.Serializable]
        public class EventChoice
        {
            public string           Label;
            public string           LabelKey;
            public EventOutcomeType OutcomeType;
            public int              Value;             // 수치 (골드량, HP량, % 등)
            public EventOutcomeType SecondaryOutcome;  // 복합 결과 (없으면 None)
            public int              SecondaryValue;
        }
    }

    public enum EventOutcomeType
    {
        None,
        Gold,
        HealFlat,
        HealPercent,
        DamageFlat,
        MaxHpUp,
        GiveRandomRelic,  // 노드 시드 기반 랜덤 유물 1개 지급
        GiveRandomSkill,  // 노드 시드 기반 랜덤 스킬 1개 지급
    }
}
