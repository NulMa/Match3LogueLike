using UnityEngine;

namespace Match3.Data
{
    [CreateAssetMenu(fileName = "ActEnemyPool_Act0", menuName = "Match3/ActEnemyPool")]
    public class ActEnemyPool : ScriptableObject
    {
        public EnemyData[] CombatEnemies;
        public EnemyData[] EliteEnemies;
        public EnemyData[] Bosses;  // 막당 보스 풀 (3종 권장). 런 시드로 1종 선택.
    }
}
