using System.Collections;
using Match3.Core;
using Match3.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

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

        private static void CreateMapScreenHost()
        {
            var host = new GameObject("MapScreenEventSystemTestHost");
            host.AddComponent<MapScreenUI>();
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
        }
    }
}
