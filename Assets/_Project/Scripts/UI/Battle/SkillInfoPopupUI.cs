using Match3.Combat;
using Match3.Core;
using TMPro;
using L = Match3.Core.LocalizationManager;
using UnityEngine;
using UnityEngine.UI;

namespace Match3.UI
{
    // ?§ÌÇ¨ ?Ä?????úÏãú?òÎäî ?ÅÏÑ∏ ?ïÎ≥¥ ?ùÏóÖ. SkillSlotUIÍ∞Ä Show/Hide ?∏Ï∂ú.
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
            ConfigureRaycastTargets();
            ConfigureText();
            Hide();
        }

        public void Show(SkillInstance skill)
        {
            if (skill == null)
            {
                Hide();
                return;
            }

            var data    = skill.Base;
            var comp    = skill.Compute();

            if (_nameText      != null) _nameText.text      = data.SkillName;
            if (_costText      != null) _costText.text      = BuildCostString(skill);
            if (_descText      != null) _descText.text      = BuildStatsString(comp);
            if (_modifiersText != null) _modifiersText.text = BuildModifierString(skill);

            CanvasGroupVisibility.SetVisible(_canvasGroup, true, false);
        }

        public void Hide()
        {
            CanvasGroupVisibility.SetVisible(_canvasGroup, false, false);
        }

        private static string BuildCostString(SkillInstance skill)
        {
            if (skill.Base.Costs == null || skill.Base.Costs.Length == 0) return string.Empty;
            var sb = new System.Text.StringBuilder();
            foreach (var cost in skill.Base.Costs)
            {
                if (sb.Length > 0) sb.Append("  ");
                sb.Append(L.Get("skill.cost_item", cost.Color, cost.Amount));
            }
            return sb.ToString().TrimEnd();
        }

        private static string BuildStatsString(Match3.Data.ComputedSkill comp)
        {
            var sb = new System.Text.StringBuilder();
            if (comp.AttackBonus > 0) sb.AppendLine(L.Get("skill.attack_bonus", comp.AttackBonus));
            if (comp.Damage > 0)
            {
                if (comp.Hits > 1)
                    sb.AppendLine(L.Get("skill.dmg_multi", comp.Damage, comp.Hits));
                else
                    sb.AppendLine(L.Get("skill.dmg_single", comp.Damage));
            }
            if (comp.Shield > 0) sb.AppendLine(L.Get("skill.shield", comp.Shield));
            if (comp.Heal   > 0) sb.AppendLine(L.Get("skill.heal",   comp.Heal));
            if (comp.BurnPerDamage   > 0) sb.AppendLine(L.Get("skill.burn", comp.BurnPerDamage));
            if (comp.WeaknessPercent > 0 && comp.WeaknessDuration > 0)
                sb.AppendLine(L.Get("skill.weakness", comp.WeaknessPercent, comp.WeaknessDuration));
            return sb.ToString().TrimEnd();
        }

        private static string BuildModifierString(SkillInstance skill)
        {
            if (skill.Modifiers.Count == 0) return string.Empty;
            var sb = new System.Text.StringBuilder();
            foreach (var mod in skill.Modifiers)
                sb.AppendLine(L.Get("skill.modifier_bonus", mod.Description));
            return sb.ToString().TrimEnd();
        }

        private void ConfigureText()
        {
            ConfigureHeading(_nameText);
            ConfigureBody(_costText, false);
            ConfigureBody(_descText, true);
            ConfigureBody(_modifiersText, true);
        }

        private void ConfigureRaycastTargets()
        {
            var graphics = GetComponentsInChildren<Graphic>(true);
            foreach (var graphic in graphics)
                graphic.raycastTarget = false;
        }

        private static void ConfigureHeading(TMP_Text text)
        {
            if (text == null) return;
            TextMeshProStyleUtility.ApplyDefaultFont(text, true);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Truncate;
            text.enableAutoSizing = true;
            text.fontSizeMin = 18f;
            text.fontSizeMax = Mathf.Max(text.fontSize, 24f);
        }

        private static void ConfigureBody(TMP_Text text, bool wrap)
        {
            if (text == null) return;
            TextMeshProStyleUtility.ApplyDefaultFont(text);
            text.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            text.overflowMode = wrap ? TextOverflowModes.Truncate : TextOverflowModes.Truncate;
            text.enableAutoSizing = true;
            text.fontSizeMin = 14f;
            text.fontSizeMax = Mathf.Max(text.fontSize, 20f);
        }
    }
}
