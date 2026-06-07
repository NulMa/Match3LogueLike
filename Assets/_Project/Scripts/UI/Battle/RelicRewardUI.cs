using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Match3.Core;
using Match3.Data;
using L = Match3.Core.LocalizationManager;

namespace Match3.UI
{
    // BattleScreen ?¬ì— ë°°ì¹˜. ShowRelicRewardEvent ?˜ì‹  ???™ì  Canvasë¡??ë¦­ 3?? UI ?œì‹œ.
    public class RelicRewardUI : MonoBehaviour
    {
        [SerializeField] private Material _uiMaterial;

        private Canvas     _canvas;
        private GameObject _contentRoot;
        private bool       _isInputBlocking;

        private const string INPUT_BLOCK_SOURCE = "RelicReward";

        private static readonly Color[] RARITY_COLORS =
        {
            new Color(0.7f, 0.7f, 0.7f),   // Common  ???Œìƒ‰
            new Color(0.9f, 0.7f, 0.1f),   // Rare    ??ê¸ˆìƒ‰
            new Color(0.6f, 0.2f, 0.8f),   // Cursed  ??ë³´ë¼
        };

        // ?€?€ ?ëª…ì£¼ê¸° ?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€

        private void Awake()     => BuildCanvas();
        private void OnEnable()  => EventBus.Subscribe<ShowRelicRewardEvent>(OnShow);
        private void OnDisable() => EventBus.Unsubscribe<ShowRelicRewardEvent>(OnShow);

        private void OnDestroy()
        {
            SetGameplayInputBlocked(false);
            if (_canvas != null) Destroy(_canvas.gameObject);
        }

        // ?€?€ Canvas ?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€

        private void BuildCanvas()
        {
            var go = new GameObject("RelicRewardCanvas");
            // Keep the overlay at scene root so a parent RectTransform cannot clamp it.

            _canvas = go.AddComponent<Canvas>();
            _canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 40;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight  = 0.5f;

            go.AddComponent<GraphicRaycaster>();
            var safeRoot = SafeAreaFitter.CreateRoot("SafeArea", go.transform);

            var dim = MakeImg("Dim", go.transform, new Color(0, 0, 0, 0.62f));
            dim.GetComponent<Image>().raycastTarget = false;
            Fill(dim);

            var card = MakeImg("Card", safeRoot, new Color(0.10f, 0.11f, 0.16f, 1f));
            card.GetComponent<Image>().raycastTarget = false;
            var cardOutline = card.AddComponent<Outline>();
            cardOutline.effectColor = new Color(0.55f, 0.70f, 0.95f, 0.55f);
            cardOutline.effectDistance = new Vector2(2f, -2f);
            var rt   = card.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.05f, 0.15f);
            rt.anchorMax = new Vector2(0.95f, 0.88f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            _contentRoot = card;

            _canvas.gameObject.SetActive(false);
        }

        // ?€?€ ?œì‹œ ?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€

        private void OnShow(ShowRelicRewardEvent evt)
        {
            foreach (Transform t in _contentRoot.transform) Destroy(t.gameObject);
            _canvas.gameObject.SetActive(true);
            SetGameplayInputBlocked(true);

            MakeLabel(L.Get("relic_reward.title"), 52, 0.92f);
            MakeLabel(L.Get("relic_reward.gold", evt.GoldEarned), 36, 0.84f);

            var choices = evt.Choices ?? System.Array.Empty<RelicData>();
            for (int i = 0; i < choices.Length; i++)
            {
                if (choices[i] == null) continue;
                MakeRelicCard(choices[i], 0.72f - i * 0.18f, evt.GoldEarned);
            }

            MakeContinueBtn(L.Get("relic_reward.no_reward"), 0.16f, evt.GoldEarned, null);
        }

        private void MakeRelicCard(RelicData relic, float centerY, int goldEarned)
        {
            var go = MakeImg($"Relic_{relic.RelicName}", _contentRoot.transform, new Color(0.14f, 0.15f, 0.22f, 1f));
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.06f, centerY - 0.075f);
            rt.anchorMax = new Vector2(0.94f, centerY + 0.075f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;

            string rarityStr = L.Get("rarity." + relic.Rarity.ToString().ToLower());

            var accent = MakeImg("RarityAccent", go.transform, RarityColor(relic));
            accent.GetComponent<Image>().raycastTarget = false;
            var accentRt = accent.GetComponent<RectTransform>();
            accentRt.anchorMin = new Vector2(0f, 0f);
            accentRt.anchorMax = new Vector2(0.025f, 1f);
            accentRt.offsetMin = accentRt.offsetMax = Vector2.zero;

            MakeText(go.transform, "Name", L.Get("relic_reward.rarity_label", rarityStr, relic.RelicName),
                     30, new Vector2(0.07f, 0.56f), new Vector2(0.94f, 0.9f), Color.white, TextAlignmentOptions.Left);
            MakeText(go.transform, "Desc", relic.Description,
                     24, new Vector2(0.07f, 0.12f), new Vector2(0.94f, 0.52f), new Color(0.88f, 0.9f, 0.94f),
                     TextAlignmentOptions.Left);

            var outline = go.AddComponent<Outline>();
            outline.effectColor = RarityColor(relic);
            outline.effectDistance = new Vector2(2f, -2f);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            ApplyButtonColors(btn, new Color(0.14f, 0.15f, 0.22f, 1f),
                              new Color(0.2f, 0.23f, 0.34f, 1f),
                              new Color(0.32f, 0.34f, 0.44f, 1f));
            btn.onClick.AddListener(() =>
            {
                EventBus.Emit(new RelicAcquiredEvent { Relic = relic, GoldEarned = goldEarned });
                HideCanvas();
            });
        }

        private void MakeContinueBtn(string label, float anchorY, int goldEarned, RelicData relic)
        {
            var go = MakeImg("ContinueBtn", _contentRoot.transform, new Color(0.2f, 0.4f, 0.7f));
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.1f, anchorY - 0.06f);
            rt.anchorMax = new Vector2(0.9f, anchorY + 0.06f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;

            var txtGO = new GameObject("Text");
            txtGO.transform.SetParent(go.transform, false);
            txtGO.layer = 5;
            var tRT = txtGO.AddComponent<RectTransform>();
            tRT.anchorMin = Vector2.zero; tRT.anchorMax = Vector2.one;
            tRT.offsetMin = tRT.offsetMax = Vector2.zero;
            var tmp = txtGO.AddComponent<TextMeshProUGUI>();
            tmp.text      = label;
            tmp.fontSize  = 34;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color     = Color.white;
            tmp.raycastTarget = false;
            ApplyTextReadability(tmp, 22f, 34f, TextWrappingModes.Normal);

            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0.78f, 0.90f, 1f, 0.85f);
            outline.effectDistance = new Vector2(2f, -2f);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            ApplyButtonColors(btn, new Color(0.2f, 0.4f, 0.7f), new Color(0.28f, 0.5f, 0.85f), new Color(0.15f, 0.3f, 0.55f));
            btn.onClick.AddListener(() =>
            {
                EventBus.Emit(new RelicAcquiredEvent { Relic = relic, GoldEarned = goldEarned });
                HideCanvas();
            });
        }

        private void HideCanvas()
        {
            _canvas.gameObject.SetActive(false);
            SetGameplayInputBlocked(false);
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

        // ?€?€ ? í‹¸ ?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€?€

        private GameObject MakeImg(string name, Transform parent, Color color)
        {
            var go  = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.layer = 5;
            go.AddComponent<RectTransform>();
            var img = go.AddComponent<Image>();
            img.color    = color;
            img.material = _uiMaterial;
            return go;
        }

        private static void Fill(GameObject go)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        private void MakeLabel(string text, int fontSize, float anchorY)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(_contentRoot.transform, false);
            go.layer = 5;
            var rt  = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.05f, anchorY - 0.04f);
            rt.anchorMax = new Vector2(0.95f, anchorY + 0.04f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text      = text;
            tmp.fontSize  = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color     = Color.white;
            tmp.raycastTarget = false;
            ApplyTextReadability(tmp, Mathf.Max(16f, fontSize * 0.68f), fontSize, TextWrappingModes.Normal);
        }

        private TextMeshProUGUI MakeText(Transform parent, string name, string text, int fontSize, Vector2 anchorMin,
                                         Vector2 anchorMax, Color color, TextAlignmentOptions alignment)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.layer = 5;
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text               = text;
            tmp.fontSize           = fontSize;
            tmp.fontStyle          = FontStyles.Bold;
            tmp.alignment          = alignment;
            tmp.color              = color;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode     = TextOverflowModes.Truncate;
            tmp.raycastTarget     = false;
            ApplyTextReadability(tmp, Mathf.Max(14f, fontSize * 0.72f), fontSize, TextWrappingModes.Normal);
            return tmp;
        }

        private static void ApplyTextReadability(
            TextMeshProUGUI tmp,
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

        private static Color RarityColor(RelicData relic)
        {
            int index = Mathf.Clamp((int)relic.Rarity, 0, RARITY_COLORS.Length - 1);
            return RARITY_COLORS[index];
        }

        private static void ApplyButtonColors(Button button, Color normal, Color highlighted, Color pressed)
        {
            var colors = button.colors;
            colors.normalColor      = normal;
            colors.highlightedColor = highlighted;
            colors.selectedColor    = highlighted;
            colors.pressedColor     = pressed;
            colors.disabledColor    = new Color(normal.r, normal.g, normal.b, 0.45f);
            colors.colorMultiplier  = 1f;
            button.colors = colors;
        }
    }
}
