using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Match3.Core;
using Match3.Data;
using L = Match3.Core.LocalizationManager;

namespace Match3.UI
{
    // BattleScreen 씬에 배치. ShowRelicRewardEvent 수신 시 동적 Canvas로 렐릭 3택1 UI 표시.
    public class RelicRewardUI : MonoBehaviour
    {
        [SerializeField] private Material _uiMaterial;

        private Canvas     _canvas;
        private GameObject _contentRoot;

        private static readonly Color[] RARITY_COLORS =
        {
            new Color(0.7f, 0.7f, 0.7f),   // Common  — 회색
            new Color(0.9f, 0.7f, 0.1f),   // Rare    — 금색
            new Color(0.6f, 0.2f, 0.8f),   // Cursed  — 보라
        };

        // ── 생명주기 ─────────────────────────────────────────────────────

        private void Awake()     => BuildCanvas();
        private void OnEnable()  => EventBus.Subscribe<ShowRelicRewardEvent>(OnShow);
        private void OnDisable() => EventBus.Unsubscribe<ShowRelicRewardEvent>(OnShow);

        private void OnDestroy()
        {
            if (_canvas != null) Destroy(_canvas.gameObject);
        }

        // ── Canvas ────────────────────────────────────────────────────────

        private void BuildCanvas()
        {
            var go = new GameObject("RelicRewardCanvas");
            DontDestroyOnLoad(go);

            _canvas = go.AddComponent<Canvas>();
            _canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 20;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight  = 0.5f;

            go.AddComponent<GraphicRaycaster>();

            var dim = MakeImg("Dim", go.transform, new Color(0, 0, 0, 0.7f));
            Fill(dim);

            var card = MakeImg("Card", go.transform, new Color(0.1f, 0.1f, 0.15f, 1f));
            var rt   = card.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.05f, 0.15f);
            rt.anchorMax = new Vector2(0.95f, 0.88f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            _contentRoot = card;

            _canvas.gameObject.SetActive(false);
        }

        // ── 표시 ──────────────────────────────────────────────────────────

        private void OnShow(ShowRelicRewardEvent evt)
        {
            foreach (Transform t in _contentRoot.transform) Destroy(t.gameObject);
            _canvas.gameObject.SetActive(true);

            MakeLabel(L.Get("relic_reward.title"), 46, 0.92f);
            MakeLabel(L.Get("relic_reward.gold", evt.GoldEarned), 30, 0.84f);

            var relic = evt.Choices != null && evt.Choices.Length > 0 ? evt.Choices[0] : null;

            if (relic != null)
            {
                MakeRelicCard(relic, 0.58f);
                MakeTakeBtn(relic, evt.GoldEarned);
            }

            MakeContinueBtn(L.Get("relic_reward.no_reward"), 0.18f, evt.GoldEarned, null);
        }

        private void MakeRelicCard(RelicData relic, float centerY)
        {
            var go = MakeImg($"Relic_{relic.RelicName}", _contentRoot.transform,
                             RARITY_COLORS[(int)relic.Rarity]);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.05f, centerY - 0.18f);
            rt.anchorMax = new Vector2(0.95f, centerY + 0.18f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;

            var nameGO = new GameObject("Name");
            nameGO.transform.SetParent(go.transform, false);
            nameGO.layer = 5;
            var nRT = nameGO.AddComponent<RectTransform>();
            nRT.anchorMin = new Vector2(0.05f, 0.55f);
            nRT.anchorMax = new Vector2(0.95f, 0.95f);
            nRT.offsetMin = nRT.offsetMax = Vector2.zero;
            var nTMP = nameGO.AddComponent<TextMeshProUGUI>();
            string rarityStr = L.Get("rarity." + relic.Rarity.ToString().ToLower());
            nTMP.text      = L.Get("relic_reward.rarity_label", rarityStr, relic.RelicName);
            nTMP.fontSize  = 28;
            nTMP.alignment = TextAlignmentOptions.Left;
            nTMP.color     = Color.white;

            var descGO = new GameObject("Desc");
            descGO.transform.SetParent(go.transform, false);
            descGO.layer = 5;
            var dRT = descGO.AddComponent<RectTransform>();
            dRT.anchorMin = new Vector2(0.05f, 0.05f);
            dRT.anchorMax = new Vector2(0.95f, 0.5f);
            dRT.offsetMin = dRT.offsetMax = Vector2.zero;
            var dTMP = descGO.AddComponent<TextMeshProUGUI>();
            dTMP.text               = relic.Description;
            dTMP.fontSize           = 22;
            dTMP.alignment          = TextAlignmentOptions.Left;
            dTMP.color              = new Color(0.9f, 0.9f, 0.9f);
            dTMP.enableWordWrapping = true;
        }

        private void MakeTakeBtn(RelicData relic, int goldEarned)
        {
            var go = MakeImg("TakeBtn", _contentRoot.transform, new Color(0.2f, 0.6f, 0.3f));
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.1f, 0.30f);
            rt.anchorMax = new Vector2(0.9f, 0.42f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;

            var txtGO = new GameObject("Text");
            txtGO.transform.SetParent(go.transform, false);
            txtGO.layer = 5;
            var tRT = txtGO.AddComponent<RectTransform>();
            tRT.anchorMin = Vector2.zero; tRT.anchorMax = Vector2.one;
            tRT.offsetMin = tRT.offsetMax = Vector2.zero;
            var tmp = txtGO.AddComponent<TextMeshProUGUI>();
            tmp.text      = L.Get("relic_reward.take");
            tmp.fontSize  = 28;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color     = Color.white;

            go.AddComponent<Button>().onClick.AddListener(() =>
            {
                EventBus.Emit(new RelicAcquiredEvent { Relic = relic, GoldEarned = goldEarned });
                _canvas.gameObject.SetActive(false);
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
            tmp.fontSize  = 28;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color     = Color.white;

            go.AddComponent<Button>().onClick.AddListener(() =>
            {
                EventBus.Emit(new RelicAcquiredEvent { Relic = relic, GoldEarned = goldEarned });
                _canvas.gameObject.SetActive(false);
            });
        }

        // ── 유틸 ─────────────────────────────────────────────────────────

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
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color     = Color.white;
        }
    }
}
