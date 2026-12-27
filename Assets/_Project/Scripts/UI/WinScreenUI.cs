using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class WinScreenUI : MonoBehaviour
    {
        [SerializeField] GameObject popupRoot;
        [SerializeField] CanvasGroup canvasGroup;
        [SerializeField] RectTransform panel;
        [Tooltip("Sits in the hexagon of the badge, which already has the word 'Level' painted on it.")]
        [SerializeField] TMP_Text levelText;
        [SerializeField] StarRowUI starRow;
        [SerializeField] TMP_Text rewardText;
        [SerializeField] TMP_Text progressText;

        [Header("Next feature")]
        [Tooltip("Hidden once the player has passed everything in the catalog - an empty bar reading " +
                 "%0 is worse than no section at all.")]
        [SerializeField] GameObject featureTitle;
        [SerializeField] GameObject featureArea;
        [Tooltip("Vertical Filled image over the empty plate; its fillAmount is the percentage.")]
        [SerializeField] Image featureBarFill;
        [Tooltip("Optional picture of what is coming, drawn over the bar. Hidden when the level has none.")]
        [SerializeField] Image featureIcon;
        [SerializeField] TMP_Text featureNameText;

        [Header("Animation")]
        [SerializeField, Min(0.01f)] float fadeDuration = 0.2f;
        [SerializeField, Min(0.01f)] float bounceDuration = 0.42f;
        [SerializeField] float startScale = 0.72f;
        [SerializeField] float overshootScale = 1.08f;

        Coroutine animationRoutine;

        public void Show(int level, int stars, int reward, bool hasNextFeature, Sprite nextFeatureIcon,
                         string nextFeatureName, float progress)
        {
            if (popupRoot == null) popupRoot = gameObject;
            // The badge art carries the word "Level" itself, so only the number belongs here.
            levelText.text = Mathf.Max(1, level).ToString();
            rewardText.text = Mathf.Max(0, reward).ToString();

            if (featureTitle != null) featureTitle.SetActive(hasNextFeature);
            if (featureArea != null) featureArea.SetActive(hasNextFeature);

            if (hasNextFeature)
            {
                float normalizedProgress = Mathf.Clamp01(progress > 1f ? progress / 100f : progress);
                progressText.text = "%" + Mathf.RoundToInt(normalizedProgress * 100f);
                if (featureBarFill != null) featureBarFill.fillAmount = normalizedProgress;

                if (featureIcon != null)
                {
                    featureIcon.gameObject.SetActive(nextFeatureIcon != null);
                    if (nextFeatureIcon != null) featureIcon.sprite = nextFeatureIcon;
                }

                if (featureNameText != null)
                {
                    bool named = !string.IsNullOrWhiteSpace(nextFeatureName);
                    featureNameText.gameObject.SetActive(named);
                    if (named) featureNameText.text = nextFeatureName;
                }
            }

            if (starRow != null) starRow.Prepare(stars);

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

            if (starRow != null) yield return starRow.PlayRoutine();
            animationRoutine = null;
        }

        static float Smooth(float value)
        {
            value = Mathf.Clamp01(value);
            return value * value * (3f - 2f * value);
        }
    }
}
