using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Match3.Combat;
using Match3.Core;
using Match3.Data;
using Match3.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Match3.Tests
{
    public class SkillSlotUiSmokeTests
    {
        private readonly List<Object> _createdObjects = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var createdObject in _createdObjects)
            {
                if (createdObject != null)
                    Object.DestroyImmediate(createdObject);
            }

            _createdObjects.Clear();
            UiSmokeTestDriver.DestroyByName("SkillSlotUiSmokeEventSystem");
        }

        [Test]
        public void IconlessSkillSlotUsesReadableFallbackAndCostState()
        {
            var slot = CreateSkillSlot(out var costText);
            var skillData = ScriptableObject.CreateInstance<SkillData>();
            skillData.SkillName = "Fireball";
            skillData.Category = SkillCategory.Attack;
            skillData.Costs = new[]
            {
                new ResourceCost { Color = GemColor.Blue, Amount = 3 },
            };
            _createdObjects.Add(skillData);

            var skill = new SkillInstance(skillData);
            slot.Initialize(skill, _ => { }, null);

            var fallback = (TextMeshProUGUI)PrivateField(slot, "_fallbackLabel").GetValue(slot);
            Assert.NotNull(fallback);
            Assert.IsTrue(fallback.gameObject.activeSelf);
            Assert.AreEqual("FIR", fallback.text);
            Assert.GreaterOrEqual(fallback.fontSizeMax, 36f);
            Assert.AreEqual(0f, fallback.outlineWidth);
            Assert.AreEqual(FontStyles.Bold, fallback.fontStyle);
            Assert.IsFalse(fallback.raycastTarget);

            Assert.AreEqual("3", costText.text);

            slot.RefreshUsable(false, new Dictionary<GemColor, int>
            {
                { GemColor.Blue, 1 },
            });

            Assert.AreEqual("1/3", costText.text);
            Assert.IsFalse(slot.GetComponentInChildren<Button>().interactable);
            Assert.Greater(costText.color.r, costText.color.g);

            slot.RefreshUsable(true, new Dictionary<GemColor, int>
            {
                { GemColor.Blue, 4 },
            });

            Assert.AreEqual("4/3", costText.text);
            Assert.IsTrue(slot.GetComponentInChildren<Button>().interactable);
        }

        [UnityTest]
        public IEnumerator SkillInfoPopupDoesNotBlockUnderlyingRaycastTargets()
        {
            LocalizationManager.SetLanguage("en");
            UiSmokeTestDriver.EnsureEventSystem("SkillSlotUiSmokeEventSystem");

            var canvasObject = new GameObject("SkillPopupRaycastCanvas");
            _createdObjects.Add(canvasObject);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObject.AddComponent<GraphicRaycaster>();

            var buttonObject = new GameObject("UnderlyingSkillButton");
            buttonObject.transform.SetParent(canvasObject.transform, false);
            var buttonRect = buttonObject.AddComponent<RectTransform>();
            buttonRect.sizeDelta = new Vector2(180f, 72f);
            buttonObject.AddComponent<Image>();
            var button = buttonObject.AddComponent<Button>();

            var popupObject = new GameObject("SkillInfoPopup");
            popupObject.transform.SetParent(canvasObject.transform, false);
            var popupRect = popupObject.AddComponent<RectTransform>();
            popupRect.anchorMin = Vector2.zero;
            popupRect.anchorMax = Vector2.one;
            popupRect.offsetMin = Vector2.zero;
            popupRect.offsetMax = Vector2.zero;
            popupObject.AddComponent<Image>();
            var popup = popupObject.AddComponent<SkillInfoPopupUI>();
            var popupImage = popupObject.GetComponent<Image>();

            var skillData = ScriptableObject.CreateInstance<SkillData>();
            skillData.SkillName = "Guard";
            skillData.Category = SkillCategory.Defense;
            skillData.Costs = new[]
            {
                new ResourceCost { Color = GemColor.Blue, Amount = 1 },
            };
            _createdObjects.Add(skillData);

            popup.Show(new SkillInstance(skillData));

            var canvasGroup = popup.GetComponent<CanvasGroup>();
            Assert.NotNull(canvasGroup);
            Assert.AreEqual(1f, canvasGroup.alpha);
            Assert.IsFalse(canvasGroup.blocksRaycasts);
            Assert.IsFalse(popupImage.raycastTarget);

            yield return null;
            Canvas.ForceUpdateCanvases();

            Assert.AreSame(button.gameObject, UiSmokeTestDriver.RaycastButtonThroughEventSystem(button));
        }

        private SkillSlotUI CreateSkillSlot(out TextMeshProUGUI costText)
        {
            var root = new GameObject("SkillSlotUiSmokeRoot");
            _createdObjects.Add(root);
            var slot = root.AddComponent<SkillSlotUI>();

            var buttonObject = new GameObject("SkillButton");
            buttonObject.transform.SetParent(root.transform, false);
            var buttonRect = buttonObject.AddComponent<RectTransform>();
            buttonRect.sizeDelta = new Vector2(144f, 144f);
            buttonObject.AddComponent<Image>().color = new Color(0.18f, 0.18f, 0.22f, 1f);
            var button = buttonObject.AddComponent<Button>();

            var iconObject = new GameObject("Icon");
            iconObject.transform.SetParent(buttonObject.transform, false);
            var iconRect = iconObject.AddComponent<RectTransform>();
            iconRect.anchorMin = Vector2.zero;
            iconRect.anchorMax = Vector2.one;
            iconRect.offsetMin = Vector2.zero;
            iconRect.offsetMax = Vector2.zero;
            var icon = iconObject.AddComponent<Image>();
            icon.color = Color.white;
            icon.raycastTarget = false;

            var costObject = new GameObject("Cost");
            costObject.transform.SetParent(root.transform, false);
            costObject.AddComponent<RectTransform>();
            costText = costObject.AddComponent<TextMeshProUGUI>();
            costText.color = Color.white;

            SetPrivateField(slot, "_button", button);
            SetPrivateField(slot, "_icon", icon);
            SetPrivateField(slot, "_costText", costText);

            return slot;
        }

        private static void SetPrivateField<T>(object target, string name, T value)
        {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field, $"Missing private field {name}");
            field.SetValue(target, value);
        }

        private static FieldInfo PrivateField(object target, string name)
        {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field, $"Missing private field {name}");
            return field;
        }
    }
}
