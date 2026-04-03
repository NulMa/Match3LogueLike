using Match3.Data;
using UnityEngine;

namespace Match3.Combat
{
    public abstract class BaseEntity : MonoBehaviour, IDamageable
    {
        [SerializeField] protected int _maxHp;

        public int CurrentHp { get; protected set; }
        public int MaxHp => _maxHp;
        public bool IsAlive => CurrentHp > 0;

        protected virtual void Awake()
        {
            CurrentHp = _maxHp;
        }

        public virtual void TakeDamage(int amount)
        {
            CurrentHp = Mathf.Max(0, CurrentHp - amount);
        }

        public virtual void Heal(int amount)
        {
            CurrentHp = Mathf.Min(_maxHp, CurrentHp + amount);
        }

        protected void SetHp(int max)
        {
            _maxHp = max;
            CurrentHp = max;
        }
    }
}
