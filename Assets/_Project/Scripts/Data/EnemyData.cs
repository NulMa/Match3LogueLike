using UnityEngine;

namespace Match3.Data
{
    [CreateAssetMenu(fileName = "Enemy_New", menuName = "Match3/EnemyData")]
    public class EnemyData : ScriptableObject
    {
        public string EnemyName;
        public Sprite EnemySprite;
        public Sprite[] IdleFrames;
        public float IdleFrameSeconds = 0.16f;
        public int    BaseHp;
        public int    GoldDrop;

        // 일반/엘리트 적: ActionSequence만 사용
        public EnemyActionData[] ActionSequence;

        // 보스 전용 다중 페이즈. 비어 있으면 ActionSequence 단일 사이클 사용.
        // Phase[0] = 시작 페이즈 (HpThreshold 무시), Phase[1+] = HpThreshold 조건으로 진입.
        public BossPhase[] Phases;

        // ── 특수 행동 ─────────────────────────────────────────────────────
        public EnemySpecialBehavior SpecialBehavior;

        // FleeAtThreshold
        [UnityEngine.Range(0f, 1f)] public float FleeHpThreshold      = 0.5f;
        public int                               FleeCountdownTurns    = 3;

        // BonusDmgVsShield
        public float BonusDmgMultiplier = 1.5f;

        // ShieldAbsorb
        public int ShieldAbsorbPercent = 50;

        // ReviveOnce
        [UnityEngine.Range(0f, 1f)] public float ReviveHpPercent         = 0.3f;
        public int                               ReviveExplosionMultiplier = 3;

        // ReduceSkillGaugeOnAttack
        public int SkillGaugeReduceAmount = 2;

        // SpawnTilesAtHalfHp
        public BoardTileType SpawnTileType  = BoardTileType.Rock;
        public int           SpawnTileCount = 2;

        // BossShieldPhase
        [UnityEngine.Range(0f, 1f)] public float BossShieldPercent     = 0.2f;
        [UnityEngine.Range(0f, 1f)] public float BossShieldRegenPercent = 0.05f;
        public int                               BossChargeturns        = 5;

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
