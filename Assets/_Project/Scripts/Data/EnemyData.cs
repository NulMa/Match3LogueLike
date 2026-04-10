using UnityEngine;

namespace Match3.Data
{
    [CreateAssetMenu(fileName = "Enemy_New", menuName = "Match3/EnemyData")]
    public class EnemyData : ScriptableObject
    {
        public string EnemyName;
        public Sprite EnemySprite;
        public int    BaseHp;
        public int    GoldDrop;

        // 일반/엘리트 적: ActionSequence만 사용
        public EnemyActionData[] ActionSequence;

        // 보스 전용 다중 페이즈. 비어 있으면 ActionSequence 단일 사이클 사용.
        // Phase[0] = 시작 페이즈 (HpThreshold 무시), Phase[1+] = HpThreshold 조건으로 진입.
        public BossPhase[] Phases;

        [System.Serializable]
        public class BossPhase
        {
            [Tooltip("HP%가 이 값 이하로 떨어질 때 이 페이즈로 진입. Phase[0]은 무시.")]
            [UnityEngine.Range(0f, 1f)]
            public float             HpThreshold;
            public EnemyActionData[] ActionSequence;
        }

        public bool IsBoss => Phases != null && Phases.Length > 0;
    }
}
