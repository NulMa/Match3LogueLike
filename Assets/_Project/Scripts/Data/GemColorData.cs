using UnityEngine;

namespace Match3.Data
{
    [CreateAssetMenu(fileName = "GemColor_New", menuName = "Match3/GemColorData")]
    public class GemColorData : ScriptableObject
    {
        public GemColor Color;
        public Sprite Icon;
        public Sprite Symbol;       // 색맹 접근성용 심볼
        public int BaseDamage;
        public int BaseHeal;
        public int BaseShield;
        public int BaseGaugeCharge;
        public int BasePoisonStack;
    }
}
