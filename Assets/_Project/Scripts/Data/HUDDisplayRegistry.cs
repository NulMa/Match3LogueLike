using UnityEngine;

namespace Match3.Data
{
    [CreateAssetMenu(fileName = "HUDDisplayRegistry", menuName = "Match3/HUD/DisplayRegistry")]
    public class HUDDisplayRegistry : ScriptableObject
    {
        public TraitDisplayData[]        Traits;
        public StatusEffectDisplayData[] StatusEffects;

        public TraitDisplayData Get(EnemySpecialBehavior flag)
        {
            if (Traits == null) return null;
            foreach (var t in Traits)
                if (t != null && t.Flag == flag) return t;
            return null;
        }

        public StatusEffectDisplayData Get(StatusEffectType type)
        {
            if (StatusEffects == null) return null;
            foreach (var s in StatusEffects)
                if (s != null && s.Type == type) return s;
            return null;
        }
    }
}
