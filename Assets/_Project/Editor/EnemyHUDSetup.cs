using Match3.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Match3.Editor
{
    [InitializeOnLoad]
    public static class EnemyHUDSetup
    {
        static EnemyHUDSetup()
        {
            EditorApplication.delayCall += RegisterMenu;
        }

        private static void RegisterMenu()
        {
            // delayCall은 MenuItem 등록 타이밍 문제를 우회
        }

        [MenuItem("Tools/Match3/Setup EnemyHUD")]
        public static void Run()
        {
            var hudGo = GameObject.Find("Panel - EnemyHUD");
            if (hudGo == null) { Debug.LogError("[EnemyHUDSetup] 'Panel - EnemyHUD' not found in active scene"); return; }

            // ── 기존 불필요한 TextMesh 제거 ──────────────────────────────────
            DestroyChild(hudGo, "Text (TMP) - ActionText");
            DestroyChild(hudGo, "Text (TMP) - CountdownText");

            // ── Intent Icons Root (HorizontalLayoutGroup) ─────────────────────
            var intentRootGo = GetOrCreate(hudGo, "Panel - IntentIcons");
            SetAnchors(intentRootGo, 0.75f, 0.55f, 1.00f, 1.00f, 4, 4, -4, -4);
            var intentHlg = GetOrAddComponent<HorizontalLayoutGroup>(intentRootGo);
            intentHlg.spacing               = 4;
            intentHlg.childForceExpandWidth  = false;
            intentHlg.childForceExpandHeight = false;
            intentHlg.childAlignment        = TextAnchor.MiddleCenter;

            // ── Intent Value Text ─────────────────────────────────────────────
            var intentValGo  = GetOrCreate(hudGo, "Text (TMP) - IntentValue");
            var intentValTmp = GetOrAddComponent<TextMeshProUGUI>(intentValGo);
            intentValTmp.fontSize  = 22;
            intentValTmp.alignment = TextAlignmentOptions.BottomRight;
            intentValTmp.color     = Color.white;
            SetAnchors(intentValGo, 0.75f, 0.55f, 1.00f, 1.00f, 4, 4, -4, -4);

            // ── Traits Root ───────────────────────────────────────────────────
            var traitsGo = GetOrCreate(hudGo, "Panel - Traits");
            SetAnchors(traitsGo, 0f, 0f, 0.75f, 0.45f, 4, 4, -4, -4);
            var hlg = GetOrAddComponent<HorizontalLayoutGroup>(traitsGo);
            hlg.spacing               = 4;
            hlg.childForceExpandWidth  = false;
            hlg.childForceExpandHeight = false;
            hlg.childAlignment        = TextAnchor.MiddleLeft;

            // ── InfoTooltip (Canvas - Overlay 우선, 없으면 BattleUI 직속) ────
            var overlayCanvas = GameObject.Find("Canvas - Overlay");
            var canvas        = hudGo.GetComponentInParent<Canvas>();
            var tooltipParent = overlayCanvas != null ? overlayCanvas
                              : canvas != null        ? canvas.gameObject
                              :                         hudGo;
            var tooltipGo     = GetOrCreate(tooltipParent, "Panel - EnemyInfoTooltip");
            var tooltipImg    = GetOrAddComponent<Image>(tooltipGo);
            tooltipImg.color  = new Color(0.1f, 0.1f, 0.15f, 0.95f);
            SetAnchors(tooltipGo, 0.05f, 0.55f, 0.95f, 0.95f, 0, 0, 0, 0);

            var titleGo  = GetOrCreate(tooltipGo, "Text (TMP) - TooltipTitle");
            var titleTmp = GetOrAddComponent<TextMeshProUGUI>(titleGo);
            titleTmp.fontSize  = 26;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.alignment = TextAlignmentOptions.TopLeft;
            titleTmp.color     = Color.white;
            SetAnchors(titleGo, 0f, 0.55f, 1f, 1f, 12, 4, -12, -4);

            var bodyGo  = GetOrCreate(tooltipGo, "Text (TMP) - TooltipBody");
            var bodyTmp = GetOrAddComponent<TextMeshProUGUI>(bodyGo);
            bodyTmp.fontSize           = 22;
            bodyTmp.alignment          = TextAlignmentOptions.TopLeft;
            bodyTmp.color              = new Color(0.85f, 0.85f, 0.85f, 1f);
            bodyTmp.enableWordWrapping = true;
            SetAnchors(bodyGo, 0f, 0f, 1f, 0.55f, 12, 4, -12, -4);

            // InfoTooltipUI 컴포넌트 + 필드 연결
            var tooltipComp = GetOrAddComponent<InfoTooltipUI>(tooltipGo);
            var tooltipSo   = new SerializedObject(tooltipComp);
            tooltipSo.FindProperty("_titleText").objectReferenceValue = titleTmp;
            tooltipSo.FindProperty("_bodyText").objectReferenceValue  = bodyTmp;
            tooltipSo.ApplyModifiedProperties();

            // ── EnemyHUDUI 필드 연결 ─────────────────────────────────────────
            var hudComp = hudGo.GetComponent<EnemyHUDUI>();
            if (hudComp == null) { Debug.LogError("[EnemyHUDSetup] EnemyHUDUI component not found"); return; }

            var so = new SerializedObject(hudComp);
            var hpBarT  = hudGo.transform.Find("Slider - HPBar");
            var hpTextT = hudGo.transform.Find("Text (TMP) - HPText");
            var nameT   = hudGo.transform.Find("Text (TMP) - NameText");
            if (hpBarT  != null) so.FindProperty("_hpBar").objectReferenceValue    = hpBarT.GetComponent<Slider>();
            if (hpTextT != null) so.FindProperty("_hpText").objectReferenceValue   = hpTextT.GetComponent<TextMeshProUGUI>();
            if (nameT   != null) so.FindProperty("_nameText").objectReferenceValue = nameT.GetComponent<TextMeshProUGUI>();
            so.FindProperty("_intentIconsRoot").objectReferenceValue  = intentRootGo.transform;
            so.FindProperty("_intentValueText").objectReferenceValue = intentValTmp;
            so.FindProperty("_tooltip").objectReferenceValue         = tooltipComp;
            so.FindProperty("_traitsRoot").objectReferenceValue      = traitsGo.transform;
            so.ApplyModifiedProperties();

            EditorUtility.SetDirty(hudGo);
            EditorSceneManager.MarkSceneDirty(hudGo.scene);
            Debug.Log("[EnemyHUDSetup] 완료. TraitIconMap 배열은 인스펙터에서 스프라이트 할당 필요.");
        }

        // ── 유틸 ─────────────────────────────────────────────────────────────

        private static void SetAnchors(GameObject go,
            float xMin, float yMin, float xMax, float yMax,
            float oMinX, float oMinY, float oMaxX, float oMaxY)
        {
            var rt = go.GetComponent<RectTransform>();
            if (rt == null) return;
            rt.anchorMin = new Vector2(xMin, yMin);
            rt.anchorMax = new Vector2(xMax, yMax);
            rt.offsetMin = new Vector2(oMinX, oMinY);
            rt.offsetMax = new Vector2(oMaxX, oMaxY);
        }

        private static GameObject GetOrCreate(GameObject parent, string name)
        {
            var t = parent.transform.Find(name);
            if (t != null) return t.gameObject;
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.AddComponent<RectTransform>();
            return go;
        }

        private static T GetOrAddComponent<T>(GameObject go) where T : Component
            => go.GetComponent<T>() ?? go.AddComponent<T>();

        private static void DestroyChild(GameObject parent, string name)
        {
            var t = parent.transform.Find(name);
            if (t != null) Object.DestroyImmediate(t.gameObject);
        }
    }
}
