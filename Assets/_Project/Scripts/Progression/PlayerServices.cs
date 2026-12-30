using UnityEngine;
using Game.Core;

namespace Game.Gameplay
{
    /// <summary>
    /// Fallback for scenes opened without Bootstrap, which normally registers the save, progression
    /// and economy services. Creates only the ones that are missing.
    /// </summary>
    public static class PlayerServices
    {
        public static void EnsureRegistered()
        {
            // First, because progression reads the save as soon as it is created.
            if (!ServiceLocator.TryGet<SaveSystem>(out _))
                ServiceLocator.Register(new SaveSystem());

            EnsureManager<ProgressionManager>();
            EnsureManager<EconomyManager>();
        }

        /// <summary>The managers register themselves on Awake.</summary>
        static void EnsureManager<T>() where T : MonoBehaviour
        {
            if (!ServiceLocator.TryGet<T>(out _))
                new GameObject($"{typeof(T).Name} (Fallback)").AddComponent<T>();
        }
    }
}
