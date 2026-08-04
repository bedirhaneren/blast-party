using System;
using System.Collections.Generic;

namespace Game.Core
{
    public static class ServiceLocator
    {
        static readonly Dictionary<Type, object> services = new Dictionary<Type, object>();

        public static void Register<T>(T service)
        {
            services[typeof(T)] = service;
        }

        public static void Unregister<T>()
        {
            services.Remove(typeof(T));
        }

        public static T Get<T>()
        {
            if (services.TryGetValue(typeof(T), out var service))
                return (T)service;

            throw new InvalidOperationException($"Service of type {typeof(T)} is not registered.");
        }

        public static bool TryGet<T>(out T service)
        {
            if (services.TryGetValue(typeof(T), out var raw))
            {
                service = (T)raw;
                return true;
            }

            service = default;
            return false;
        }

        public static void Clear()
        {
            services.Clear();
        }
    }
}
