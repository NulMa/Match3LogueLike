using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Match3.Core;
using Match3.Data;
using Match3.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Match3.Tests
{
    public class PlayerStatusPanelTests
    {
        [TearDown]
        public void TearDown()
        {
            EventBus.Clear();
            LocalizationManager.SetLanguage("en");
            DestroyIfFound("PlayerHudStatusTestHost");
            DestroyIfFound("PlayerHudTooltipTestHost");
            DestroyIfFound("EnemyHudFallbackNameTestHost");
            DestroyIfFound("EnemyHudPortraitTestHost");
        }

        [UnityTest]
        public IEnumerator PlayerStatusEventRebuildsDebuffIconsAndClearsWhenEmpty()
        {
            EventBus.Clear();
            LocalizationManager.SetLanguage("en");

            CreateHud(out var statusRoot, out _);

            EventBus.Emit(new PlayerStatusChangedEvent
            {
                PoisonStacks = 3,
                PoisonDmgPerStack = 2,
                WeaknessPercent = 25,
                WeaknessDuration = 2,
                SkillCostBonus = 1,
                SkillCostDuration = 3,
            });

            yield return null;

            Assert.AreEqual(3, statusRoot.childCount);
            AssertStatusIcon(statusRoot, StatusEffectType.Poison, "3");
            AssertStatusIcon(statusRoot, StatusEffectType.Weakness, "2");
            AssertStatusIcon(statusRoot, StatusEffectType.SkillCostUp, "3");

            EventBus.Emit(new PlayerStatusChangedEvent());

            yield return null;

            Assert.AreEqual(0, statusRoot.childCount);
        }

        [UnityTest]
        public IEnumerator StatusIconShowsLocalizedTooltipFromEventData()
        {
            EventBus.Clear();
            LocalizationManager.SetLanguage("en");

            CreateHud(out var statusRoot, out var tooltip);

            EventBus.Emit(new PlayerStatusChangedEvent
            {
                PoisonStacks = 4,
                PoisonDmgPerStack = 5,
            });

            yield return null;

            var poison = statusRoot.Find(StatusEffectType.Poison.ToString());
            Assert.NotNull(poison);

            var trigger = poison.GetComponent<EventTrigger>();
            Assert.NotNull(trigger);
            InvokeTrigger(trigger, EventTriggerType.PointerEnter);

            Assert.AreEqual("Poison", tooltip.Title.text);
            Assert.That(tooltip.Body.text, Does.Contain("4 stacks"));
            Assert.That(tooltip.Body.text, Does.Contain("5 dmg/stack"));
            Assert.AreEqual(1f, tooltip.CanvasGroup.alpha);

            InvokeTrigger(trigger, EventTriggerType.PointerExit);

            Assert.AreEqual(0f, tooltip.CanvasGroup.alpha);
        }

        [UnityTest]
        public IEnumerator HpAndShieldEventsUpdateHudUntilDisabled()
        {
            EventBus.Clear();
            LocalizationManager.SetLanguage("en");

            var hud = CreateHud(out _, out _, out var hpBar, out var hpText, out var shieldText);

            EventBus.Emit(new CombatStartedEvent
            {
                PlayerMaxHp = 50,
                PlayerCurrentHp = 35,
                PlayerShield = 7,
            });

            yield return null;

            Assert.AreEqual(50, hpBar.maxValue);
            Assert.AreEqual(35, hpBar.value);
            Assert.AreEqual("35/50", hpText.text);
            Assert.AreEqual("[7]", shieldText.text);

            EventBus.Emit(new PlayerHpChangedEvent
            {
                CurrentHp = 29,
                MaxHp = 50,
                Shield = 0,
            });

            yield return null;

            Assert.AreEqual(29, hpBar.value);
            Assert.AreEqual("29/50", hpText.text);
            Assert.AreEqual(string.Empty, shieldText.text);

            hud.gameObject.SetActive(false);
            EventBus.Emit(new PlayerHpChangedEvent
            {
                CurrentHp = 10,
                MaxHp = 50,
                Shield = 4,
            });

            yield return null;

            Assert.AreEqual(29, hpBar.value);
            Assert.AreEqual("29/50", hpText.text);
            Assert.AreEqual(string.Empty, shieldText.text);
        }

        [Test]
        public void EnemyHudUsesLocalizedFallbackForMissingEnemyName()
        {
            EventBus.Clear();
            LocalizationManager.SetLanguage("en");

            var host = new GameObject("EnemyHudFallbackNameTestHost");
            host.AddComponent<RectTransform>();
            var hud = host.AddComponent<EnemyHUDUI>();
            var hpBar = CreateChild(host.transform, "EnemyHpBar").AddComponent<Slider>();
            var nameText = CreateLabel(host.transform, "EnemyNameText");
            var hpText = CreateLabel(host.transform, "EnemyHpText");

            SetPrivateField(hud, "_hpBar", hpBar);
            SetPrivateField(hud, "_hpText", hpText);
            SetPrivateField(hud, "_nameText", nameText);

            EventBus.Emit(new CombatStartedEvent
            {
                EnemyMaxHp = 20,
                EnemyCurrentHp = 20,
                EnemyName = string.Empty,
            });

            Assert.AreEqual("Unknown Enemy", nameText.text);
        }

        [Test]
        public void EnemyHudShowsDefaultPortraitWhenEnemySpriteMissing()
        {
            EventBus.Clear();
            LocalizationManager.SetLanguage("en");

            var host = new GameObject("EnemyHudPortraitTestHost");
            host.AddComponent<RectTransform>();
            var hud = host.AddComponent<EnemyHUDUI>();
            var hpBar = CreateChild(host.transform, "EnemyHpBar").AddComponent<Slider>();
            var nameText = CreateLabel(host.transform, "EnemyNameText");
            var hpText = CreateLabel(host.transform, "EnemyHpText");

            SetPrivateField(hud, "_hpBar", hpBar);
            SetPrivateField(hud, "_hpText", hpText);
            SetPrivateField(hud, "_nameText", nameText);

            EventBus.Emit(new CombatStartedEvent
            {
                EnemyMaxHp = 20,
                EnemyCurrentHp = 20,
                EnemyName = "Training Dummy",
                EnemySprite = null,
            });

            var portraitTransform = host.transform.Find("EnemyPortrait");
            Assert.NotNull(portraitTransform);
            var portrait = portraitTransform.GetComponent<Image>();
            Assert.NotNull(portrait);
            Assert.IsTrue(portrait.enabled);
            Assert.NotNull(portrait.sprite);
            Assert.AreEqual("EnemyPortrait", portrait.gameObject.name);
            Assert.Greater(portrait.color.a, 0.9f);
            Assert.NotNull(portrait.GetComponent<Outline>());

            var rect = portrait.GetComponent<RectTransform>();
            Assert.NotNull(rect);
            Assert.AreEqual(new Vector2(144f, 144f), rect.sizeDelta);
            Assert.AreEqual(new Vector2(0.5f, 0.5f), rect.pivot);
            Assert.AreEqual(new Vector2(0f, -470f), rect.anchoredPosition);
        }

        [Test]
        public void EnemyHudUsesCombatStartedEnemySpriteWhenProvided()
        {
            EventBus.Clear();
            LocalizationManager.SetLanguage("en");

            var host = new GameObject("EnemyHudPortraitTestHost");
            host.AddComponent<RectTransform>();
            var hud = host.AddComponent<EnemyHUDUI>();
            var hpBar = CreateChild(host.transform, "EnemyHpBar").AddComponent<Slider>();
            var nameText = CreateLabel(host.transform, "EnemyNameText");
            var hpText = CreateLabel(host.transform, "EnemyHpText");
            var sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.one * 0.5f);

            SetPrivateField(hud, "_hpBar", hpBar);
            SetPrivateField(hud, "_hpText", hpText);
            SetPrivateField(hud, "_nameText", nameText);

            EventBus.Emit(new CombatStartedEvent
            {
                EnemyMaxHp = 20,
                EnemyCurrentHp = 20,
                EnemyName = "Sprite Enemy",
                EnemySprite = sprite,
            });

            var portraitTransform = host.transform.Find("EnemyPortrait");
            Assert.NotNull(portraitTransform);
            var portrait = portraitTransform.GetComponent<Image>();
            Assert.NotNull(portrait);
            Assert.AreSame(sprite, portrait.sprite);
            Assert.AreEqual(Color.white, portrait.color);

            Object.DestroyImmediate(sprite);
        }

        private static PlayerHUDUI CreateHud(out Transform statusRoot, out TooltipProbe tooltip)
            => CreateHud(out statusRoot, out tooltip, out _, out _, out _);

        private static PlayerHUDUI CreateHud(
            out Transform statusRoot,
            out TooltipProbe tooltip,
            out Slider hpBar,
            out TextMeshProUGUI hpText,
            out TextMeshProUGUI shieldText)
        {
            var host = new GameObject("PlayerHudStatusTestHost");
            host.AddComponent<RectTransform>();
            var hud = host.AddComponent<PlayerHUDUI>();

            hpBar = CreateChild(host.transform, "HpBar").AddComponent<Slider>();
            hpText = CreateLabel(host.transform, "HpText");
            shieldText = CreateLabel(host.transform, "ShieldText");
            statusRoot = CreateChild(host.transform, "StatusRoot").transform;
            tooltip = CreateTooltip();

            SetPrivateField(hud, "_hpBar", hpBar);
            SetPrivateField(hud, "_hpText", hpText);
            SetPrivateField(hud, "_shieldText", shieldText);
            SetPrivateField(hud, "_statusRoot", statusRoot);
            SetPrivateField(hud, "_tooltip", tooltip.UI);

            return hud;
        }

        private static TooltipProbe CreateTooltip()
        {
            var host = new GameObject("PlayerHudTooltipTestHost");
            host.AddComponent<RectTransform>();
            var canvasGroup = host.AddComponent<CanvasGroup>();
            var ui = host.AddComponent<InfoTooltipUI>();
            var title = CreateLabel(host.transform, "Title");
            var body = CreateLabel(host.transform, "Body");

            SetPrivateField(ui, "_titleText", title);
            SetPrivateField(ui, "_bodyText", body);

            return new TooltipProbe(ui, title, body, canvasGroup);
        }

        private static GameObject CreateChild(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            return go;
        }

        private static TextMeshProUGUI CreateLabel(Transform parent, string name)
        {
            var label = CreateChild(parent, name);
            return label.AddComponent<TextMeshProUGUI>();
        }

        private static void AssertStatusIcon(Transform statusRoot, StatusEffectType type, string expectedBadge)
        {
            var icon = statusRoot.Find(type.ToString());
            Assert.NotNull(icon, $"Missing {type} icon");

            var badge = icon.Find("CountBadge");
            Assert.NotNull(badge, $"Missing {type} count badge");

            var count = badge.GetComponentInChildren<TextMeshProUGUI>(true);
            Assert.NotNull(count, $"Missing {type} count text");
            Assert.AreEqual(expectedBadge, count.text);
        }

        private static void InvokeTrigger(EventTrigger trigger, EventTriggerType type)
        {
            foreach (var entry in trigger.triggers)
            {
                if (entry.eventID == type)
                {
                    entry.callback.Invoke(null);
                    return;
                }
            }

            Assert.Fail($"Missing {type} trigger");
        }

        private static void SetPrivateField<T>(object target, string name, T value)
        {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field, $"Missing private field {name}");
            field.SetValue(target, value);
        }

        private static void DestroyIfFound(string name)
        {
            var targets = new List<GameObject>();
            foreach (var transform in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (transform.name == name)
                    targets.Add(transform.gameObject);
            }

            foreach (var target in targets)
            {
                if (target != null)
                    Object.DestroyImmediate(target);
            }
        }

        public readonly struct TooltipProbe
        {
            public TooltipProbe(InfoTooltipUI ui, TextMeshProUGUI title, TextMeshProUGUI body, CanvasGroup canvasGroup)
            {
                UI = ui;
                Title = title;
                Body = body;
                CanvasGroup = canvasGroup;
            }

            public InfoTooltipUI UI { get; }
            public TextMeshProUGUI Title { get; }
            public TextMeshProUGUI Body { get; }
            public CanvasGroup CanvasGroup { get; }
        }
    }
}
