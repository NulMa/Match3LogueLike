using UnityEngine;

namespace Match3.Data
{
    // 모디파이어 자동 수집 SO.
    // Assets/Resources/Modifiers/ 폴더에 SO를 넣으면 자동 포함.
    // 수동 등록 불필요 — 폴더에 추가하는 것만으로 드롭 풀에 반영됨.
    [CreateAssetMenu(menuName = "Match3/ModifierLibrary")]
    public class ModifierLibrary : ScriptableObject
    {
        private SkillModifierData[] _cache;

        public SkillModifierData[] AllModifiers
        {
            get
            {
                if (_cache == null || _cache.Length == 0)
                    _cache = Resources.LoadAll<SkillModifierData>("Modifiers");
                return _cache;
            }
        }

        // 에디터 또는 테스트에서 캐시 강제 갱신
        public void RefreshCache() =>
            _cache = Resources.LoadAll<SkillModifierData>("Modifiers");
    }
}
