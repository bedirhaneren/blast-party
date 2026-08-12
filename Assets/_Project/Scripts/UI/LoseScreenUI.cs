using System.Collections;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// The counterpart to <see cref="WinScreenUI"/>: same card, badge and buttons so a loss reads as
    /// part of the same game rather than a different screen, minus the trophy and the reward - there
    /// is nothing to celebrate and nothing to hand over.
    /// </summary>
    public class LoseScreenUI : MonoBehaviour
    {
        [SerializeField] GameObject popupRoot;
        [SerializeField] CanvasGroup canvasGroup;
        [SerializeField] RectTransform panel;
        [Tooltip("Sits in the hexagon of the badge, which already has the word 'Level' painted on it.")]
        [SerializeField] TMP_Text levelText;

        [Header("Animation")]
        [SerializeField, Min(0.01f)] float fadeDuration = 0.2f;
        [SerializeField, Min(0.01f)] float bounceDuration = 0.42f;
        [SerializeField] float startScale = 0.72f;
        [SerializeField] float overshootScale = 1.06f;

        Coroutine animationRoutine;

        public void Show(int level)
        {
            if (popupRoot == null) popupRoot = gameObject;
            if (levelText != null) levelText.text = Mathf.Max(1, level).ToString();

            popupRoot.SetActive(true);
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = true;
            panel.localScale = Vector3.one * startScale;

            if (animationRoutine != null) StopCoroutine(animationRoutine);
            animationRoutine = StartCoroutine(ShowRoutine());
        }

        public void Hide()
        {
            if (animationRoutine != null) StopCoroutine(animationRoutine);
            animationRoutine = null;
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
            panel.localScale = Vector3.one;
            popupRoot.SetActive(false);
        }

        IEnumerator ShowRoutine()
        {
            float duration = Mathf.Max(fadeDuration, bounceDuration);
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Clamp01(elapsed / fadeDuration);

                float t = Mathf.Clamp01(elapsed / bounceDuration);
                float scale = t < 0.68f
                    ? Mathf.Lerp(startScale, overshootScale, Smooth(t / 0.68f))
                    : Mathf.Lerp(overshootScale, 1f, Smooth((t - 0.68f) / 0.32f));
                panel.localScale = Vector3.one * scale;
                yield return null;
            }

            canvasGroup.alpha = 1f;
            panel.localScale = Vector3.one;
            canvasGroup.interactable = true;
            animationRoutine = null;
        }

        static float Smooth(float value)
        {
            value = Mathf.Clamp01(value);
            return value * value * (3f - 2f * value);
        }
    }
}
