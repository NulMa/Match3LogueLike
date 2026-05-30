using System.Collections.Generic;
using Match3.Data;
using UnityEngine;

namespace Match3.Board
{
    public class GemSpawner
    {
        private readonly Dictionary<GemColor, float> _weights     = new();
        private readonly Dictionary<GemColor, int>   _sealedTurns = new();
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

        // ── 봉인 ─────────────────────────────────────────────────────────

        public void SealColor(GemColor color, int turns)
        {
            _sealedTurns[color] = turns;
        }

        // 턴 종료 시 호출 — 봉인 턴 감소
        public void TickSeals()
        {
            var expired  = new List<GemColor>();
            var toUpdate = new List<(GemColor key, int val)>();
            foreach (var kvp in _sealedTurns)
            {
                int next = kvp.Value - 1;
                if (next <= 0) expired.Add(kvp.Key);
                else toUpdate.Add((kvp.Key, next));
            }
            foreach (var (key, val) in toUpdate) _sealedTurns[key] = val;
            foreach (var c in expired) _sealedTurns.Remove(c);
        }

        public bool IsSealed(GemColor color) => _sealedTurns.ContainsKey(color);

        // ── 스폰 ─────────────────────────────────────────────────────────

        public GemColor PickColor()
        {
            float total = 0f;
            foreach (var kvp in _weights)
                if (!IsSealed(kvp.Key)) total += kvp.Value;

            // 전체 봉인 시 봉인 무시하고 픽 (극단적 예외 방어)
            if (total <= 0f)
            {
                foreach (var w in _weights.Values) total += w;
                float fallback = Random.Range(0f, total);
                float fc = 0f;
                GemColor fl = GemColor.Red;
                foreach (var kvp in _weights) { fc += kvp.Value; fl = kvp.Key; if (fallback < fc) return kvp.Key; }
                return fl;
            }

            float roll = Random.Range(0f, total);
            float cumulative = 0f;
            GemColor last = GemColor.Red;

            foreach (var kvp in _weights)
            {
                if (IsSealed(kvp.Key)) continue;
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
