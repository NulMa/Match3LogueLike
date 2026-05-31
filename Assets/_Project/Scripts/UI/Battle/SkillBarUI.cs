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

        private void Awake()
        {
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
                float targetX = -_currentIndex * _cardWidth;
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
    }
}
