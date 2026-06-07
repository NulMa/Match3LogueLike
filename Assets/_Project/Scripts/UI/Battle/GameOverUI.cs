using Match3.Combat;
using Match3.Core;
using Match3.Roguelike;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using L = Match3.Core.LocalizationManager;

namespace Match3.UI
{
    // ?®Î∞∞ ???ÑÏ≤¥?îÎ©¥ ?§Î≤Ñ?àÏù¥.
    // RunEndEvent(IsVictory=false) ?òÏã† ???úÏãú.
    // GameFlowController.Instance.RestartRun()?ºÎ°ú ???¨Ïãú??
    public class GameOverUI : MonoBehaviour
    {
        private static readonly bool DebugGameOverUi = false;

        private Canvas    _canvas;
        private TMP_Text  _titleText;
        private TMP_Text  _subText;
        private bool      _isInputBlocking;

        private const string INPUT_BLOCK_SOURCE = "GameOver";

        private void Awake() => BuildCanvas();

        private void OnEnable()  => EventBus.Subscribe<RunEndEvent>(OnRunEnd);
        private void OnDisable() => EventBus.Unsubscribe<RunEndEvent>(OnRunEnd);

        private void OnRunEnd(RunEndEvent evt)
        {
            if (DebugGameOverUi)
                Debug.Log($"[GameOverUI] RunEnd received. victory={evt.IsVictory}, gold={evt.GoldEarned}, hp={evt.PlayerHpRemaining}");
            if (evt.IsVictory) return;
            _subText.text = L.Get("gameover.gold", evt.GoldEarned);
            _canvas.gameObject.SetActive(true);
            SetGameplayInputBlocked(true);
            if (DebugGameOverUi)
                Debug.Log($"[GameOverUI] GameOverCanvas shown. active={_canvas.gameObject.activeSelf}");
        }

        private void OnDestroy()
        {
            SetGameplayInputBlocked(false);
        }

        // ?Ä?Ä Canvas Íµ¨ÏÑ± ?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä

        private void BuildCanvas()
        {
            var go = new GameObject("GameOverCanvas");
            go.transform.SetParent(transform, false);

            _canvas = go.AddComponent<Canvas>();
            _canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 40;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight  = 0.5f;

            go.AddComponent<GraphicRaycaster>();
            var safeRoot = SafeAreaFitter.CreateRoot("SafeArea", go.transform);

            // Î∞∞Í≤Ω ??
            MakeImage("Dim", go.transform, new Color(0f, 0f, 0f, 0.85f), Vector2.zero, Vector2.one);

            // Ïπ¥Îìú
            var card = MakeImage("Card", safeRoot,
                new Color(0.10f, 0.09f, 0.14f, 1f),
                new Vector2(0.1f, 0.3f), new Vector2(0.9f, 0.75f));
            var cardOutline = card.AddComponent<Outline>();
            cardOutline.effectColor = new Color(0.95f, 0.45f, 0.45f, 0.65f);
            cardOutline.effectDistance = new Vector2(2f, -2f);

            // ?úÎ™©
            _titleText = MakeLabel(card.transform, L.Get("gameover.title"), 80,
                new Vector2(0.05f, 0.72f), new Vector2(0.95f, 0.95f));
            _titleText.color = new Color(0.9f, 0.3f, 0.3f);

            // Î∂Ä??(Í≥®Îìú ??
            _subText = MakeLabel(card.transform, "", 38,
                new Vector2(0.05f, 0.52f), new Vector2(0.95f, 0.70f));
            _subText.color = new Color(0.8f, 0.8f, 0.8f);

            // ?§Ïãú ?úÏûë Î≤ÑÌäº
            MakeButton(card.transform, L.Get("gameover.restart"),
                new Vector2(0.1f, 0.28f), new Vector2(0.9f, 0.46f),
                new Color(0.2f, 0.45f, 0.2f), OnRestart);

            // Î©îÏù∏ Î©îÎâ¥ Î≤ÑÌäº
            MakeButton(card.transform, L.Get("gameover.quit"),
                new Vector2(0.1f, 0.08f), new Vector2(0.9f, 0.25f),
                new Color(0.35f, 0.35f, 0.35f), OnQuit);

            _canvas.gameObject.SetActive(false);
        }

        // ?Ä?Ä Î≤ÑÌäº ?°ÏÖò ?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä

        private void OnRestart()
        {
            if (DebugGameOverUi)
                Debug.Log("[GameOverUI] Restart clicked.");
            _canvas.gameObject.SetActive(false);
            SetGameplayInputBlocked(false);
            if (GameFlowController.Instance != null)
            {
                GameFlowController.Instance.RestartRun();
                return;
            }

            SaveManager.DeleteSave();
            RelicManager.Clear();
            RunState.Clear();
            SceneLoader.Load(SceneLoader.MAP_SCREEN);
        }

        private void OnQuit()
        {
            if (DebugGameOverUi)
                Debug.Log("[GameOverUI] Quit clicked.");
            _canvas.gameObject.SetActive(false);
            SetGameplayInputBlocked(false);
            SaveManager.DeleteSave();
            SceneLoader.Load(SceneLoader.MAP_SCREEN);
        }

        private void SetGameplayInputBlocked(bool blocked)
        {
            if (_isInputBlocking == blocked)
                return;

            _isInputBlocking = blocked;
            EventBus.Emit(new GameplayInputBlockChangedEvent
            {
                Source = INPUT_BLOCK_SOURCE,
                IsBlocked = blocked,
            });
        }

        // ?Ä?Ä UI ?†Ìã∏ ?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä

        private static GameObject MakeImage(string name, Transform parent,
            Color color, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go  = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.layer = 5;
            var rt  = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return go;
        }

        private static TMP_Text MakeLabel(Transform parent, string text,
            int fontSize, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go  = new GameObject("Label");
            go.transform.SetParent(parent, false);
            go.layer = 5;
            var rt  = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text      = text;
            tmp.fontSize  = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color     = Color.white;
            tmp.raycastTarget = false;
            ApplyReadableText(tmp, Mathf.Max(18f, fontSize * 0.65f), fontSize, TextWrappingModes.Normal);
            return tmp;
        }

        private static void MakeButton(Transform parent, string label,
            Vector2 anchorMin, Vector2 anchorMax,
            Color bgColor, System.Action onClick)
        {
            var go  = new GameObject("Btn");
            go.transform.SetParent(parent, false);
            go.layer = 5;
            var rt  = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var img = go.AddComponent<Image>();
            img.color = bgColor;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0.88f, 0.94f, 1f, 0.75f);
            outline.effectDistance = new Vector2(2f, -2f);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick());

            var txtGO = new GameObject("Text");
            txtGO.transform.SetParent(go.transform, false);
            txtGO.layer = 5;
            var trt   = txtGO.AddComponent<RectTransform>();
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
            var tmp   = txtGO.AddComponent<TextMeshProUGUI>();
            tmp.text      = label;
            tmp.fontSize  = 42;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color     = Color.white;
            tmp.raycastTarget = false;
            ApplyReadableText(tmp, 26f, 42f, TextWrappingModes.Normal);
        }

        private static void ApplyReadableText(
            TMP_Text tmp,
            float minSize,
            float maxSize,
            TextWrappingModes wrapping)
        {
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = minSize;
            tmp.fontSizeMax = maxSize;
            tmp.textWrappingMode = wrapping;
            tmp.overflowMode = TextOverflowModes.Truncate;
            tmp.margin = new Vector4(8f, 4f, 8f, 4f);
            TextMeshProStyleUtility.DisableOutline(tmp);
        }
    }
}
