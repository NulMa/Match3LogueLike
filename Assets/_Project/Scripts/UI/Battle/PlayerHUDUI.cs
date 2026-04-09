using Match3.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Match3.UI
{
    public class PlayerHUDUI : MonoBehaviour
    {
        [SerializeField] private Slider _hpBar;
        [SerializeField] private TMP_Text _hpText;
        [SerializeField] private TMP_Text _shieldText;

        private void OnEnable()
        {
            EventBus.Subscribe<CombatStartedEvent>(OnCombatStarted);
            EventBus.Subscribe<PlayerHpChangedEvent>(OnHpChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<CombatStartedEvent>(OnCombatStarted);
            EventBus.Unsubscribe<PlayerHpChangedEvent>(OnHpChanged);
        }

        private void OnCombatStarted(CombatStartedEvent evt)
        {
            _hpBar.maxValue = evt.PlayerMaxHp;
            Refresh(evt.PlayerCurrentHp, evt.PlayerMaxHp, evt.PlayerShield);
        }

        private void OnHpChanged(PlayerHpChangedEvent evt)
            => Refresh(evt.CurrentHp, evt.MaxHp, evt.Shield);

        private void Refresh(int current, int max, int shield)
        {
            _hpBar.value   = current;
            _hpText.text   = $"{current}/{max}";
            _shieldText.text = shield > 0 ? $"[{shield}]" : string.Empty;
        }
    }
}
