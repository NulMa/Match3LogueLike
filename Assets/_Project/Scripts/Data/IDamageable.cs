namespace Match3.Data
{
    public interface IDamageable
    {
        int CurrentHp { get; }
        int MaxHp { get; }
        void TakeDamage(int amount);
        void Heal(int amount);
    }
}
