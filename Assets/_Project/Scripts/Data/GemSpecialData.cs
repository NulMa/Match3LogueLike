using UnityEngine;

namespace Match3.Data
{
    [CreateAssetMenu(fileName = "GemSpecial_New", menuName = "Match3/GemSpecialData")]
    public class GemSpecialData : ScriptableObject
    {
        public GemType Type;
        public Sprite  Icon;
    }
}
