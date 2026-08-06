using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Core
{
    public class SceneLoader
    {
        sealed class SceneRequest
        {
            public bool desiredLoaded;
            public bool loading;
            public bool unloading;
            public readonly List<System.Action> loadedCallbacks = new List<System.Action>();
            public readonly List<System.Action> unloadedCallbacks = new List<System.Action>();
        }

        readonly Dictionary<string, SceneRequest> sceneRequests = new Dictionary<string, SceneRequest>();

        public void LoadAdditive(string sceneName, System.Action onLoaded = null)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
            {
                Debug.LogError("[SceneLoader] Cannot load a scene with an empty name.");
                return;
            }

            var request = GetOrCreateRequest(sceneName);
            request.desiredLoaded = true;
            if (onLoaded != null)
                request.loadedCallbacks.Add(onLoaded);

            Reconcile(sceneName, request);
        }

        public void Unload(string sceneName, System.Action onUnloaded = null)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
            {
                Debug.LogError("[SceneLoader] Cannot unload a scene with an empty name.");
                return;
            }

            var request = GetOrCreateRequest(sceneName);
            request.desiredLoaded = false;
            if (onUnloaded != null)
                request.unloadedCallbacks.Add(onUnloaded);

            Reconcile(sceneName, request);
        }

        public bool IsLoaded(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName)) return false;
            var scene = SceneManager.GetSceneByName(sceneName);
            return scene.IsValid() && scene.isLoaded;
        }

        SceneRequest GetOrCreateRequest(string sceneName)
        {
            if (!sceneRequests.TryGetValue(sceneName, out var request))
            {
                request = new SceneRequest();
                sceneRequests.Add(sceneName, request);
            }

            return request;
        }

        void Reconcile(string sceneName, SceneRequest request)
        {
            if (request.loading || request.unloading) return;

            var scene = SceneManager.GetSceneByName(sceneName);
            bool isLoaded = scene.IsValid() && scene.isLoaded;

            if (request.desiredLoaded)
            {
                if (isLoaded)
                {
                    InvokeCallbacks(request.loadedCallbacks);
                    return;
                }

                StartLoad(sceneName, request);
                return;
            }

            if (!isLoaded)
            {
                InvokeCallbacks(request.unloadedCallbacks);
                CleanupIfIdle(sceneName, request);
                return;
            }

            StartUnload(sceneName, request);
        }

        void StartLoad(string sceneName, SceneRequest request)
        {
            try
            {
                var operation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
                if (operation == null)
                    throw new System.InvalidOperationException($"Unity did not create a load operation for '{sceneName}'.");

                request.loading = true;
                operation.completed += _ =>
                {
                    request.loading = false;
                    var scene = SceneManager.GetSceneByName(sceneName);
                    if (scene.IsValid() && scene.isLoaded)
                    {
                        Debug.Log($"[SceneLoader] Loaded '{sceneName}'.");
                        InvokeCallbacks(request.loadedCallbacks);
                    }
                    else
                    {
                        request.desiredLoaded = false;
                        request.loadedCallbacks.Clear();
                        Debug.LogError($"[SceneLoader] Load operation completed but '{sceneName}' is not loaded.");
                    }

                    Reconcile(sceneName, request);
                };
            }
            catch (System.Exception exception)
            {
                request.loading = false;
                request.desiredLoaded = false;
                request.loadedCallbacks.Clear();
                Debug.LogException(exception);
                CleanupIfIdle(sceneName, request);
            }
        }

        void StartUnload(string sceneName, SceneRequest request)
        {
            try
            {
                var operation = SceneManager.UnloadSceneAsync(sceneName);
                if (operation == null)
                    throw new System.InvalidOperationException($"Unity did not create an unload operation for '{sceneName}'.");

                request.unloading = true;
                operation.completed += _ =>
                {
                    request.unloading = false;
                    var scene = SceneManager.GetSceneByName(sceneName);
                    if (!scene.IsValid() || !scene.isLoaded)
                    {
                        Debug.Log($"[SceneLoader] Unloaded '{sceneName}'.");
                        InvokeCallbacks(request.unloadedCallbacks);
                    }
                    else
                    {
                        request.desiredLoaded = true;
                        request.unloadedCallbacks.Clear();
                        Debug.LogError($"[SceneLoader] Unload operation completed but '{sceneName}' is still loaded.");
                    }

                    Reconcile(sceneName, request);
                    CleanupIfIdle(sceneName, request);
                };
            }
            catch (System.Exception exception)
            {
                request.unloading = false;
                request.desiredLoaded = true;
                request.unloadedCallbacks.Clear();
                Debug.LogException(exception);
            }
        }

        void CleanupIfIdle(string sceneName, SceneRequest request)
        {
            if (request.loading || request.unloading || request.desiredLoaded) return;
            if (request.loadedCallbacks.Count != 0 || request.unloadedCallbacks.Count != 0) return;

            var scene = SceneManager.GetSceneByName(sceneName);
            if (!scene.IsValid() || !scene.isLoaded)
                sceneRequests.Remove(sceneName);
        }

        static void InvokeCallbacks(List<System.Action> callbacks)
        {
            if (callbacks.Count == 0) return;

            var pending = callbacks.ToArray();
            callbacks.Clear();
            foreach (var callback in pending)
            {
                try
                {
                    callback?.Invoke();
                }
                catch (System.Exception exception)
                {
                    Debug.LogException(exception);
                }
            }
        }
    }
}
