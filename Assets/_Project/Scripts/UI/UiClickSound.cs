using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Game.Core;
using Game.Gameplay;

namespace Game.UI
{
    /// <summary>
    /// Gives every button the UI click. Buttons that live in a scene are picked up when it loads;
    /// code that creates a button at runtime calls <see cref="Attach"/> itself.
    /// </summary>
    public static class UiClickSound
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Initialize()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var button in root.GetComponentsInChildren<Button>(true))
                    Attach(button);
            }
        }

        public static void Attach(Button button)
        {
            button.onClick.RemoveListener(Play);
            button.onClick.AddListener(Play);
        }

        static void Play()
        {
            if (ServiceLocator.TryGet<AudioManager>(out var audio))
                audio.PlayUiClick();
        }
    }
}
