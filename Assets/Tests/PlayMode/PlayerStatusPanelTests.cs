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
            DestroyIfFound("EnemyHudAsciiBloomCanvas");
            DestroyIfFound("EnemyHudIntentTestHost");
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
        public IEnumerator PlayerProjectedColorSealTicksDownAndClearsOnTurnEnd()
        {
            EventBus.Clear();
            LocalizationManager.SetLanguage("en");

            CreateHud(out var statusRoot, out _);

            EventBus.Emit(new StatusEffectEvent
            {
                Type = StatusEffectType.ColorSeal,
                Stacks = 2,
                IsToPlayer = true,
            });

            yield return null;

            AssertStatusIcon(statusRoot, StatusEffectType.ColorSeal, "2");

            EventBus.Emit(new TurnEndedEvent());

            yield return null;

            AssertStatusIconWithoutBadge(statusRoot, StatusEffectType.ColorSeal);

            EventBus.Emit(new TurnEndedEvent());

            yield return null;

            Assert.IsNull(statusRoot.Find(StatusEffectType.ColorSeal.ToString()));
        }

        [UnityTest]
        public IEnumerator PlayerProjectedColorFloodClearsOnNextTurnEnd()
        {
            EventBus.Clear();
            LocalizationManager.SetLanguage("en");

            CreateHud(out var statusRoot, out _);

            EventBus.Emit(new StatusEffectEvent
            {
                Type = StatusEffectType.ColorFlood,
                Stacks = 4,
                IsToPlayer = true,
            });

            yield return null;

            AssertStatusIcon(statusRoot, StatusEffectType.ColorFlood, "4");

            EventBus.Emit(new TurnEndedEvent());

            yield return null;

            Assert.IsNull(statusRoot.Find(StatusEffectType.ColorFlood.ToString()));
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

        [UnityTest]
        public IEnumerator EnemyHudUsesAsciiPortraitWhenResourceExists()
        {
            EventBus.Clear();
            LocalizationManager.SetLanguage("en");

            var host = new GameObject("EnemyHudPortraitTestHost");
            host.AddComponent<RectTransform>();
            var hud = host.AddComponent<EnemyHUDUI>();
            var hpBar = CreateChild(host.transform, "EnemyHpBar").AddComponent<Slider>();
            var nameText = CreateLabel(host.transform, "EnemyNameText");
            var hpText = CreateLabel(host.transform, "EnemyHpText");
            var bloomCanvas = CreateChild(null, "EnemyHudAsciiBloomCanvas");
            var bloomCanvasRect = bloomCanvas.GetComponent<RectTransform>();
            bloomCanvas.AddComponent<Canvas>();
            var bloomSource = CreateLabel(bloomCanvas.transform, "AsciiPortraitBloomSource");

            SetPrivateField(hud, "_hpBar", hpBar);
            SetPrivateField(hud, "_hpText", hpText);
            SetPrivateField(hud, "_nameText", nameText);
            SetPrivateField(hud, "_asciiBloomSource", bloomSource);
            SetPrivateField(hud, "_asciiBloomCanvasRect", bloomCanvasRect);

            EventBus.Emit(new CombatStartedEvent
            {
                EnemyMaxHp = 20,
                EnemyCurrentHp = 20,
                EnemyName = "Wolf",
            });

            yield return null;
            yield return null;

            var portraitTransform = host.transform.Find("EnemyPortrait");
            Assert.NotNull(portraitTransform);
            var portrait = portraitTransform.GetComponent<Image>();
            Assert.NotNull(portrait);
            Assert.IsFalse(portrait.enabled);

            var asciiPortrait = host.transform.Find("AsciiPortrait");
            Assert.NotNull(asciiPortrait);
            Assert.IsTrue(asciiPortrait.gameObject.activeSelf);

            var asciiText = asciiPortrait.GetComponent<TextMeshProUGUI>();
            Assert.NotNull(asciiText);
            StringAssert.Contains("<color=#", asciiText.text);
            StringAssert.DoesNotContain("░", asciiText.text);
            string firstAsciiFrame = asciiText.text;
            yield return new WaitForSeconds(0.3f);
            Assert.AreNotEqual(firstAsciiFrame, asciiText.text);
            StringAssert.DoesNotContain("░", asciiText.text);

            Assert.NotNull(asciiText.fontMaterial);
            Assert.NotNull(asciiText.fontMaterial.shader);
            Assert.AreEqual("TextMeshPro/Distance Field ASCII Vertex Glow", asciiText.fontMaterial.shader.name);
            Assert.IsTrue(asciiText.fontMaterial.IsKeywordEnabled("GLOW_ON"));
            Assert.IsNull(host.transform.Find("AsciiPortraitGlow"));

            Assert.IsTrue(bloomSource.gameObject.activeSelf);
            Assert.AreEqual(asciiText.text, bloomSource.text);
            Assert.NotNull(bloomSource.fontMaterial);
            Assert.NotNull(bloomSource.fontMaterial.shader);
            Assert.AreEqual("TextMeshPro/Distance Field ASCII Vertex Glow", bloomSource.fontMaterial.shader.name);
            Assert.IsFalse(bloomSource.fontMaterial.IsKeywordEnabled("GLOW_ON"));
            Assert.That(bloomSource.fontMaterial.GetFloat("_AsciiGlowIntensity"), Is.EqualTo(0f));
            Assert.That(bloomSource.fontMaterial.GetColor("_FaceColor").a, Is.GreaterThan(0f).And.LessThan(0.01f));
            Assert.That(bloomSource.fontMaterial.GetFloat("_AsciiFaceEmissionIntensity"), Is.GreaterThan(1f));
        }

        [UnityTest]
        public IEnumerator EnemyHudShowsFloodGemColorIntentWithLocalizedTooltip()
        {
            EventBus.Clear();
            LocalizationManager.SetLanguage("en");

            var host = new GameObject("EnemyHudIntentTestHost");
            host.AddComponent<RectTransform>();
            var hud = host.AddComponent<EnemyHUDUI>();
            var intentRoot = CreateChild(host.transform, "IntentRoot").transform;
            var tooltip = CreateTooltip();
            var action = ScriptableObject.CreateInstance<EnemyActionData>();
            action.ActionType = EnemyActionType.FloodGemColor;
            action.ActionIcon = null;
            action.Value = (int)GemColor.Blue;
            action.SecondaryValue = 4;

            SetPrivateField(hud, "_intentIconsRoot", intentRoot);
            SetPrivateField(hud, "_tooltip", tooltip.UI);

            InvokePrivate(
                hud,
                "BuildIntentIcons",
                new EnemyActionData[] { action },
                0);

            yield return null;

            var icon = intentRoot.Find(EnemyActionType.FloodGemColor.ToString());
            Assert.IsNotNull(icon, $"Missing flood intent icon. childCount={intentRoot.childCount}");

            AssertHasText(icon, "FLD");

            var badgeTransform = icon.Find("Badge");
            Assert.IsNotNull(badgeTransform, "Missing flood count badge");
            var badgeText = badgeTransform.GetComponentInChildren<TextMeshProUGUI>(true);
            Assert.IsNotNull(badgeText, "Missing flood count badge TMP component");
            Assert.AreEqual("4", badgeText.text);

            var trigger = icon.GetComponent<EventTrigger>();
            Assert.IsNotNull(trigger, "Missing flood hover trigger");
            InvokeTrigger(trigger, EventTriggerType.PointerEnter);

            Assert.AreEqual("Color Flood", tooltip.Title.text);
            Assert.That(tooltip.Body.text, Does.Contain("4 gems"));

            Object.DestroyImmediate(action);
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
            if (parent != null)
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

            AssertHasText(icon, ExpectedShortStatusLabel(type));
        }

        private static void AssertStatusIconWithoutBadge(Transform statusRoot, StatusEffectType type)
        {
            var icon = statusRoot.Find(type.ToString());
            Assert.NotNull(icon, $"Missing {type} icon");
            Assert.IsNull(icon.Find("CountBadge"), $"Unexpected {type} count badge");
            AssertHasText(icon, ExpectedShortStatusLabel(type));
        }

        private static string ExpectedShortStatusLabel(StatusEffectType type) => type switch
        {
            StatusEffectType.Poison      => LocalizationManager.Get("status.short.poison"),
            StatusEffectType.Bleed       => LocalizationManager.Get("status.short.bleed"),
            StatusEffectType.Burn        => LocalizationManager.Get("status.short.burn"),
            StatusEffectType.Weakness    => LocalizationManager.Get("status.short.weakness"),
            StatusEffectType.ColorSeal   => LocalizationManager.Get("status.short.color_seal"),
            StatusEffectType.ColorFlood  => LocalizationManager.Get("status.short.color_flood"),
            StatusEffectType.SkillCostUp => LocalizationManager.Get("status.short.skill_cost_up"),
            _                            => LocalizationManager.Get("status.short.unknown"),
        };

        private static void AssertHasText(Transform root, string expectedText)
        {
            var labels = root.GetComponentsInChildren<TextMeshProUGUI>(true);
            foreach (var label in labels)
            {
                if (label.text == expectedText)
                    return;
            }

            Assert.Fail($"Missing text '{expectedText}' under {root.name}");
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

        private static void InvokePrivate(object target, string name, params object[] args)
        {
            var method = target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(method, $"Missing private method {name}");
            method.Invoke(target, args);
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
