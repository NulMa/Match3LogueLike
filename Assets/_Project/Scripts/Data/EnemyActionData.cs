using UnityEngine;

namespace Match3.Data
{
    [CreateAssetMenu(fileName = "EnemyAction_New", menuName = "Match3/EnemyActionData")]
    public class EnemyActionData : ScriptableObject
    {
        public EnemyActionType ActionType;
        public string ActionDescription;
        public Sprite ActionIcon;
        public int Value;
        public int CountdownTurns;
    }
}
