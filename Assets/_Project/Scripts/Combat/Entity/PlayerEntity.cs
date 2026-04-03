using UnityEngine;

namespace Match3.Combat
{
    public class PlayerEntity : BaseEntity
    {
        public const int MAX_GAUGE = 100;

        public int Shield { get; private set; }
        public int SkillGauge { get; private set; }

        public override void TakeDamage(int amount)
        {
            int absorbed = Mathf.Min(Shield, amount);
            Shield -= absorbed;
            base.TakeDamage(amount - absorbed);
        }

        public void AddShield(int amount)
        {
            Shield += amount;
        }

        // 방어막은 플레이어 턴 종료 시 만료
        public void ExpireShield()
        {
            Shield = 0;
        }

        public void ChargeGauge(int amount)
        {
            SkillGauge = Mathf.Min(MAX_GAUGE, SkillGauge + amount);
        }

        public bool TryConsumeGauge(int cost)
        {
            if (SkillGauge < cost) return false;
            SkillGauge -= cost;
            return true;
        }
    }
}
