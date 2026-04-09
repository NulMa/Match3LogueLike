using System.Collections.Generic;
using UnityEngine;

namespace Match3.Core
{
    // 경량 로컬라이제이션. Resources/localization/{lang}.json 로드.
    // Phase 2에서 Unity Localization Package로 교체 예정.
    public static class LocalizationManager
    {
        private static Dictionary<string, string> _table;
        private static string _lang = "en";

        public static string CurrentLanguage => _lang;

        public static void SetLanguage(string lang)
        {
            _lang  = lang;
            _table = null;
        }

        // 기본 조회. 키 없으면 키 자체를 반환.
        public static string Get(string key)
        {
            EnsureLoaded();
            return _table.TryGetValue(key, out var val) ? val : key;
        }

        // 포맷 파라미터 지원 — string.Format 위임.
        public static string Get(string key, params object[] args)
        {
            string template = Get(key);
            return args.Length > 0 ? string.Format(template, args) : template;
        }

        // ── 내부 ─────────────────────────────────────────────────────────

        private static void EnsureLoaded()
        {
            if (_table != null) return;
            Load(_lang);
            if (_table == null || _table.Count == 0)
            {
                // fallback: 영어
                Load("en");
            }
        }

        private static void Load(string lang)
        {
            _table = new Dictionary<string, string>();
            var asset = Resources.Load<TextAsset>($"localization/{lang}");
            if (asset == null)
            {
                Debug.LogWarning($"[Localization] 테이블 없음: localization/{lang}");
                return;
            }
            ParseJson(asset.text);
        }

        // 미니멀 JSON 파서 (JsonUtility는 Dictionary 미지원).
        // {"key":"value",...} 단일-뎁스 플랫 구조만 지원.
        private static void ParseJson(string json)
        {
            int i = 0;
            SkipWhitespace(json, ref i);
            if (i >= json.Length || json[i] != '{') return;
            i++; // '{'

            while (i < json.Length)
            {
                SkipWhitespace(json, ref i);
                if (i >= json.Length || json[i] == '}') break;
                if (json[i] == ',') { i++; continue; }
                if (json[i] != '"') { i++; continue; }

                string key = ReadString(json, ref i);
                SkipWhitespace(json, ref i);
                if (i >= json.Length || json[i] != ':') continue;
                i++; // ':'
                SkipWhitespace(json, ref i);
                string value = ReadString(json, ref i);
                _table[key] = value;
            }
        }

        private static void SkipWhitespace(string s, ref int i)
        {
            while (i < s.Length && (s[i] == ' ' || s[i] == '\t' || s[i] == '\n' || s[i] == '\r'))
                i++;
        }

        private static string ReadString(string s, ref int i)
        {
            if (i >= s.Length || s[i] != '"') return string.Empty;
            i++; // opening "
            var sb = new System.Text.StringBuilder();
            while (i < s.Length && s[i] != '"')
            {
                if (s[i] == '\\' && i + 1 < s.Length)
                {
                    i++;
                    switch (s[i])
                    {
                        case '"':  sb.Append('"');  break;
                        case '\\': sb.Append('\\'); break;
                        case 'n':  sb.Append('\n'); break;
                        case 't':  sb.Append('\t'); break;
                        default:   sb.Append(s[i]); break;
                    }
                }
                else
                {
                    sb.Append(s[i]);
                }
                i++;
            }
            if (i < s.Length) i++; // closing "
            return sb.ToString();
        }
    }
}
