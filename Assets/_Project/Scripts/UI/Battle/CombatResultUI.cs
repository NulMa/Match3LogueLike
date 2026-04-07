using Match3.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Match3.UI
{
    // 패배: RunEndEvent 즉시 표시 / 승리: ModifierSelectedEvent 후 표시
    public class CombatResultUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _goldText;
        [SerializeField] private Button   _retryButton;

        private CanvasGroup _canvasGroup;
        private RunEndEvent _pending;

        private void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup == null) _canvasGroup = gameObject.AddComponent<CanvasGroup>();
            Hide();
            _retryButton?.onClick.AddListener(OnRetryPressed);
        }

        private void OnEnable()
        {
            EventBus.Subscribe<RunEndEvent>(OnRunEnd);
            EventBus.Subscribe<ModifierSelectedEvent>(OnModifierSelected);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<RunEndEvent>(OnRunEnd);
            EventBus.Unsubscribe<ModifierSelectedEvent>(OnModifierSelected);
        }

        private void OnRunEnd(RunEndEvent evt)
        {
            _pending = evt;
            if (!evt.IsVictory) ShowResult(evt);
            // 승리는 ModifierSelectedEvent 후 표시
        }

        private void OnModifierSelected(ModifierSelectedEvent _) => ShowResult(_pending);

        private void ShowResult(RunEndEvent evt)
        {
            _titleText.text = evt.IsVictory ? "Victory!" : "Defeat";
            if (_goldText != null)
                _goldText.text = evt.IsVictory ? $"Gold +{evt.GoldEarned}" : string.Empty;
            Show();
        }

        private void OnRetryPressed() =>
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);

        private void Show()
        {
            _canvasGroup.alpha          = 1f;
            _canvasGroup.interactable   = true;
            _canvasGroup.blocksRaycasts = true;
        }

        private void Hide()
        {
            _canvasGroup.alpha          = 0f;
            _canvasGroup.interactable   = false;
            _canvasGroup.blocksRaycasts = false;
        }
    }
}
