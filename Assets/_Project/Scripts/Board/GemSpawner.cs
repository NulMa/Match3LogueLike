using System.Collections.Generic;
using Match3.Data;
using UnityEngine;

namespace Match3.Board
{
    public class GemSpawner
    {
        private readonly Dictionary<GemColor, float> _weights = new();
        private readonly GemColorData[] _colorData;

        public GemSpawner(GemColorData[] colorData)
        {
            _colorData = colorData;
            foreach (var data in colorData)
                _weights[data.Color] = data.SpawnWeight > 0f ? data.SpawnWeight : 1.0f;
        }

        public void AddWeight(GemColor color, float delta)
        {
            if (_weights.ContainsKey(color))
                _weights[color] += delta;
        }

        public GemColor PickColor()
        {
            float total = 0f;
            foreach (var w in _weights.Values) total += w;

            float roll = Random.Range(0f, total);
            float cumulative = 0f;
            GemColor last = GemColor.Red;

            foreach (var kvp in _weights)
            {
                cumulative += kvp.Value;
                last = kvp.Key;
                if (roll < cumulative) return kvp.Key;
            }
            return last;
        }

        public GemColorData GetData(GemColor color)
        {
            foreach (var data in _colorData)
                if (data.Color == color) return data;
            return null;
        }
    }
}
