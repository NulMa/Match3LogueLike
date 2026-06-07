using System.Collections;
using System.Reflection;
using Match3.Combat;
using Match3.Core;
using Match3.Data;
using Match3.Roguelike;
using Match3.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Match3.Tests
{
    public class MapScreenEventSystemTests
    {
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            CleanupObjects();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            CleanupObjects();
            yield return null;
        }

        [UnityTest]
        public IEnumerator MapScreenCreatesOnlyOneSceneScopedEventSystemWhenMissing()
        {
            CreateMapScreenHost();

            yield return null;

            var systems = Object.FindObjectsByType<EventSystem>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

            Assert.AreEqual(1, systems.Length);
            Assert.AreEqual("MapEventSystem", systems[0].gameObject.name);
            Assert.AreEqual(SceneManager.GetActiveScene(), systems[0].gameObject.scene);
        }

        [UnityTest]
        public IEnumerator MapScreenCanvasIsSceneScopedWhenCreated()
        {
            CreateMapScreenHost();

            yield return null;

            var canvas = UiSmokeTestDriver.FindByName("MapCanvas");
            Assert.NotNull(canvas);
            Assert.AreEqual(SceneManager.GetActiveScene(), canvas.scene);
        }

        [UnityTest]
        public IEnumerator MapScreenDoesNotCreateDuplicateEventSystemWhenSceneAlreadyHasOne()
        {
            var existing = new GameObject("ExistingEventSystem");
            existing.AddComponent<EventSystem>();

            yield return null;

            CreateMapScreenHost();

            yield return null;

            var systems = Object.FindObjectsByType<EventSystem>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

            Assert.AreEqual(1, systems.Length);
            Assert.AreSame(existing, systems[0].gameObject);
        }

        [UnityTest]
        public IEnumerator MapScreenNewRunButtonReceivesGlobalRaycastClick()
        {
            LocalizationManager.SetLanguage("en");
            CreateMapScreenHost();

            yield return null;

            var canvas = UiSmokeTestDriver.FindByName("MapCanvas");
            Assert.NotNull(canvas);

            var newRunButton = UiSmokeTestDriver.FindButtonByText(
                canvas,
                LocalizationManager.Get("map.new_run"));
            Assert.NotNull(newRunButton);
            Assert.IsTrue(newRunButton.interactable);

            int clickCount = 0;
            newRunButton.onClick.AddListener(() => clickCount++);

            UiSmokeTestDriver.ClickThroughEventSystem(newRunButton);

            Assert.AreEqual(1, clickCount);
        }

        [UnityTest]
        public IEnumerator MapNodesExposeReadableTypeLabelsAndAvailableOutline()
        {
            EventBus.Clear();
            SaveManager.DeleteSave();
            LocalizationManager.SetLanguage("en");
            RunManager.StartRun(maxHp: 80, seed: 20260601);

            var node = FirstAvailableNode();
            node.Type = NodeType.Shop;

            var map = CreateMapScreenHost();
            map.Show();

            yield return null;

            var nodeObject = UiSmokeTestDriver.FindByName($"Node_{node.Row}_{node.Col}");
            Assert.NotNull(nodeObject);

            var label = FindChildText(nodeObject, "TypeLabel");
            Assert.NotNull(label);
            Assert.AreEqual(LocalizationManager.Get("map.node.shop"), label.text);
            Assert.AreEqual(TextAlignmentOptions.Center, label.alignment);
            Assert.IsFalse(label.raycastTarget);

            var outline = nodeObject.GetComponent<UnityEngine.UI.Outline>();
            Assert.NotNull(outline);
            Assert.IsTrue(outline.enabled);
        }

        [UnityTest]
        public IEnumerator MapNodesUseConfiguredIconWhenAvailable()
        {
            EventBus.Clear();
            SaveManager.DeleteSave();
            LocalizationManager.SetLanguage("en");
            RunManager.StartRun(maxHp: 80, seed: 20260602);

            var node = FirstAvailableNode();
            node.Type = NodeType.Shop;

            var icon = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.one * 0.5f);
            var config = ScriptableObject.CreateInstance<MapNodeConfig>();
            config.Visuals = new[]
            {
                new MapNodeConfig.NodeVisual
                {
                    Type = NodeType.Shop,
                    Color = Color.blue,
                    Icon = icon
                }
            };

            var map = CreateMapScreenHost();
            SetNodeConfig(map, config);
            map.Show();

            yield return null;

            var nodeObject = UiSmokeTestDriver.FindByName($"Node_{node.Row}_{node.Col}");
            Assert.NotNull(nodeObject);

            var iconImage = FindChildImage(nodeObject, "NodeIcon");
            Assert.NotNull(iconImage);
            Assert.IsTrue(iconImage.gameObject.activeSelf);
            Assert.AreSame(icon, iconImage.sprite);

            var label = FindChildText(nodeObject, "TypeLabel");
            Assert.NotNull(label);
            Assert.AreEqual(string.Empty, label.text);

            Object.DestroyImmediate(config);
            Object.DestroyImmediate(icon);
        }

        private static MapScreenUI CreateMapScreenHost()
        {
            var host = new GameObject("MapScreenEventSystemTestHost");
            return host.AddComponent<MapScreenUI>();
        }

        private static MapNode FirstAvailableNode()
        {
            foreach (var node in RunManager.AvailableNodes)
                return node;
            Assert.Fail("Run has no available node.");
            return null;
        }

        private static TMP_Text FindChildText(GameObject root, string name)
        {
            foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
                if (text.gameObject.name == name)
                    return text;
            return null;
        }

        private static Image FindChildImage(GameObject root, string name)
        {
            foreach (var image in root.GetComponentsInChildren<Image>(true))
                if (image.gameObject.name == name)
                    return image;
            return null;
        }

        private static void SetNodeConfig(MapScreenUI map, MapNodeConfig config)
        {
            typeof(MapScreenUI)
                .GetField("_nodeConfig", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(map, config);
        }

        private static void DestroyByName(string objectName)
        {
            var targets = new System.Collections.Generic.List<GameObject>();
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

        private static void DestroyEventSystems()
        {
            var targets = new System.Collections.Generic.List<GameObject>();
            foreach (var eventSystem in Object.FindObjectsByType<EventSystem>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None))
            {
                if (eventSystem != null)
                    targets.Add(eventSystem.gameObject);
            }

            foreach (var target in targets)
            {
                if (target != null)
                    Object.DestroyImmediate(target);
            }
        }

        private static void CleanupObjects()
        {
            DestroyByName("MapScreenEventSystemTestHost");
            DestroyByName("MapCanvas");
            DestroyByName("MapEventSystem");
            DestroyByName("ExistingEventSystem");
            DestroyEventSystems();
            SaveManager.DeleteSave();
            RunState.Clear();
        }
    }
}
