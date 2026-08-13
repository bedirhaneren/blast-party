using System.Collections;
using UnityEngine;

namespace Game.UI
{
    public class LevelLoadingScreenUI : MonoBehaviour
    {
        public static bool IsVisible { get; private set; }

        [SerializeField] CanvasGroup canvasGroup;
        [SerializeField, Min(0f)] float fadeOutDuration = 0.3f;

        Coroutine fadeRoutine;

        public void ShowImmediate()
        {
            if (fadeRoutine != null) StopCoroutine(fadeRoutine);
            fadeRoutine = null;
            gameObject.SetActive(true);
            IsVisible = true;
            transform.SetAsLastSibling();
            canvasGroup.alpha = 1f;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
        }

        public void HideAnimated()
        {
            if (!gameObject.activeSelf) return;
            if (fadeRoutine != null) StopCoroutine(fadeRoutine);
            fadeRoutine = StartCoroutine(FadeOutRoutine());
        }

        IEnumerator FadeOutRoutine()
        {
            float duration = Mathf.Max(0.01f, fadeOutDuration);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                canvasGroup.alpha = 1f - Mathf.Clamp01(elapsed / duration);
                yield return null;
            }

            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
            gameObject.SetActive(false);
            IsVisible = false;
            fadeRoutine = null;
        }

        void OnDisable()
        {
            IsVisible = false;
        }
    }
}
