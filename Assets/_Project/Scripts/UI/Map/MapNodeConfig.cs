using UnityEngine;
using Match3.Data;

namespace Match3.UI
{
    [CreateAssetMenu(fileName = "MapNodeConfig", menuName = "Match3/MapNodeConfig")]
    public class MapNodeConfig : ScriptableObject
    {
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
            foreach (var v in Visuals)
                if (v.Type == type) return v;
            return new NodeVisual { Color = Color.gray };
        }
    }
}
