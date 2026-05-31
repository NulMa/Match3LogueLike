using System.Collections.Generic;
using Match3.Combat;
using Match3.Core;
using Match3.Data;
using UnityEngine;
using UnityEngine.UI;

namespace Match3.UI
{
    // 전체 스킬 가로 스크롤 바. CombatManager가 SetSkills()로 초기화.
    public class SkillBarUI : MonoBehaviour
    {
        [SerializeField] private SkillSlotUI    _slotPrefab;
        [SerializeField] private Transform      _slotRoot;      // Content (HorizontalLayoutGroup)
        [SerializeField] private ScrollRect     _scrollRect;
        [SerializeField] private Button         _leftButton;
        [SerializeField] private Button         _rightButton;
        [SerializeField] private SkillInfoPopupUI _infoPopup;
        [SerializeField] private float          _cardWidth = 200f;

        private SkillExecutor                       _executor;
        private List<SkillInstance>                 _skills;
        private List<SkillSlotUI>                   _slots = new();
        private int                                 _currentIndex;
        private IReadOnlyDictionary<GemColor, int>  _resources;
        private const float MinCardWidth = 220f;
        private const float CardHeight = 156f;
        private const float CardSpacing = 14f;
        private const float TouchTargetSize = 52f;

        private void Awake()
        {
            ConfigureLayout();
            if (_leftButton != null) _leftButton.onClick.AddListener(() => ScrollTo(_currentIndex - 1));
            if (_rightButton != null) _rightButton.onClick.AddListener(() => ScrollTo(_currentIndex + 1));
        }

        private void OnEnable()
        {
            EventBus.Subscribe<ResourceChangedEvent>(OnResourceChanged);
            EventBus.Subscribe<SkillsReadyEvent>(OnSkillsReady);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<ResourceChangedEvent>(OnResourceChanged);
            EventBus.Unsubscribe<SkillsReadyEvent>(OnSkillsReady);
        }

        private void OnSkillsReady(SkillsReadyEvent evt) => SetSkills(evt.Skills, evt.Executor);

        public void SetSkills(List<SkillInstance> skills, SkillExecutor executor)
        {
            _skills   = skills ?? new List<SkillInstance>();
            _executor = executor;

            ClearSlots();

            foreach (var skill in _skills)
            {
                var slot = Instantiate(_slotPrefab, _slotRoot);
                ConfigureSlot(slot);
                slot.Initialize(skill, OnSlotClicked, _infoPopup, GetRelicCostDelta);
                _slots.Add(slot);
            }

            _currentIndex = 0;
            Canvas.ForceUpdateCanvases();
            if (_scrollRect != null)
                _scrollRect.content.anchoredPosition = Vector2.zero;

            RefreshAllSlots();
            RefreshArrows();
        }

        private void OnSlotClicked(SkillInstance skill)
        {
            if (_executor != null)
                _executor.Execute(skill);
        }

        private void OnResourceChanged(ResourceChangedEvent evt)
        {
            _resources = evt.Resources;
            RefreshAllSlots();
        }

        private void RefreshAllSlots()
        {
            if (_skills == null || _executor == null) return;
            for (int i = 0; i < _slots.Count; i++)
                _slots[i].RefreshUsable(_executor.CanExecute(_skills[i]), _resources);
        }

        private void ScrollTo(int index)
        {
            int max = Mathf.Max(0, (_skills != null ? _skills.Count : 1) - 1);
            _currentIndex = Mathf.Clamp(index, 0, max);

            if (_scrollRect != null)
            {
                float targetX = -_currentIndex * (_cardWidth + CardSpacing);
                _scrollRect.content.anchoredPosition =
                    new Vector2(targetX, _scrollRect.content.anchoredPosition.y);
            }

            RefreshArrows();
        }

        private void RefreshArrows()
        {
            int count = _skills != null ? _skills.Count : 0;
            if (_leftButton)  _leftButton.interactable  = _currentIndex > 0;
            if (_rightButton) _rightButton.interactable = _currentIndex < count - 1;
        }

        private int GetRelicCostDelta()
        {
            return _executor != null ? _executor.PlayerRelicCostDelta : 0;
        }

        private void ClearSlots()
        {
            foreach (var s in _slots)
                Destroy(s.gameObject);
            _slots.Clear();
        }

        private void ConfigureLayout()
        {
            _cardWidth = Mathf.Max(_cardWidth, MinCardWidth);

            if (_scrollRect != null)
            {
                _scrollRect.horizontal = true;
                _scrollRect.vertical = false;
                _scrollRect.movementType = ScrollRect.MovementType.Elastic;
                _scrollRect.inertia = true;
            }

            if (_slotRoot != null)
            {
                var layout = _slotRoot.GetComponent<HorizontalLayoutGroup>();
                if (layout == null) layout = _slotRoot.gameObject.AddComponent<HorizontalLayoutGroup>();
                layout.spacing = CardSpacing;
                layout.childAlignment = TextAnchor.MiddleLeft;
                layout.childControlWidth = false;
                layout.childControlHeight = false;
                layout.childForceExpandWidth = false;
                layout.childForceExpandHeight = false;
            }

            ConfigureArrowButton(_leftButton);
            ConfigureArrowButton(_rightButton);
        }

        private void ConfigureSlot(SkillSlotUI slot)
        {
            if (slot == null) return;

            var rect = slot.GetComponent<RectTransform>();
            if (rect != null)
                rect.sizeDelta = new Vector2(_cardWidth, CardHeight);

            var layout = slot.GetComponent<LayoutElement>();
            if (layout == null) layout = slot.gameObject.AddComponent<LayoutElement>();
            layout.minWidth = _cardWidth;
            layout.preferredWidth = _cardWidth;
            layout.minHeight = CardHeight;
            layout.preferredHeight = CardHeight;
            layout.flexibleWidth = 0f;
            layout.flexibleHeight = 0f;
        }

        private static void ConfigureArrowButton(Button button)
        {
            if (button == null) return;

            var rect = button.GetComponent<RectTransform>();
            if (rect != null)
                rect.sizeDelta = new Vector2(
                    Mathf.Max(rect.sizeDelta.x, TouchTargetSize),
                    Mathf.Max(rect.sizeDelta.y, TouchTargetSize));

            var layout = button.GetComponent<LayoutElement>();
            if (layout == null) layout = button.gameObject.AddComponent<LayoutElement>();
            layout.minWidth = TouchTargetSize;
            layout.minHeight = TouchTargetSize;
            layout.preferredWidth = Mathf.Max(layout.preferredWidth, TouchTargetSize);
            layout.preferredHeight = Mathf.Max(layout.preferredHeight, TouchTargetSize);
        }
    }
}
