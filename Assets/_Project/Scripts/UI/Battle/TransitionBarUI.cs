using Match3.Core;
using TMPro;
using L = Match3.Core.LocalizationManager;
using UnityEngine;

namespace Match3.UI
{
    public class TransitionBarUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text _swapCountText;

        private void Awake()
        {
            TextMeshProStyleUtility.ApplyDefaultFontToChildren(transform);
        }

        private void OnEnable()
        {
            EventBus.Subscribe<CombatStartedEvent>(OnCombatStarted);
            EventBus.Subscribe<SwapUsedEvent>(OnSwapUsed);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<CombatStartedEvent>(OnCombatStarted);
            EventBus.Unsubscribe<SwapUsedEvent>(OnSwapUsed);
        }

        private void OnCombatStarted(CombatStartedEvent _)
        {
            // 초기값은 SwapUsedEvent로 전달됨
        }

        private void OnSwapUsed(SwapUsedEvent evt)
        {
            if (_swapCountText != null)
                _swapCountText.text = L.Get("swap.count", evt.SwapsRemaining, evt.SwapsPerTurn);
        }
    }
}
