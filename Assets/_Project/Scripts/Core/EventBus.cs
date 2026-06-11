using System;
using System.Collections.Generic;
using UnityEngine;

namespace Match3.Core
{
    public static class EventBus
    {
        private static readonly Dictionary<Type, Delegate> _handlers = new();

        public static void Subscribe<T>(Action<T> handler)
        {
            var type = typeof(T);
            _handlers[type] = _handlers.TryGetValue(type, out var existing)
                ? Delegate.Combine(existing, handler)
                : handler;
        }

        public static void Unsubscribe<T>(Action<T> handler)
        {
            var type = typeof(T);
            if (!_handlers.TryGetValue(type, out var existing)) return;

            var updated = Delegate.Remove(existing, handler);
            if (updated == null) _handlers.Remove(type);
            else _handlers[type] = updated;
        }

        public static void Emit<T>(T evt)
        {
            if (!_handlers.TryGetValue(typeof(T), out var handler))
                return;

            foreach (var subscriber in handler.GetInvocationList())
            {
                try
                {
                    ((Action<T>)subscriber).Invoke(evt);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[EventBus] Subscriber exception. event={typeof(T).Name}, subscriber={subscriber.Method.DeclaringType?.FullName}.{subscriber.Method.Name}");
                    Debug.LogException(ex);
                }
            }
        }

        public static void Clear() => _handlers.Clear();
    }

    public static class GameplaySettings
    {
        private const string HapticsEnabledKey = "settings.haptics.enabled";

        public static bool HapticsEnabled
        {
            get => PlayerPrefs.GetInt(HapticsEnabledKey, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(HapticsEnabledKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static bool ToggleHaptics()
        {
            HapticsEnabled = !HapticsEnabled;
            return HapticsEnabled;
        }
    }
}
