using System.Collections;
using Match3.Combat;
using Match3.Core;
using Match3.Roguelike;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Match3.UI
{
    [DefaultExecutionOrder(-85)]
    public sealed class FirstCombatGuideUI : MonoBehaviour
    {
        private const string CompletedKey = "tutorial.first_combat.completed";

        private static FirstCombatGuideUI _instance;

        private Canvas _canvas;
        private CanvasGroup _canvasGroup;
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _bodyText;
        private TextMeshProUGUI _stepText;
        private TutorialStep _step = TutorialStep.Hidden;
        private Coroutine _hideRoutine;
        private bool _active;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (_instance != null) return;
            var go = new GameObject("FirstCombatGuideUI");
            DontDestroyOnLoad(go);
            go.AddComponent<FirstCombatGuideUI>();
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);
            BuildCanvas();
            Hide();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<CombatStartedEvent>(OnCombatStarted);
            EventBus.Subscribe<GemMatchedEvent>(OnGemMatched);
            EventBus.Subscribe<SkillUsedEvent>(OnSkillUsed);
            EventBus.Subscribe<TurnEndedEvent>(OnTurnEnded);
            EventBus.Subscribe<RunEndEvent>(OnRunEnd);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<CombatStartedEvent>(OnCombatStarted);
            EventBus.Unsubscribe<GemMatchedEvent>(OnGemMatched);
            EventBus.Unsubscribe<SkillUsedEvent>(OnSkillUsed);
            EventBus.Unsubscribe<TurnEndedEvent>(OnTurnEnded);
            EventBus.Unsubscribe<RunEndEvent>(OnRunEnd);
        }

        private void OnDestroy()
        {
            if (_instance == this)
                _instance = null;
        }

        private void OnCombatStarted(CombatStartedEvent _)
        {
            if (PlayerPrefs.GetInt(CompletedKey, 0) == 1 || RunManager.CurrentAct != 0)
                return;

            _active = true;
            ShowStep(TutorialStep.Match);
        }

        private void OnGemMatched(GemMatchedEvent _)
        {
            if (_active && _step == TutorialStep.Match)
                ShowStep(TutorialStep.Skill);
        }

        private void OnSkillUsed(SkillUsedEvent _)
        {
            if (_active && _step <= TutorialStep.Skill)
                ShowStep(TutorialStep.Intent);
        }

        private void OnTurnEnded(TurnEndedEvent _)
        {
            if (_active && _step <= TutorialStep.Intent)
                ShowStep(TutorialStep.Reward);
        }

        private void OnRunEnd(RunEndEvent evt)
        {
            if (!_active) return;
            if (evt.IsVictory)
            {
                PlayerPrefs.SetInt(CompletedKey, 1);
                PlayerPrefs.Save();
                ShowStep(TutorialStep.Reward);
                if (_hideRoutine != null) StopCoroutine(_hideRoutine);
                _hideRoutine = StartCoroutine(HideAfterDelay(4f));
                return;
            }

            Hide();
        }

        private void ShowStep(TutorialStep step)
        {
            _step = step;
            _canvas.gameObject.SetActive(true);
            _canvasGroup.alpha = 1f;
            _titleText.text = LocalizationManager.Get("tutorial.first.title");
            _bodyText.text = LocalizationManager.Get(BodyKey(step));
            _stepText.text = LocalizationManager.Get("tutorial.first.step", (int)step);
        }

        private void Hide()
        {
            _step = TutorialStep.Hidden;
            _active = false;
            if (_hideRoutine != null)
            {
                StopCoroutine(_hideRoutine);
                _hideRoutine = null;
            }
            if (_canvas != null) _canvas.gameObject.SetActive(false);
        }

        private IEnumerator HideAfterDelay(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            _hideRoutine = null;
            Hide();
        }

        private void BuildCanvas()
        {
            var canvasGO = new GameObject("FirstCombatGuideCanvas");
            canvasGO.transform.SetParent(transform, false);
            _canvas = canvasGO.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 28;
            canvasGO.AddComponent<GraphicRaycaster>();

            var scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;

            _canvasGroup = canvasGO.AddComponent<CanvasGroup>();
            _canvasGroup.blocksRaycasts = true;
            var safeRoot = SafeAreaFitter.CreateRoot("SafeArea", canvasGO.transform);

            var panel = new GameObject("Panel");
            panel.transform.SetParent(safeRoot, false);
            var panelRt = panel.AddComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(0.06f, 0.62f);
            panelRt.anchorMax = new Vector2(0.94f, 0.91f);
            panelRt.offsetMin = panelRt.offsetMax = Vector2.zero;
            var image = panel.AddComponent<Image>();
            image.color = new Color(0.06f, 0.08f, 0.12f, 0.92f);
            image.raycastTarget = false;
            var outline = panel.AddComponent<Outline>();
            outline.effectColor = new Color(0.45f, 0.72f, 1f, 0.75f);
            outline.effectDistance = new Vector2(2f, -2f);

            _titleText = MakeText(panel.transform, "Title", 38, FontStyles.Bold,
                                  new Vector2(0.05f, 0.69f), new Vector2(0.72f, 0.91f),
                                  TextAlignmentOptions.Left);
            _bodyText = MakeText(panel.transform, "Body", 32, FontStyles.Bold,
                                 new Vector2(0.05f, 0.22f), new Vector2(0.90f, 0.66f),
                                 TextAlignmentOptions.Left);
            _stepText = MakeText(panel.transform, "Step", 28, FontStyles.Bold,
                                 new Vector2(0.05f, 0.05f), new Vector2(0.42f, 0.18f),
                                 TextAlignmentOptions.Right);
            MakeCloseButton(panel.transform);
        }

        private void MakeCloseButton(Transform parent)
        {
            var go = new GameObject("CloseButton");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.84f, 0.68f);
            rt.anchorMax = new Vector2(0.96f, 0.92f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;

            var image = go.AddComponent<Image>();
            image.color = new Color(0.24f, 0.34f, 0.48f, 0.98f);
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0.85f, 0.93f, 1f, 0.9f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            var button = go.AddComponent<Button>();
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 1f, 1f, 1f);
            colors.pressedColor = new Color(0.78f, 0.88f, 1f, 1f);
            colors.colorMultiplier = 1f;
            button.colors = colors;
            button.onClick.AddListener(Hide);

            var text = MakeText(go.transform, "Label", 24, FontStyles.Bold,
                                Vector2.zero, Vector2.one, TextAlignmentOptions.Center);
            text.text = LocalizationManager.Get("tutorial.first.close");
            text.enableAutoSizing = true;
            text.fontSizeMin = 16f;
            text.fontSizeMax = 24f;
            text.textWrappingMode = TextWrappingModes.NoWrap;
        }

        private static TextMeshProUGUI MakeText(Transform parent, string name, int fontSize, FontStyles style,
                                                Vector2 anchorMin, Vector2 anchorMax, TextAlignmentOptions alignment)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var text = go.AddComponent<TextMeshProUGUI>();
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.enableAutoSizing = true;
            text.fontSizeMin = Mathf.Max(14f, fontSize * 0.68f);
            text.fontSizeMax = fontSize;
            text.alignment = alignment;
            text.color = Color.white;
            text.margin = new Vector4(6f, 4f, 6f, 4f);
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Ellipsis;
            TextMeshProStyleUtility.DisableOutline(text);
            return text;
        }

        private static string BodyKey(TutorialStep step) => step switch
        {
            TutorialStep.Match  => "tutorial.first.match",
            TutorialStep.Skill  => "tutorial.first.skill",
            TutorialStep.Intent => "tutorial.first.intent",
            TutorialStep.Reward => "tutorial.first.reward",
            _                   => "tutorial.first.match",
        };

        private enum TutorialStep
        {
            Hidden = 0,
            Match = 1,
            Skill = 2,
            Intent = 3,
            Reward = 4
        }
    }
}
