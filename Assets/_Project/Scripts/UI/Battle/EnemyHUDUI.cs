using Match3.Core;
using Match3.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Match3.UI
{
    public class EnemyHUDUI : MonoBehaviour
    {
        [SerializeField] private Slider   _hpBar;
        [SerializeField] private TMP_Text _hpText;
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _actionText;

        private void OnEnable()
        {
            EventBus.Subscribe<CombatStartedEvent>(OnCombatStarted);
            EventBus.Subscribe<EnemyHpChangedEvent>(OnHpChanged);
            EventBus.Subscribe<EnemyCountdownChangedEvent>(OnNextAction);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<CombatStartedEvent>(OnCombatStarted);
            EventBus.Unsubscribe<EnemyHpChangedEvent>(OnHpChanged);
            EventBus.Unsubscribe<EnemyCountdownChangedEvent>(OnNextAction);
        }

        private void OnCombatStarted(CombatStartedEvent evt)
        {
            _hpBar.maxValue = evt.EnemyMaxHp;
            RefreshHp(evt.EnemyCurrentHp, evt.EnemyMaxHp);
            if (_nameText != null) _nameText.text = evt.EnemyName;
        }

        private void OnHpChanged(EnemyHpChangedEvent evt)
            => RefreshHp(evt.CurrentHp, evt.MaxHp);

        private void OnNextAction(EnemyCountdownChangedEvent evt)
        {
            if (_actionText != null)
                _actionText.text = ActionLabel(evt.ActionType, evt.ActionValue);
        }

        private void RefreshHp(int current, int max)
        {
            _hpBar.value = current;
            if (_hpText != null) _hpText.text = $"{current}/{max}";
        }

        private static string ActionLabel(EnemyActionType type, int value) => type switch
        {
            EnemyActionType.Attack  => $"ATK {value}",
            EnemyActionType.Defense => $"DEF {value}",
            EnemyActionType.Debuff  => $"DBF {value}",
            EnemyActionType.Buff    => $"BUF {value}",
            EnemyActionType.Special => "SPECIAL",
            _                       => "???",
        };
    }
}
