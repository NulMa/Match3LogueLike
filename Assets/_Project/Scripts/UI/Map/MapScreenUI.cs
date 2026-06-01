using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Match3.Core;
using Match3.Data;
using Match3.Roguelike;

namespace Match3.UI
{
    public class MapScreenUI : MonoBehaviour
    {
        [Header("Config")]
        [SerializeField] private MapNodeConfig _nodeConfig;
        [SerializeField] private Material      _uiMaterial; // Sprites-Default 할당

        [Header("Layout")]
        [SerializeField] private float   _rowHeight    = 160f;
        [SerializeField] private float   _colSpacing   = 220f;
        [SerializeField] private float   _lineWidth    = 6f;
        [SerializeField] private float   _jitterAmount = 55f; // 행 내 x 랜덤 흔들림 (STS 스타일)
        [SerializeField] private Vector2 _nodeSize     = new Vector2(110f, 110f);

        private RectTransform            _mapContent;
        private ScrollRect               _scrollRect;
        private readonly List<MapNodeUI> _allNodeUIs   = new List<MapNodeUI>();
        private TextMeshProUGUI          _hpText;
        private TextMeshProUGUI          _hapticsText;

        // 행×열 → x 오프셋 (시드 기반 랜덤, 선 그리기에서도 재사용)
        private readonly Dictionary<(int, int), float> _xJitter = new Dictionary<(int, int), float>();

        // ── 생명주기 ──────────────────────────────────────────────────────

        private void Awake()     => BuildCanvasHierarchy();
        private void OnEnable()
        {
            EventBus.Subscribe<NodeSelectedEvent>(OnNodeSelected);
            EventBus.Subscribe<NodeCompletedEvent>(OnNodeCompleted);
            EventBus.Subscribe<RunHpChangedEvent>(OnHpChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<NodeSelectedEvent>(OnNodeSelected);
            EventBus.Unsubscribe<NodeCompletedEvent>(OnNodeCompleted);
            EventBus.Unsubscribe<RunHpChangedEvent>(OnHpChanged);
        }

        // ── 외부 호출 ─────────────────────────────────────────────────────

        public void Show()
        {
            gameObject.SetActive(true);
            BuildMap(RunManager.Acts[RunManager.CurrentAct]);
        }

        public void Hide() => gameObject.SetActive(false);

        // ── Canvas 계층 생성 ──────────────────────────────────────────────

        private void BuildCanvasHierarchy()
        {
            var canvasGO = new GameObject("MapCanvas");

            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 0;

            var scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight  = 0.5f;

            canvasGO.AddComponent<GraphicRaycaster>();
            var safeRoot = SafeAreaFitter.CreateRoot("SafeArea", canvasGO.transform);

            // MapScreen has no scene-owned EventSystem. Keep this scene-local so BattleScreen's EventSystem remains unique after scene loads.
            if (EventSystem.current == null)
            {
                var esGO = new GameObject("MapEventSystem");
                esGO.AddComponent<EventSystem>();
                esGO.AddComponent<InputSystemUIInputModule>();
            }

            // ── HP 표시 (상단 고정) ───────────────────────────────────────
            var hpBarGO = MakeRT("HpBar", safeRoot);
            var hpBarRT = hpBarGO.GetComponent<RectTransform>();
            hpBarRT.anchorMin        = new Vector2(0f, 0.93f);
            hpBarRT.anchorMax        = new Vector2(1f, 1f);
            hpBarRT.offsetMin        = Vector2.zero;
            hpBarRT.offsetMax        = Vector2.zero;
            SetImg(hpBarGO, new Color(0.05f, 0.05f, 0.1f, 0.95f));

            var hpTextGO = MakeRT("HpText", hpBarGO.transform);
            var hpTextRT = hpTextGO.GetComponent<RectTransform>();
            hpTextRT.anchorMin = Vector2.zero;
            hpTextRT.anchorMax = new Vector2(0.56f, 1f);
            hpTextRT.offsetMin = new Vector2(20f, 0f);
            hpTextRT.offsetMax = Vector2.zero;
            _hpText = hpTextGO.AddComponent<TextMeshProUGUI>();
            _hpText.fontSize  = 36;
            _hpText.alignment = TextAlignmentOptions.MidlineLeft;
            _hpText.color     = new Color(1f, 0.35f, 0.35f);
            RefreshHpText();

            var hapticsGO = MakeRT("HapticsToggleBtn", hpBarGO.transform);
            var hapticsRT = hapticsGO.GetComponent<RectTransform>();
            hapticsRT.anchorMin = new Vector2(0.57f, 0.1f);
            hapticsRT.anchorMax = new Vector2(0.74f, 0.9f);
            hapticsRT.offsetMin = Vector2.zero;
            hapticsRT.offsetMax = Vector2.zero;
            SetImg(hapticsGO, new Color(0.16f, 0.28f, 0.45f, 0.92f));
            var hapticsBtn = hapticsGO.AddComponent<Button>();
            hapticsBtn.onClick.AddListener(() =>
            {
                GameplaySettings.ToggleHaptics();
                RefreshHapticsText();
            });

            var hapticsLabel = MakeRT("Label", hapticsGO.transform);
            FillParent(hapticsLabel);
            _hapticsText = hapticsLabel.AddComponent<TextMeshProUGUI>();
            _hapticsText.fontSize  = 24;
            _hapticsText.alignment = TextAlignmentOptions.Center;
            _hapticsText.color     = Color.white;
            RefreshHapticsText();

            // ── 새 런 버튼 (우측) ─────────────────────────────────────────
            var newRunGO = MakeRT("NewRunBtn", hpBarGO.transform);
            var newRunRT = newRunGO.GetComponent<RectTransform>();
            newRunRT.anchorMin = new Vector2(0.76f, 0.1f);
            newRunRT.anchorMax = new Vector2(0.98f, 0.9f);
            newRunRT.offsetMin = Vector2.zero;
            newRunRT.offsetMax = Vector2.zero;
            SetImg(newRunGO, new Color(0.55f, 0.15f, 0.15f, 0.9f));
            var newRunBtn = newRunGO.AddComponent<Button>();
            newRunBtn.onClick.AddListener(() =>
            {
                if (GameFlowController.Instance != null)
                    GameFlowController.Instance.RestartRun();
            });

            var newRunLabel = MakeRT("Label", newRunGO.transform);
            var newRunLabelRT = newRunLabel.GetComponent<RectTransform>();
            newRunLabelRT.anchorMin = Vector2.zero;
            newRunLabelRT.anchorMax = Vector2.one;
            newRunLabelRT.offsetMin = Vector2.zero;
            newRunLabelRT.offsetMax = Vector2.zero;
            var newRunTmp = newRunLabel.AddComponent<TextMeshProUGUI>();
            newRunTmp.text      = LocalizationManager.Get("map.new_run");
            newRunTmp.fontSize  = 28;
            newRunTmp.alignment = TextAlignmentOptions.Center;
            newRunTmp.color     = Color.white;

            // ── 맵 스크롤 영역 (HP 바 아래) ──────────────────────────────
            var scrollGO = MakeRT("MapScroll", safeRoot);
            var scrollRT = scrollGO.GetComponent<RectTransform>();
            scrollRT.anchorMin = new Vector2(0f, 0f);
            scrollRT.anchorMax = new Vector2(1f, 0.93f);
            scrollRT.offsetMin = Vector2.zero;
            scrollRT.offsetMax = Vector2.zero;
            SetImg(scrollGO, new Color(0.08f, 0.08f, 0.12f, 1f));
            _scrollRect = scrollGO.AddComponent<ScrollRect>();
            _scrollRect.horizontal        = false;
            _scrollRect.scrollSensitivity = 30f;

            var viewportGO = MakeRT("Viewport", scrollGO.transform);
            FillParent(viewportGO);
            SetImg(viewportGO, Color.clear);
            viewportGO.GetComponent<Image>().material = null;
            viewportGO.AddComponent<RectMask2D>();
            _scrollRect.viewport = viewportGO.GetComponent<RectTransform>();

            var contentGO = MakeRT("MapContent", viewportGO.transform);
            var contentRT = contentGO.GetComponent<RectTransform>();
            contentRT.anchorMin        = new Vector2(0.5f, 0f);
            contentRT.anchorMax        = new Vector2(0.5f, 0f);
            contentRT.pivot            = new Vector2(0.5f, 0f);
            contentRT.anchoredPosition = Vector2.zero;
            contentRT.sizeDelta        = new Vector2(800f, 2000f);
            _mapContent = contentRT;
            _scrollRect.content = contentRT;
        }

        private void OnDestroy()
        {
            if (_mapContent != null)
                Destroy(_mapContent.root.gameObject);
        }

        // ── 맵 생성 ───────────────────────────────────────────────────────

        private void BuildMap(ActMap map)
        {
            foreach (Transform child in _mapContent)
                Destroy(child.gameObject);
            _allNodeUIs.Clear();

            // 시드 기반 x 지터 생성 — 열이 1개인 행(보스·휴식)은 흔들림 없음
            _xJitter.Clear();
            var rng = new System.Random(RunManager.Seed ^ 0x1234_ABCD);
            for (int row = 0; row < ActMap.TOTAL_ROWS; row++)
            {
                var rowNodes = map.Nodes[row];
                for (int col = 0; col < rowNodes.Length; col++)
                {
                    float jitter = rowNodes.Length <= 1
                        ? 0f
                        : (float)(rng.NextDouble() * 2.0 - 1.0) * _jitterAmount;
                    _xJitter[(row, col)] = jitter;
                }
            }

            // 시작 노드 (row 0 아래에 한 행 간격, 데이터 없는 순수 시각 요소)
            // NodePos의 y는 _rowHeight 만큼 올려져 있으므로 startPos는 그냥 0.5 * _rowHeight
            Vector2 startPos = new Vector2(0f, _rowHeight * 0.5f);
            CreateStartNode(startPos);

            // row 0 노드들과 시작 노드 연결선
            var row0 = map.Nodes[0];
            for (int col = 0; col < row0.Length; col++)
                DrawLine(startPos, NodePos(0, col, row0.Length));

            // 노드
            for (int row = 0; row < ActMap.TOTAL_ROWS; row++)
            {
                var rowNodes = map.Nodes[row];
                for (int col = 0; col < rowNodes.Length; col++)
                {
                    var ui = CreateNodeUI(rowNodes[col]);
                    var rt = ui.GetComponent<RectTransform>();
                    rt.anchorMin        = new Vector2(0.5f, 0f);
                    rt.anchorMax        = new Vector2(0.5f, 0f);
                    rt.pivot            = new Vector2(0.5f, 0.5f);
                    rt.anchoredPosition = NodePos(row, col, rowNodes.Length);
                    _allNodeUIs.Add(ui);
                }
            }

            // 연결선 (노드보다 먼저 그려지도록 SetAsFirstSibling)
            for (int row = 0; row < ActMap.TOTAL_ROWS - 1; row++)
            {
                var from = map.Nodes[row];
                var to   = map.Nodes[row + 1];
                for (int col = 0; col < from.Length; col++)
                    foreach (int nc in from[col].NextCols)
                        DrawLine(NodePos(row, col, from.Length),
                                 NodePos(row + 1, Mathf.Clamp(nc, 0, to.Length - 1), to.Length));
            }

            _mapContent.sizeDelta = new Vector2(800f, (ActMap.TOTAL_ROWS + 2) * _rowHeight);
            StartCoroutine(ScrollNextFrame());
        }

        // ── 시작 노드 (시각 전용) ─────────────────────────────────────────

        private void CreateStartNode(Vector2 pos)
        {
            var go = MakeRT("Node_Start", _mapContent);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin        = new Vector2(0.5f, 0f);
            rt.anchorMax        = new Vector2(0.5f, 0f);
            rt.pivot            = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta        = _nodeSize * 0.8f;
            SetImg(go, new Color(1f, 0.85f, 0.2f)); // 금색 별 느낌
        }

        // ── 노드 생성 ─────────────────────────────────────────────────────

        private MapNodeUI CreateNodeUI(MapNode node)
        {
            var go = MakeRT($"Node_{node.Row}_{node.Col}", _mapContent);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = _nodeSize;

            var bg  = go.AddComponent<Image>();
            SetImg(go, Color.white);
            bg.raycastTarget = true;

            var btn    = go.AddComponent<Button>();
            btn.targetGraphic = bg;
            var colors = btn.colors;
            colors.disabledColor = Color.white; // interactable=false여도 색상 변경 없음
            btn.colors = colors;

            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 1f, 1f, 0.82f);
            outline.effectDistance = new Vector2(3f, -3f);

            var label = MakeRT("TypeLabel", go.transform);
            FillParent(label);
            var labelText = label.AddComponent<TextMeshProUGUI>();
            labelText.fontSize = 34;
            labelText.fontStyle = FontStyles.Bold;
            labelText.alignment = TextAlignmentOptions.Center;
            labelText.color = Color.white;
            labelText.outlineWidth = 0.18f;
            labelText.outlineColor = new Color32(0, 0, 0, 220);
            labelText.raycastTarget = false;
            labelText.textWrappingMode = TextWrappingModes.NoWrap;
            labelText.overflowMode = TextOverflowModes.Ellipsis;

            var marker = MakeRT("Marker", go.transform);
            var mRT    = marker.GetComponent<RectTransform>();
            mRT.anchorMin        = new Vector2(0.5f, 1f);
            mRT.anchorMax        = new Vector2(0.5f, 1f);
            mRT.pivot            = new Vector2(0.5f, 0f);
            mRT.sizeDelta        = new Vector2(16f, 16f);
            mRT.anchoredPosition = new Vector2(0f, 6f);
            SetImg(marker, Color.yellow);
            marker.GetComponent<Image>().raycastTarget = false;
            marker.SetActive(false);

            var nodeUI = go.AddComponent<MapNodeUI>();
            nodeUI.Init(node, _nodeConfig, btn, bg, marker, labelText, outline);
            return nodeUI;
        }

        // ── 연결선 생성 ───────────────────────────────────────────────────

        private void DrawLine(Vector2 from, Vector2 to)
        {
            var go = MakeRT("Line", _mapContent);
            go.transform.SetAsFirstSibling();

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot     = new Vector2(0f, 0.5f);

            Vector2 dir = to - from;
            rt.anchoredPosition = from;
            rt.sizeDelta        = new Vector2(dir.magnitude, _lineWidth);
            rt.localRotation    = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);

            SetImg(go, new Color(0.55f, 0.55f, 0.55f, 0.7f));
        }

        // ── 유틸 ─────────────────────────────────────────────────────────

        private static GameObject MakeRT(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.layer = 5;
            go.AddComponent<RectTransform>();
            return go;
        }

        private static void FillParent(GameObject go)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private void SetImg(GameObject go, Color color)
        {
            var img = go.GetComponent<Image>();
            if (img == null)
                img = go.AddComponent<Image>();
            img.sprite   = WhiteSprite;
            img.material = _uiMaterial != null && _uiMaterial.HasProperty("_Stencil")
                ? _uiMaterial
                : null;
            img.color    = color;
        }

        private static Sprite _whiteSprite;
        private static Sprite WhiteSprite
        {
            get
            {
                if (_whiteSprite != null) return _whiteSprite;
                var tex    = new Texture2D(4, 4) { filterMode = FilterMode.Point };
                var pixels = new Color32[16];
                for (int i = 0; i < pixels.Length; i++)
                    pixels[i] = Color.white;
                tex.SetPixels32(pixels);
                tex.Apply();
                _whiteSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), Vector2.one * 0.5f, 4f);
                return _whiteSprite;
            }
        }

        private Vector2 NodePos(int row, int col, int colCount)
        {
            float baseX = (col - (colCount - 1) * 0.5f) * _colSpacing;
            _xJitter.TryGetValue((row, col), out float jitter);
            // +_rowHeight: 시작 노드 공간 확보 (row 0이 startPos 바로 위에 위치)
            float y = _rowHeight + row * _rowHeight + _rowHeight * 0.5f;
            return new Vector2(baseX + jitter, y);
        }

        private System.Collections.IEnumerator ScrollNextFrame()
        {
            yield return null;
            if (_scrollRect == null) yield break;
            int   row        = RunManager.CurrentNode?.Row ?? 0;
            float contentH   = _mapContent.rect.height;
            float viewH      = _scrollRect.viewport.rect.height;
            float normalized = Mathf.Clamp01((row * _rowHeight) / Mathf.Max(1f, contentH - viewH));
            _scrollRect.verticalNormalizedPosition = normalized;
        }

        private void OnNodeSelected(NodeSelectedEvent _)   => RefreshAllNodes();
        private void OnNodeCompleted(NodeCompletedEvent _)  => RefreshAllNodes();
        private void OnHpChanged(RunHpChangedEvent _)       => RefreshHpText();

        private void RefreshHpText()
        {
            if (_hpText == null) return;
            _hpText.text = LocalizationManager.Get("map.hp", RunManager.CurrentHp, RunManager.MaxHp);
        }

        private void RefreshHapticsText()
        {
            if (_hapticsText == null) return;
            _hapticsText.text = LocalizationManager.Get(GameplaySettings.HapticsEnabled
                ? "map.haptics_on"
                : "map.haptics_off");
        }

        private void RefreshAllNodes()
        {
            foreach (var ui in _allNodeUIs) ui.Refresh();
        }
    }
}
