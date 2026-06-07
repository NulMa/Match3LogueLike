using Match3.Data;
using Match3.Roguelike;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using L = Match3.Core.LocalizationManager;

namespace Match3.UI
{
    public class MapNodeUI : MonoBehaviour
    {
        private MapNode       _node;
        private MapNodeConfig _config;
        private Button        _button;
        private Image         _bg;
        private Image         _icon;
        private GameObject    _currentMarker;
        private TMP_Text      _label;
        private Outline       _outline;

        private static readonly Color VisitedTint = new Color(0.5f, 0.5f, 0.5f, 0.6f);
        private static readonly Color UnavailableTint = new Color(0.18f, 0.18f, 0.22f, 0.72f);
        private static readonly Color CurrentOutline = new Color(1f, 0.92f, 0.25f, 1f);
        private static readonly Color AvailableOutline = new Color(1f, 1f, 1f, 0.82f);

        public void Init(
            MapNode node,
            MapNodeConfig config,
            Button btn,
            Image bg,
            Image icon,
            GameObject currentMarker = null,
            TMP_Text label = null,
            Outline outline = null)
        {
            _node = node;
            _config = config;
            _button = btn;
            _bg = bg;
            _icon = icon;
            _currentMarker = currentMarker;
            _label = label;
            _outline = outline;

            if (_button != null)
            {
                _button.onClick.RemoveAllListeners();
                _button.onClick.AddListener(() => RunManager.SelectNode(_node));
            }

            Refresh();
        }

        public void Refresh()
        {
            if (_node == null) return;

            bool isCurrent = RunManager.CurrentNode == _node;
            bool isAvailable = RunManager.CanSelectNode(_node);
            int currentRow = RunManager.CurrentNode?.Row ?? -1;
            bool isPast = _node.Row <= currentRow;

            if (_button != null)
                _button.interactable = isAvailable;

            if (_bg != null)
            {
                var baseColor = _config != null
                    ? _config.Get(_node.Type).Color
                    : MapNodeConfig.GetFallbackColor(_node.Type);
                _bg.color = isPast
                    ? VisitedTint
                    : isAvailable ? baseColor : Color.Lerp(baseColor, UnavailableTint, 0.55f);
            }

            RefreshIcon(isPast);

            if (_currentMarker != null)
                _currentMarker.SetActive(isCurrent);

            if (_label != null)
            {
                _label.text = HasIcon() ? string.Empty : L.Get(NodeLabelKey(_node.Type));
                _label.alpha = isPast ? 0.55f : 1f;
            }

            if (_outline != null)
            {
                _outline.enabled = isCurrent || isAvailable;
                _outline.effectColor = isCurrent ? CurrentOutline : AvailableOutline;
                _outline.effectDistance = isCurrent ? new Vector2(5f, -5f) : new Vector2(3f, -3f);
            }
        }

        private void RefreshIcon(bool isPast)
        {
            if (_icon == null) return;

            var icon = _config != null ? _config.Get(_node.Type).Icon : null;
            bool hasIcon = icon != null;
            _icon.gameObject.SetActive(hasIcon);
            if (!hasIcon) return;

            _icon.sprite = icon;
            _icon.color = isPast
                ? new Color(1f, 1f, 1f, 0.46f)
                : new Color(1f, 1f, 1f, 0.92f);
        }

        private bool HasIcon() =>
            _icon != null && _config != null && _config.Get(_node.Type).Icon != null;

        private static string NodeLabelKey(NodeType type)
        {
            switch (type)
            {
                case NodeType.Combat: return "map.node.combat";
                case NodeType.Elite: return "map.node.elite";
                case NodeType.Shop: return "map.node.shop";
                case NodeType.Rest: return "map.node.rest";
                case NodeType.Event: return "map.node.event";
                case NodeType.Boss: return "map.node.boss";
                default: return "map.node.unknown";
            }
        }
    }
}
