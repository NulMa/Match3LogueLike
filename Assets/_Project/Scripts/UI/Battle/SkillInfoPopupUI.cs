using Match3.Combat;
using TMPro;
using UnityEngine;

namespace Match3.UI
{
    // 스킬 홀드 시 표시되는 상세 정보 팝업. SkillSlotUI가 Show/Hide 호출.
    public class SkillInfoPopupUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _costText;
        [SerializeField] private TMP_Text _descText;
        [SerializeField] private TMP_Text _modifiersText;

        private CanvasGroup _canvasGroup;

        private void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup == null) _canvasGroup = gameObject.AddComponent<CanvasGroup>();
            Hide();
        }

        public void Show(SkillInstance skill)
        {
            var data    = skill.Base;
            var comp    = skill.Compute();

            if (_nameText      != null) _nameText.text      = data.SkillName;
            if (_costText      != null) _costText.text      = BuildCostString(skill);
            if (_descText      != null) _descText.text      = BuildStatsString(comp);
            if (_modifiersText != null) _modifiersText.text = BuildModifierString(skill);

            _canvasGroup.alpha          = 1f;
            _canvasGroup.blocksRaycasts = true;
        }

        public void Hide()
        {
            _canvasGroup.alpha          = 0f;
            _canvasGroup.blocksRaycasts = false;
        }

        private static string BuildCostString(SkillInstance skill)
        {
            if (skill.Base.Costs == null || skill.Base.Costs.Length == 0) return string.Empty;
            var sb = new System.Text.StringBuilder();
            foreach (var cost in skill.Base.Costs)
                sb.Append($"{cost.Color} x{cost.Amount}  ");
            return sb.ToString().TrimEnd();
        }

        private static string BuildStatsString(Match3.Data.ComputedSkill comp)
        {
            var sb = new System.Text.StringBuilder();
            if (comp.AttackBonus > 0) sb.AppendLine($"Attack +{comp.AttackBonus} this turn");
            if (comp.Damage > 0)
            {
                if (comp.Hits > 1)
                    sb.AppendLine($"DMG: {comp.Damage} x{comp.Hits} hits");
                else
                    sb.AppendLine($"DMG: {comp.Damage}");
            }
            if (comp.Shield > 0) sb.AppendLine($"Shield: {comp.Shield}");
            if (comp.Heal   > 0) sb.AppendLine($"Heal: {comp.Heal}");
            if (comp.BurnPerDamage   > 0) sb.AppendLine($"Burn: 1 stack per {comp.BurnPerDamage} dmg");
            if (comp.WeaknessPercent > 0 && comp.WeaknessDuration > 0)
                sb.AppendLine($"Weakness: -{comp.WeaknessPercent}% dmg for {comp.WeaknessDuration} turns");
            return sb.ToString().TrimEnd();
        }

        private static string BuildModifierString(SkillInstance skill)
        {
            if (skill.Modifiers.Count == 0) return string.Empty;
            var sb = new System.Text.StringBuilder();
            foreach (var mod in skill.Modifiers)
                sb.AppendLine($"+ {mod.Description}");
            return sb.ToString().TrimEnd();
        }
    }
}
