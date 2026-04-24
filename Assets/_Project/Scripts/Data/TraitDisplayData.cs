using UnityEngine;

namespace Match3.Data
{
    [CreateAssetMenu(fileName = "Trait_New", menuName = "Match3/HUD/TraitDisplay")]
    public class TraitDisplayData : ScriptableObject
    {
        public EnemySpecialBehavior Flag;
        public Sprite               Icon;
        public string               TitleKey;
        public string               BodyKey;
    }
}
