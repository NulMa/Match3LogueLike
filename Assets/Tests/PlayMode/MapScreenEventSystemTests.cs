using System.Collections;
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
        [TearDown]
        public void TearDown()
        {
            DestroyByName("MapScreenEventSystemTestHost");
            DestroyByName("MapCanvas");
            DestroyByName("MapEventSystem");
            DestroyByName("ExistingEventSystem");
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

        private static void CreateMapScreenHost()
        {
            var host = new GameObject("MapScreenEventSystemTestHost");
            host.AddComponent<MapScreenUI>();
        }

        private static void DestroyByName(string objectName)
        {
            foreach (var transform in Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None))
            {
                if (transform.name == objectName)
                    Object.DestroyImmediate(transform.gameObject);
            }
        }
    }
}
