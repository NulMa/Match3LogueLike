using UnityEngine;

namespace Match3.Data
{
    // 저장/로드 시 SO 이름 → 레퍼런스 역참조용 카탈로그.
    // Assets/Resources/SaveCatalog.asset 에 배치해야 함.
    // Phase 2: Addressables 전환 시 이 클래스의 Find 메서드만 교체.
    [CreateAssetMenu(fileName = "SaveCatalog", menuName = "Match3/SaveCatalog")]
    public class SaveCatalog : ScriptableObject
    {
        public SkillData[] Skills;

        public SkillData FindSkill(string soName)
        {
            foreach (var s in Skills)
                if (s != null && s.name == soName) return s;
            return null;
        }
    }
}
