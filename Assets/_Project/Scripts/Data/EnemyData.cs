using UnityEngine;

namespace Match3.Data
{
    [CreateAssetMenu(fileName = "Enemy_New", menuName = "Match3/EnemyData")]
    public class EnemyData : ScriptableObject
    {
        public string EnemyName;
        public Sprite EnemySprite;
        public int BaseHp;
        public int GoldDrop;
        public EnemyActionData[] ActionSequence;
    }
}
