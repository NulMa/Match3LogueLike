using UnityEngine;

namespace Match3.Data
{
    [CreateAssetMenu(fileName = "ShopConfig", menuName = "Match3/ShopConfig")]
    public class ShopConfig : ScriptableObject
    {
        public int SkillPrice        = 75;
        public int RareSkillPrice    = 150;
        public int RelicPrice        = 150;
        public int RareRelicPrice    = 300;
        public int PotionPrice       = 50;
        public int PotionHealPercent = 30;
        public int SkillCount        = 2;
        public int RelicCount        = 1;
    }
}
