using System.Collections.Generic;
using Match3.Combat;
using Match3.Core;
using Match3.Data;
using TMPro;
using L = Match3.Core.LocalizationManager;
using UnityEngine;
using UnityEngine.UI;

namespace Match3.UI
{
    // 전투 승리 후 보상:
    //   - 기존 스킬 선택 → 모디파이어 3택 (강화)
    //   - 잠금 해제 가능한 스킬 선택 → 즉시 해금 (덱에 추가)
    public class ModifierRewardUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text           _titleText;
        [SerializeField] private Transform          _cardRoot;
        [SerializeField] private Transform          _skillRoot;
        [SerializeField] private ModifierLibrary    _library;
        [SerializeField] private ModifierDropConfig _dropConfig;
        [SerializeField] private SkillData[]        _unlockableSkills; // Inspector에서 잠금 해제 후보 등록

        private CanvasGroup         _canvasGroup;
        private List<SkillInstance> _skills;
        private SkillInstance       _pendingSkill;

        private void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup == null) _canvasGroup = gameObject.AddComponent<CanvasGroup>();
            Hide();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<RunEndEvent>(OnRunEnd);
            EventBus.Subscribe<SkillsReadyEvent>(OnSkillsReady);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<RunEndEvent>(OnRunEnd);
            EventBus.Unsubscribe<SkillsReadyEvent>(OnSkillsReady);
        }

        private void OnSkillsReady(SkillsReadyEvent evt) => _skills = evt.Skills;

        private void OnRunEnd(RunEndEvent evt)
        {
            if (!evt.IsVictory) return;
            ShowSkillChoice();
        }

        // ── Step 1: skill selection ──────────────────────────────────────

        private void ShowSkillChoice()
        {
            ClearChildren(_skillRoot);

            // Existing skills → upgrade
            foreach (var skill in _skills)
            {
                var captured = skill;
                CreateButton(_skillRoot, $"[Upgrade] {skill.Base.SkillName}", () => OnSkillPicked(captured));
            }

            // Unlockable skills not yet in deck → unlock
            if (_unlockableSkills != null)
            {
                foreach (var data in _unlockableSkills)
                {
                    if (data == null || RunState.IsUnlocked(data)) continue;
                    // also skip if already a starting skill
                    bool alreadyOwned = false;
                    foreach (var s in _skills)
                        if (s.Base == data) { alreadyOwned = true; break; }
                    if (alreadyOwned) continue;

                    var captured = data;
                    CreateButton(_skillRoot, L.Get("modifier_reward.unlock_skill", data.SkillName), () => OnSkillUnlockPicked(captured));
                }
            }

            _cardRoot.gameObject.SetActive(false);
            _skillRoot.gameObject.SetActive(true);
            _titleText.text = L.Get("modifier_reward.choose_skill");
            Show();
        }

        // ── Step 2a: modifier selection (upgrade path) ───────────────────

        private void OnSkillPicked(SkillInstance skill)
        {
            _pendingSkill = skill;

            var pool = BuildPool(ToFlags(skill.Base.Category));
            if (pool.Count == 0) { Finish(skill, null); return; }

            var choices = PickWeighted(pool, 3);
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

        // ── Step 2b: skill unlock path ───────────────────────────────────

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

        // ── 풀 구성 ───────────────────────────────────────────────────────

        private List<SkillModifierData> BuildPool(SkillCategoryFlags category)
        {
            var result = new List<SkillModifierData>();
            if (_library == null) return result;
            foreach (var mod in _library.AllModifiers)
                if (mod != null && (mod.ApplicableTo & category) != 0)
                    result.Add(mod);
            return result;
        }

        // ── 가중치 픽 ─────────────────────────────────────────────────────

        private List<SkillModifierData> PickWeighted(List<SkillModifierData> pool, int count)
        {
            var remaining = new List<SkillModifierData>(pool);
            var result    = new List<SkillModifierData>();
            int take      = Mathf.Min(count, remaining.Count);
            for (int i = 0; i < take; i++)
            {
                var picked = WeightedPickOne(remaining);
                result.Add(picked);
                remaining.Remove(picked);
            }
            return result;
        }

        private SkillModifierData WeightedPickOne(List<SkillModifierData> pool)
        {
            float total = 0f;
            var weights = new float[pool.Count];
            for (int i = 0; i < pool.Count; i++)
            {
                weights[i] = BaseWeight(pool[i].Rarity) + TagBonus(pool[i]);
                total += weights[i];
            }

            float roll = Random.Range(0f, total);
            float acc  = 0f;
            for (int i = 0; i < pool.Count; i++)
            {
                acc += weights[i];
                if (roll <= acc) return pool[i];
            }
            return pool[pool.Count - 1];
        }

        private float BaseWeight(ModifierRarity rarity) => rarity switch
        {
            ModifierRarity.Rare => _dropConfig != null ? _dropConfig.RareWeight   : 10f,
            _                   => _dropConfig != null ? _dropConfig.CommonWeight  : 90f,
        };

        // 보유한 모든 스킬의 모디파이어 중 같은 BuildTag 수만큼 소폭 증가
        // None 태그는 시너지 가중치 미적용
        private float TagBonus(SkillModifierData mod)
        {
            if (_dropConfig == null || _skills == null || mod.Tag == BuildTag.None) return 0f;
            int matchCount = 0;
            foreach (var skill in _skills)
                foreach (var owned in skill.Modifiers)
                    if (owned != null && owned.Tag == mod.Tag)
                        matchCount++;
            return matchCount * _dropConfig.TagBonusPerStack;
        }

        // ── 유틸 ─────────────────────────────────────────────────────────

        private static SkillCategoryFlags ToFlags(SkillCategory cat) => cat switch
        {
            SkillCategory.Attack  => SkillCategoryFlags.Attack,
            SkillCategory.Defense => SkillCategoryFlags.Defense,
            SkillCategory.Heal    => SkillCategoryFlags.Heal,
            SkillCategory.Debuff  => SkillCategoryFlags.Debuff,
            SkillCategory.Buff    => SkillCategoryFlags.Buff,
            _                     => SkillCategoryFlags.None,
        };

        private void CreateButton(Transform parent, string label, System.Action onClick)
        {
            var go  = new GameObject(label);
            go.transform.SetParent(parent, false);
            var rt  = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0, 100);
            var img = go.AddComponent<Image>();
            img.color = new Color(0.15f, 0.15f, 0.25f, 1f);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick());

            var txtGo = new GameObject("Label");
            txtGo.transform.SetParent(go.transform, false);
            var txtRt = txtGo.AddComponent<RectTransform>();
            txtRt.anchorMin        = Vector2.zero;
            txtRt.anchorMax        = Vector2.one;
            txtRt.sizeDelta        = new Vector2(-20, 0);
            txtRt.anchoredPosition = Vector2.zero;
            var txt = txtGo.AddComponent<TextMeshProUGUI>();
            txt.text      = label;
            txt.alignment = TextAlignmentOptions.Center;
            txt.fontSize  = 30;
            txt.color     = Color.white;
        }

        private static void ClearChildren(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
                Object.Destroy(t.GetChild(i).gameObject);
        }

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
