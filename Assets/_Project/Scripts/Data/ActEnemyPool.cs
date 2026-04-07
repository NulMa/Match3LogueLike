using UnityEngine;

namespace Match3.Data
{
    [CreateAssetMenu(fileName = "ActEnemyPool_Act0", menuName = "Match3/ActEnemyPool")]
    public class ActEnemyPool : ScriptableObject
    {
        public EnemyData[] CombatEnemies;
        public EnemyData[] EliteEnemies;
        public EnemyData   Boss;
    }
}
