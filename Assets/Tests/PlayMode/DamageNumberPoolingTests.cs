using System.Collections;
using System.Reflection;
using Match3.Core;
using Match3.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

namespace Match3.Tests
{
    public class DamageNumberPoolingTests
    {
        [TearDown]
        public void TearDown()
        {
            EventBus.Clear();
            UiSmokeTestDriver.DestroyByName("DamageNumberPoolingHost");
        }

        [UnityTest]
        public IEnumerator DamageNumbersReusePooledTextInstances()
        {
            EventBus.Clear();

            var host = new GameObject("DamageNumberPoolingHost");
            host.SetActive(false);
            host.AddComponent<RectTransform>();
            var canvas = host.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var ui = host.AddComponent<DamageNumberUI>();
            var prefab = CreateText(host.transform, "DamageTextPrefab");
            prefab.gameObject.SetActive(false);
            var enemyAnchor = CreateRect(host.transform, "EnemyAnchor");
            var playerAnchor = CreateRect(host.transform, "PlayerAnchor");

            SetPrivateField(ui, "_damageTextPrefab", prefab);
            SetPrivateField(ui, "_enemyAnchor", enemyAnchor);
            SetPrivateField(ui, "_playerAnchor", playerAnchor);
            SetPrivateField(ui, "_duration", 0.01f);

            host.SetActive(true);
            yield return null;

            EventBus.Emit(new DamageEvent { Amount = 3, IsToPlayer = false });
            yield return null;

            var first = ActiveTextUnder(enemyAnchor);
            Assert.NotNull(first);
            Assert.AreEqual("3", first.text);

            yield return new WaitForSeconds(0.04f);
            yield return null;

            Assert.IsFalse(first.gameObject.activeSelf);
            Assert.AreEqual("DamageTextPool", first.transform.parent.name);

            EventBus.Emit(new DamageEvent { Amount = 5, IsToPlayer = false });
            yield return null;

            var second = ActiveTextUnder(enemyAnchor);
            Assert.AreSame(first, second);
            Assert.AreEqual("5", second.text);
        }

        private static RectTransform CreateRect(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.AddComponent<RectTransform>();
        }

        private static TextMeshProUGUI CreateText(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            return go.AddComponent<TextMeshProUGUI>();
        }

        private static TMP_Text ActiveTextUnder(RectTransform parent)
        {
            var texts = parent.GetComponentsInChildren<TMP_Text>(false);
            Assert.AreEqual(1, texts.Length);
            return texts[0];
        }

        private static void SetPrivateField<T>(object target, string name, T value)
        {
            var field = target.GetType().GetField(
                name,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field, $"Missing private field {name}");
            field.SetValue(target, value);
        }
    }
}
