using UnityEngine;

namespace Match3.Data
{
    public enum SkillRarity
    {
        Common,
        Rare,
    }

    [CreateAssetMenu(fileName = "Skill_New", menuName = "Match3/SkillData")]
    public class SkillData : ScriptableObject
    {
        public string        SkillName;
        public string        Description;
        public Sprite        Icon;
        public SkillRarity   Rarity;
        public SkillCategory Category;
        public ResourceCost[] Costs;      // 발동 코스트 (복수 색 가능)
        public int           BaseAttackBonus;   // 부여할 턴 공격력 보너스
        public int           BaseDamage;        // 기본 딜 (딜 스킬이 아니면 0)
        public int           BaseHits;          // 기본 타수
        public int           BaseShield;        // 기본 방어막 (방어 스킬)
        public int           BaseHeal;          // 기본 회복량 (회복 스킬)
        public int           BasePoisonStacks;  // 부여할 독 스택
        public int           BasePoisonDamage;  // 독 틱 데미지 (기본 1)
        public int           BaseBleedStacks;   // 부여할 출혈 스택
        public int           BaseBleedDamage;   // 출혈 틱 데미지 (기본 1)
        public int           BaseWeaknessPercent  = 20; // 약화 데미지 감소율 % (기본 20)
        public int           BaseWeaknessDuration;     // 약화 지속 턴

        // 보석 스폰 가중치 일시 부스트 (발동 시 해당 색 가중치 증가, 0이면 미적용)
        public GemColor WeightBonusColor;
        public float    WeightBonusAmount;

        // 보상 풀에서 이 스킬에 붙을 수 있는 모디파이어 후보
        public SkillModifierData[] ModifierPool;
    }
}
