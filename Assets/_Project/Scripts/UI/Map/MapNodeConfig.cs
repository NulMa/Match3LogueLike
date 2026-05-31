using UnityEngine;
using Match3.Data;

namespace Match3.UI
{
    [CreateAssetMenu(fileName = "MapNodeConfig", menuName = "Match3/MapNodeConfig")]
    public class MapNodeConfig : ScriptableObject
    {
        private static readonly Color COMBAT_TINT = new Color(0.72f, 0.2f, 0.18f, 1f);
        private static readonly Color ELITE_TINT = new Color(0.78f, 0.28f, 0.82f, 1f);
        private static readonly Color SHOP_TINT = new Color(0.18f, 0.5f, 0.9f, 1f);
        private static readonly Color REST_TINT = new Color(0.18f, 0.62f, 0.36f, 1f);
        private static readonly Color EVENT_TINT = new Color(0.9f, 0.68f, 0.18f, 1f);
        private static readonly Color BOSS_TINT = new Color(0.55f, 0.12f, 0.12f, 1f);

        [System.Serializable]
        public struct NodeVisual
        {
            public NodeType Type;
            public Color    Color;
            public Sprite   Icon;
        }

        public NodeVisual[] Visuals;

        public NodeVisual Get(NodeType type)
        {
            if (Visuals == null || Visuals.Length == 0)
                return new NodeVisual { Type = type, Color = GetFallbackColor(type) };

            foreach (var v in Visuals)
                if (v.Type == type) return v;
            return new NodeVisual { Type = type, Color = GetFallbackColor(type) };
        }

        public static Color GetFallbackColor(NodeType type)
        {
            switch (type)
            {
                case NodeType.Combat:
                    return COMBAT_TINT;
                case NodeType.Elite:
                    return ELITE_TINT;
                case NodeType.Shop:
                    return SHOP_TINT;
                case NodeType.Rest:
                    return REST_TINT;
                case NodeType.Event:
                    return EVENT_TINT;
                case NodeType.Boss:
                    return BOSS_TINT;
                default:
                    return Color.gray;
            }
        }
    }
}
