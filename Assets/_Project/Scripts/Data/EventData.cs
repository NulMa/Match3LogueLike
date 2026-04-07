using UnityEngine;

namespace Match3.Data
{
    [CreateAssetMenu(fileName = "Event_New", menuName = "Match3/EventData")]
    public class EventData : ScriptableObject
    {
        public string    Title;
        [TextArea(2, 5)]
        public string    Description;
        public EventChoice[] Choices;

        [System.Serializable]
        public class EventChoice
        {
            public string          Label;
            public EventOutcomeType OutcomeType;
            public int             Value;        // 수치 (골드량, HP량, % 등)
        }
    }

    public enum EventOutcomeType
    {
        Gold,
        HealFlat,
        HealPercent,
        DamageFlat,
        MaxHpUp,
    }
}
