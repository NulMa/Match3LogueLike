using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Match3.Data;
using Match3.Roguelike;

namespace Match3.UI
{
    public class MapNodeUI : MonoBehaviour
    {
        private MapNode          _node;
        private MapNodeConfig    _config;
        private Button           _button;
        private Image            _bg;
        private GameObject       _currentMarker;

        private static readonly Color VISITED_TINT = new Color(0.5f, 0.5f, 0.5f, 0.6f);

        // MapScreenUI에서 호출
        public void Init(MapNode node, MapNodeConfig config,
                         Button btn, Image bg,
                         GameObject currentMarker = null)
        {
            _node          = node;
            _config        = config;
            _button        = btn;
            _bg            = bg;
            _currentMarker = currentMarker;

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

            bool isCurrent   = RunManager.CurrentNode == _node;
            bool isAvailable = RunManager.CanSelectNode(_node);
            int  currentRow  = RunManager.CurrentNode?.Row ?? -1;
            bool isPast      = _node.Row <= currentRow;

            if (_button != null)
                _button.interactable = isAvailable;

            if (_bg != null)
            {
                var baseColor = _config != null
                    ? _config.Get(_node.Type).Color
                    : MapNodeConfig.GetFallbackColor(_node.Type);
                _bg.color = isPast ? VISITED_TINT : baseColor;
            }

            if (_currentMarker != null)
                _currentMarker.SetActive(isCurrent);
        }
    }
}
