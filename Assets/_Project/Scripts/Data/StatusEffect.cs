namespace Match3.Data
{
    // 엔티티가 보유한 상태이상 인스턴스 (런타임).
    // DOT(Poison/Bleed): Stacks = 남은 스택 (매 틱 1 감소), Value = 틱당 데미지
    // Weakness       : Value = 공격력 감소량, Duration = 남은 턴 수
    public class StatusEffect
    {
        public StatusEffectType Type     { get; }
        public int              Value    { get; }      // 틱 데미지 or 약화 감소량
        public int              Stacks   { get; private set; } // DOT 전용
        public int              Duration { get; private set; } // Weakness 전용

        public StatusEffect(StatusEffectType type, int value, int stacks = 0, int duration = 0)
        {
            Type     = type;
            Value    = value;
            Stacks   = stacks;
            Duration = duration;
        }

        // DOT 스택 추가
        public void AddStacks(int amount) => Stacks += amount;

        // 약화 지속 추가 (중첩 시 합산)
        public void AddDuration(int duration) => Duration += duration;

        // DOT 틱: 현재 스택 데미지 반환 후 스택 -1
        public int TickDot()
        {
            int dmg = Stacks * Value;
            if (Stacks > 0) Stacks--;
            return dmg;
        }

        // 약화 턴 감소. 0 도달 시 만료
        public void TickDuration()
        {
            if (Duration > 0) Duration--;
        }

        public bool IsExpired => Type switch
        {
            StatusEffectType.Weakness => Duration <= 0,
            _                         => Stacks <= 0,
        };
    }
}
