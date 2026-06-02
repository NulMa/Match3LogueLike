using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Match3.Tests
{
    internal static class UiSmokeTestDriver
    {
        public static GameObject FindByName(string objectName)
        {
            foreach (var transform in Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None))
            {
                if (transform.name == objectName)
                    return transform.gameObject;
            }

            return null;
        }

        public static Button FindButtonByText(GameObject root, string text)
        {
            if (root == null) return null;

            var buttons = root.GetComponentsInChildren<Button>(true);
            foreach (var button in buttons)
            {
                var labels = button.GetComponentsInChildren<TMP_Text>(true);
                foreach (var label in labels)
                {
                    if (label.text == text)
                        return button;
                }
            }

            return null;
        }

        public static TMP_Text FindTextByText(GameObject root, string text)
        {
            if (root == null) return null;

            var labels = root.GetComponentsInChildren<TMP_Text>(true);
            foreach (var label in labels)
            {
                if (label.text == text)
                    return label;
            }

            return null;
        }

        public static void ClickThroughGraphicRaycaster(GameObject canvasObject, Button button)
        {
            var target = RaycastButton(canvasObject, button);
            var eventData = LastPointerEventData;
            ExecuteEvents.ExecuteHierarchy(target, eventData, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.ExecuteHierarchy(target, eventData, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.ExecuteHierarchy(target, eventData, ExecuteEvents.pointerClickHandler);
        }

        public static void ClickThroughEventSystem(Button button)
        {
            var target = RaycastButtonThroughEventSystem(button);
            var eventData = LastPointerEventData;
            ExecuteEvents.ExecuteHierarchy(target, eventData, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.ExecuteHierarchy(target, eventData, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.ExecuteHierarchy(target, eventData, ExecuteEvents.pointerClickHandler);
        }

        public static GameObject RaycastButton(GameObject canvasObject, Button button)
        {
            var eventSystem = EventSystem.current;
            Assert.NotNull(eventSystem);

            var raycaster = canvasObject.GetComponent<GraphicRaycaster>();
            Assert.NotNull(raycaster);

            var rect = button.GetComponent<RectTransform>();
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            var center = (corners[0] + corners[2]) * 0.5f;
            var screenPosition = RectTransformUtility.WorldToScreenPoint(null, center);

            var eventData = new PointerEventData(eventSystem)
            {
                position = screenPosition,
                button = PointerEventData.InputButton.Left,
            };
            var results = new List<RaycastResult>();
            raycaster.Raycast(eventData, results);

            Assert.That(results, Has.Some.Matches<RaycastResult>(
                hit => hit.gameObject == button.gameObject || hit.gameObject.transform.IsChildOf(button.transform)));

            LastPointerEventData = eventData;
            return results[0].gameObject;
        }

        public static GameObject RaycastButtonThroughEventSystem(Button button)
        {
            var eventSystem = EventSystem.current;
            Assert.NotNull(eventSystem);
            Assert.NotNull(button);

            var rect = button.GetComponent<RectTransform>();
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            var center = (corners[0] + corners[2]) * 0.5f;
            var screenPosition = RectTransformUtility.WorldToScreenPoint(null, center);

            var eventData = new PointerEventData(eventSystem)
            {
                position = screenPosition,
                button = PointerEventData.InputButton.Left,
            };
            var results = new List<RaycastResult>();
            eventSystem.RaycastAll(eventData, results);

            Assert.That(results, Is.Not.Empty);
            Assert.That(results[0].gameObject == button.gameObject ||
                        results[0].gameObject.transform.IsChildOf(button.transform),
                        $"Expected {button.name} to be the top global raycast target, but hit {results[0].gameObject.name}.");

            LastPointerEventData = eventData;
            return results[0].gameObject;
        }

        public static void EnsureEventSystem(string name)
        {
            if (EventSystem.current != null) return;
            var eventSystem = new GameObject(name);
            eventSystem.AddComponent<EventSystem>();
        }

        public static void DestroyByName(string objectName)
        {
            var targets = new List<GameObject>();
            foreach (var transform in Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None))
            {
                if (transform.name == objectName)
                    targets.Add(transform.gameObject);
            }

            foreach (var target in targets)
            {
                if (target != null)
                    Object.DestroyImmediate(target);
            }
        }

        private static PointerEventData LastPointerEventData { get; set; }
    }
}
