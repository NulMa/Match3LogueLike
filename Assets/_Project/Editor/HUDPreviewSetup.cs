using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Match3.Editor
{
    public static class HUDPreviewSetup
    {
        [MenuItem("Tools/Match3/HUD Preview Fill")]
        public static void Run()
        {
            FillEnemyHUD();
            FillPlayerHUD();
            FillIntentIcons();
            FillTraitIcons();

            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("[HUDPreviewSetup] 임시 데이터 채움 완료");
        }

        [MenuItem("Tools/Match3/HUD Preview Clear")]
        public static void Clear()
        {
            ClearContainer("Panel - IntentIcons");
            ClearContainer("Panel - Traits");
            Debug.Log("[HUDPreviewSetup] 임시 데이터 제거 완료");
        }

        // ── Enemy HUD ────────────────────────────────────────────────────

        private static void FillEnemyHUD()
        {
            var hudGo = GameObject.Find("Panel - EnemyHUD");
            if (hudGo == null) { Debug.LogWarning("Panel - EnemyHUD not found"); return; }

            SetTMP(hudGo, "Text (TMP) - NameText",  "고블린 궁수");
            SetTMP(hudGo, "Text (TMP) - HPText",    "75 / 100");
            SetTMP(hudGo, "Text (TMP) - IntentValue", "12");

            var hpBar = hudGo.transform.Find("Slider - HPBar")?.GetComponent<Slider>();
            if (hpBar != null) { hpBar.minValue = 0; hpBar.maxValue = 100; hpBar.value = 75; }
        }

        // ── Player HUD ───────────────────────────────────────────────────

        private static void FillPlayerHUD()
        {
            var hudGo = GameObject.Find("Panel - PlayerHUD");
            if (hudGo == null) return;

            SetTMP(hudGo, "Text (TMP) - HPText",    "60 / 80");
            SetTMP(hudGo, "Text (TMP) - ShieldText", "Shield: 10");

            var hpBar = hudGo.transform.Find("Slider - HPBar")?.GetComponent<Slider>();
            if (hpBar != null) { hpBar.minValue = 0; hpBar.maxValue = 80; hpBar.value = 60; }
        }

        // ── Intent Icons (2개 콤보 예시) ─────────────────────────────────

        private static void FillIntentIcons()
        {
            var root = GameObject.Find("Panel - IntentIcons");
            if (root == null) return;

            ClearTransform(root.transform);

            // 아이콘 1: 공격 (빨강)
            CreateColorIcon(root.transform, "Intent_Attack",   new Color(1f, 0.3f, 0.3f));
            // 아이콘 2: 방어 (파랑)
            CreateColorIcon(root.transform, "Intent_Defense",  new Color(0.3f, 0.5f, 1f));
        }

        // ── Trait Icons (3개 예시) ────────────────────────────────────────

        private static void FillTraitIcons()
        {
            var root = GameObject.Find("Panel - Traits");
            if (root == null) return;

            ClearTransform(root.transform);

            CreateColorIcon(root.transform, "Trait_Poison",   new Color(0.6f, 0.2f, 0.8f));
            CreateColorIcon(root.transform, "Trait_Shield",   new Color(0.2f, 0.7f, 1f));
            CreateColorIcon(root.transform, "Trait_Lifesteal",new Color(1f, 0.2f, 0.4f));
        }

        // ── 유틸 ────────────────────────────────────────────────────────

        private static void CreateColorIcon(Transform parent, string name, Color color)
        {
            var go  = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt  = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(40f, 40f);
            var img = go.AddComponent<Image>();
            img.color = color;
        }

        private static void SetTMP(GameObject parent, string childName, string text)
        {
            var t = parent.transform.Find(childName);
            if (t == null) return;
            var tmp = t.GetComponent<TMP_Text>();
            if (tmp != null) tmp.text = text;
        }

        private static void ClearContainer(string goName)
        {
            var go = GameObject.Find(goName);
            if (go != null) ClearTransform(go.transform);
        }

        private static void ClearTransform(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(t.GetChild(i).gameObject);
        }
    }
}
