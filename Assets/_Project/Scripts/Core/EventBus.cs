using System;
using System.Collections.Generic;

namespace Game.Core
{
    public static class EventBus
    {
        static readonly Dictionary<Type, Delegate> events = new Dictionary<Type, Delegate>();

        public static void Subscribe<T>(Action<T> handler)
        {
            var type = typeof(T);
            events[type] = events.TryGetValue(type, out var existing)
                ? Delegate.Combine(existing, handler)
                : handler;
        }

        public static void Unsubscribe<T>(Action<T> handler)
        {
            var type = typeof(T);
            if (!events.TryGetValue(type, out var existing)) return;

            var combined = Delegate.Remove(existing, handler);
            if (combined == null)
                events.Remove(type);
            else
                events[type] = combined;
        }

        public static void Publish<T>(T eventData)
        {
            if (events.TryGetValue(typeof(T), out var existing))
                ((Action<T>)existing)?.Invoke(eventData);
        }

        public static void Clear()
        {
            events.Clear();
        }
    }
}
