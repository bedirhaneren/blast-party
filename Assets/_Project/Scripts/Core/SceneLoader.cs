using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Core
{
    public class SceneLoader
    {
        readonly HashSet<string> loadedScenes = new HashSet<string>();

        public void LoadAdditive(string sceneName, System.Action onLoaded = null)
        {
            if (loadedScenes.Contains(sceneName))
            {
                onLoaded?.Invoke();
                return;
            }

            var operation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
            operation.completed += _ =>
            {
                loadedScenes.Add(sceneName);
                Debug.Log($"[SceneLoader] Loaded '{sceneName}'.");
                onLoaded?.Invoke();
            };
        }

        public void Unload(string sceneName, System.Action onUnloaded = null)
        {
            if (!loadedScenes.Contains(sceneName))
            {
                onUnloaded?.Invoke();
                return;
            }

            var operation = SceneManager.UnloadSceneAsync(sceneName);
            operation.completed += _ =>
            {
                loadedScenes.Remove(sceneName);
                Debug.Log($"[SceneLoader] Unloaded '{sceneName}'.");
                onUnloaded?.Invoke();
            };
        }

        public bool IsLoaded(string sceneName) => loadedScenes.Contains(sceneName);
    }
}
