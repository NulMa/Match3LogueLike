using System.Collections;
using System.Collections.Generic;
using Match3.Combat;
using Match3.Core;
using Match3.Data;
using Match3.Roguelike;
using TMPro;
using L = Match3.Core.LocalizationManager;
using UnityEngine;
using UnityEngine.UI;

namespace Match3.UI
{
    // ?꾪닾 ?밸━ ??蹂댁긽:
    //   - 湲곗〈 ?ㅽ궗 ?좏깮 ??紐⑤뵒?뚯씠??3??(媛뺥솕)
    //   - ?좉툑 ?댁젣 媛?ν븳 ?ㅽ궗 ?좏깮 ??利됱떆 ?닿툑 (?깆뿉 異붽?)
    public class ModifierRewardUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text           _titleText;
        [SerializeField] private Transform          _cardRoot;
        [SerializeField] private Transform          _skillRoot;
        [SerializeField] private ModifierLibrary    _library;
        [SerializeField] private ModifierDropConfig _dropConfig;
        [SerializeField] private SkillData[]        _unlockableSkills; // Inspector?먯꽌 ?좉툑 ?댁젣 ?꾨낫 ?깅줉

        private CanvasGroup         _canvasGroup;
        private List<SkillInstance> _skills;
        private SkillData[]         _injectedUnlockableSkills;
        private SkillInstance       _pendingSkill;
        private Coroutine           _pendingShowSkillChoice;
        private bool                _isInputBlocking;

        private const string INPUT_BLOCK_SOURCE = "ModifierReward";

        private void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup == null) _canvasGroup = gameObject.AddComponent<CanvasGroup>();
            TextMeshProStyleUtility.ApplyDefaultFontToChildren(transform);
            Hide();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<RunEndEvent>(OnRunEnd);
            EventBus.Subscribe<SkillsReadyEvent>(OnSkillsReady);
            EventBus.Subscribe<ModifierRewardCandidatesEvent>(OnRewardCandidates);
        }

        private void OnDisable()
        {
            if (_pendingShowSkillChoice != null)
            {
                StopCoroutine(_pendingShowSkillChoice);
                _pendingShowSkillChoice = null;
            }

            EventBus.Unsubscribe<RunEndEvent>(OnRunEnd);
            EventBus.Unsubscribe<SkillsReadyEvent>(OnSkillsReady);
            EventBus.Unsubscribe<ModifierRewardCandidatesEvent>(OnRewardCandidates);
        }

        private void OnSkillsReady(SkillsReadyEvent evt) => _skills = evt.Skills;
        private void OnRewardCandidates(ModifierRewardCandidatesEvent evt) =>
            _injectedUnlockableSkills = evt.UnlockableSkills;

        private void OnRunEnd(RunEndEvent evt)
        {
            if (!evt.IsVictory) return;
            if (_pendingShowSkillChoice != null)
                StopCoroutine(_pendingShowSkillChoice);
            _pendingShowSkillChoice = StartCoroutine(ShowSkillChoiceAfterRunEndDispatch());
        }

        private IEnumerator ShowSkillChoiceAfterRunEndDispatch()
        {
            yield return null;
            _pendingShowSkillChoice = null;
            ShowSkillChoice();
        }

        // ?? Step 1: skill selection ??????????????????????????????????????

        private void ShowSkillChoice()
        {
            ClearChildren(_skillRoot);
            bool hasChoices = CreateUpgradeChoiceButtons();

            // Existing skills ??upgrade
            hasChoices = CreateUnlockChoiceButtons() || hasChoices;

            // Unlockable skills not yet in deck ??unlock
            if (!hasChoices)
            {
                EventBus.Emit(new ModifierSelectedEvent());
                Hide();
                return;
            }

            _cardRoot.gameObject.SetActive(false);
            _skillRoot.gameObject.SetActive(true);
            _titleText.text = L.Get("modifier_reward.choose_skill");
            Show();
        }

        // ?? Step 2a: modifier selection (upgrade path) ???????????????????

        private bool CreateUpgradeChoiceButtons()
        {
            bool hasChoices = false;
            if (_skills == null) return false;

            foreach (var skill in _skills)
            {
                if (skill?.Base == null) continue;

                var captured = skill;
                hasChoices = true;
                CreateButton(_skillRoot, L.Get("modifier_reward.upgrade_skill", skill.Base.SkillName), () => OnSkillPicked(captured));
            }

            return hasChoices;
        }

        private bool CreateUnlockChoiceButtons()
        {
            bool hasChoices = false;
            var candidates = ConsumeUnlockCandidates();
            if (candidates == null) return false;

            var blocked = BuildBlockedUnlockChoiceSet();
            var shown = new HashSet<SkillData>();

            foreach (var data in candidates)
            {
                if (data == null) continue;
                if (blocked.Contains(data)) continue;
                if (!shown.Add(data)) continue;

                var captured = data;
                hasChoices = true;
                CreateButton(_skillRoot, L.Get("modifier_reward.unlock_skill", data.SkillName), () => OnSkillUnlockPicked(captured));
            }

            return hasChoices;
        }

        private SkillData[] ConsumeUnlockCandidates()
        {
            var candidates = _injectedUnlockableSkills != null ? _injectedUnlockableSkills : _unlockableSkills;
            _injectedUnlockableSkills = null;
            return candidates;
        }

        private HashSet<SkillData> BuildBlockedUnlockChoiceSet()
        {
            var blocked = new HashSet<SkillData>();

            foreach (var skill in RunState.UnlockedSkills)
                if (skill != null)
                    blocked.Add(skill);

            if (_skills == null) return blocked;

            foreach (var skill in _skills)
            {
                var data = skill != null ? skill.Base : null;
                if (data != null)
                    blocked.Add(data);
            }

            return blocked;
        }

        // Modifier selection (upgrade path).
        private void OnSkillPicked(SkillInstance skill)
        {
            _pendingSkill = skill;

            var choices = ItemDropSystem.PickModifiers(skill.Base, _library, _dropConfig, ResolveModifierChoiceCount());
            if (choices.Count == 0) { Finish(skill, null); return; }
            ClearChildren(_cardRoot);
            foreach (var mod in choices)
            {
                var captured = mod;
                string label = mod.Rarity == ModifierRarity.Rare
                    ? L.Get("modifier_reward.rare_label", mod.Description)
                    : mod.Description;
                CreateButton(_cardRoot, label, () => OnModifierPicked(captured));
            }
            _skillRoot.gameObject.SetActive(false);
            _cardRoot.gameObject.SetActive(true);
            _titleText.text = L.Get("modifier_reward.upgrade_skill", skill.Base.SkillName);
        }

        private void OnModifierPicked(SkillModifierData mod) => Finish(_pendingSkill, mod);

        private int ResolveModifierChoiceCount() =>
            Mathf.Max(0, _dropConfig != null ? _dropConfig.ModifierChoiceCount : 3);

        // ?? Step 2b: skill unlock path ???????????????????????????????????

        private void OnSkillUnlockPicked(SkillData data)
        {
            RunState.UnlockSkill(data);
            EventBus.Emit(new ModifierSelectedEvent());
            Hide();
        }

        private void Finish(SkillInstance skill, SkillModifierData mod)
        {
            if (mod != null)
            {
                skill.AddModifier(mod);
                RunState.AddModifier(skill.Base, mod);
            }
            EventBus.Emit(new ModifierSelectedEvent());
            Hide();
        }

        // ?? ?좏떥 ?????????????????????????????????????????????????????????

        private void CreateButton(Transform parent, string label, System.Action onClick)
        {
            var go  = new GameObject("RewardChoiceButton");
            go.transform.SetParent(parent, false);
            var rt  = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0, 128);

            var layout = go.AddComponent<LayoutElement>();
            layout.minHeight       = 112f;
            layout.preferredHeight = 128f;
            layout.flexibleWidth   = 1f;

            var img = go.AddComponent<Image>();
            img.color = new Color(0.13f, 0.14f, 0.22f, 1f);

            var outline = go.AddComponent<Outline>();
            outline.effectColor    = new Color(0.55f, 0.62f, 0.9f, 0.85f);
            outline.effectDistance = new Vector2(2f, -2f);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor      = new Color(0.13f, 0.14f, 0.22f, 1f);
            colors.highlightedColor = new Color(0.2f, 0.24f, 0.36f, 1f);
            colors.selectedColor    = colors.highlightedColor;
            colors.pressedColor     = new Color(0.32f, 0.34f, 0.44f, 1f);
            colors.colorMultiplier  = 1f;
            btn.colors = colors;
            btn.onClick.AddListener(() => onClick());

            var txtGo = new GameObject("Label");
            txtGo.transform.SetParent(go.transform, false);
            var txtRt = txtGo.AddComponent<RectTransform>();
            txtRt.anchorMin        = new Vector2(0.06f, 0.12f);
            txtRt.anchorMax        = new Vector2(0.94f, 0.88f);
            txtRt.sizeDelta        = Vector2.zero;
            txtRt.anchoredPosition = Vector2.zero;
            var txt = txtGo.AddComponent<TextMeshProUGUI>();
            txt.text               = label;
            txt.alignment          = TextAlignmentOptions.Left;
            txt.fontSize           = 26;
            txt.color              = Color.white;
            txt.textWrappingMode = TextWrappingModes.Normal;
            txt.overflowMode     = TextOverflowModes.Truncate;
            txt.raycastTarget     = false;
            TextMeshProStyleUtility.ApplyDefaultFont(txt, true);
        }

        private static void ClearChildren(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
                Object.Destroy(t.GetChild(i).gameObject);
        }

        private void Show()
        {
            CanvasGroupVisibility.SetVisible(_canvasGroup, true, true);
            SetGameplayInputBlocked(true);
        }

        private void Hide()
        {
            CanvasGroupVisibility.SetVisible(_canvasGroup, false, false);
            SetGameplayInputBlocked(false);
        }

        private void OnDestroy()
        {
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
    }
}
