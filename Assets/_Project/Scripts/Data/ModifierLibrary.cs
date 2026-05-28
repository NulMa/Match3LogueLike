using System.Collections.Generic;
using UnityEngine;

namespace Match3.Data
{
    // 모디파이어 자동 수집 SO.
    // 수동 등록 에셋 + Assets/Resources/Modifiers/ 폴더를 병합해 드롭 풀에 반영한다.
    [CreateAssetMenu(menuName = "Match3/ModifierLibrary")]
    public class ModifierLibrary : ScriptableObject
    {
        [SerializeField] private SkillModifierData[] _manualModifiers;

        private SkillModifierData[] _cache;

        public SkillModifierData[] AllModifiers
        {
            get
            {
                if (_cache == null || _cache.Length == 0)
                    RefreshCache();
                return _cache;
            }
        }

        // 에디터 또는 테스트에서 캐시 강제 갱신
        public void RefreshCache()
        {
            var merged = new List<SkillModifierData>();
            var seen   = new HashSet<SkillModifierData>();

            AddRange(_manualModifiers, merged, seen);
            AddRange(Resources.LoadAll<SkillModifierData>("Modifiers"), merged, seen);

            _cache = merged.ToArray();
        }

        private static void AddRange(
            IEnumerable<SkillModifierData> source,
            List<SkillModifierData> target,
            HashSet<SkillModifierData> seen)
        {
            if (source == null) return;

            foreach (var mod in source)
            {
                if (mod == null || !seen.Add(mod)) continue;
                target.Add(mod);
            }
        }
    }
}
