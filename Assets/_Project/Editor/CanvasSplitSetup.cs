using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Match3.Editor
{
    public static class CanvasSplitSetup
    {
        [MenuItem("Tools/Match3/Split Canvas")]
        public static void Run()
        {
            var rootCanvas = GameObject.Find("Canvas");
            if (rootCanvas == null) { Debug.LogError("[CanvasSplit] 'Canvas' not found"); return; }

            // ── Canvas - BattleUI (기존 Canvas 이름 변경) ────────────────
            rootCanvas.name = "Canvas - BattleUI";
            var battleCanvas = rootCanvas.GetComponent<Canvas>();
            battleCanvas.sortingOrder = 0;

            // ── Canvas - Overlay 생성 ────────────────────────────────────
            var overlayGo = new GameObject("Canvas - Overlay");
            var overlayCanvas = overlayGo.AddComponent<Canvas>();
            overlayCanvas.renderMode   = RenderMode.ScreenSpaceOverlay;
            overlayCanvas.sortingOrder = 10;
            var overlayScaler = overlayGo.AddComponent<CanvasScaler>();
            // BattleUI 스케일러 설정 복사
            var battleScaler = rootCanvas.GetComponent<CanvasScaler>();
            if (battleScaler != null)
            {
                overlayScaler.uiScaleMode         = battleScaler.uiScaleMode;
                overlayScaler.referenceResolution  = battleScaler.referenceResolution;
                overlayScaler.matchWidthOrHeight   = battleScaler.matchWidthOrHeight;
                overlayScaler.screenMatchMode      = battleScaler.screenMatchMode;
            }
            overlayGo.AddComponent<GraphicRaycaster>();

            // ── Overlay로 이동할 항목들 ──────────────────────────────────
            string[] overlayTargets = new[]
            {
                "DamageNumbers",
                "Panel - CombatResult",
                "Panel - ModifierReward",
                "RelicRewardUI",
                "Panel - EnemyInfoTooltip",
            };

            foreach (var name in overlayTargets)
            {
                var t = rootCanvas.transform.Find(name);
                if (t == null)
                {
                    // 씬 루트에서도 탐색
                    var go = GameObject.Find(name);
                    if (go != null) t = go.transform;
                }
                if (t == null) { Debug.LogWarning($"[CanvasSplit] '{name}' not found, skipping"); continue; }
                t.SetParent(overlayGo.transform, false);
                Debug.Log($"[CanvasSplit] Moved '{name}' → Canvas - Overlay");
            }

            EditorSceneManager.MarkSceneDirty(rootCanvas.scene);
            Debug.Log("[CanvasSplit] 완료. BattleUI(Sort 0) / Overlay(Sort 10)");
        }
    }
}
