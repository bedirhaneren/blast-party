using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>A row of result stars: empty sockets first, then the earned ones pop in one by one.</summary>
    public class StarRowUI : MonoBehaviour
    {
        [SerializeField] Image[] stars = new Image[3];
        [SerializeField] Color earnedColor = new Color(1f, 0.78f, 0.22f);
        [SerializeField] Color emptyColor = new Color(1f, 1f, 1f, 0.13f);

        [Header("Feel")]
        [SerializeField, Min(0f)] float starDelay = 0.16f;
        [SerializeField, Min(0.01f)] float popDuration = 0.3f;
        [SerializeField, Min(1f)] float overshoot = 1.35f;

        int earnedCount;

        /// <summary>Resets the row to empty sockets, ready for <see cref="PlayRoutine"/>.</summary>
        public void Prepare(int earned)
        {
            earnedCount = Mathf.Clamp(earned, 0, stars.Length);

            foreach (var star in stars)
            {
                star.color = emptyColor;
                star.rectTransform.localScale = Vector3.one;
            }
        }

        /// <summary>Unscaled time, so the result reads the same whatever the game clock is doing.</summary>
        public IEnumerator PlayRoutine()
        {
            float elapsed = 0f;
            float total = earnedCount > 0 ? (earnedCount - 1) * starDelay + popDuration : 0f;

            while (elapsed < total)
            {
                elapsed += Time.unscaledDeltaTime;

                // Each star starts while the previous one is still settling.
                for (int i = 0; i < earnedCount; i++)
                    ApplyPop(stars[i], (elapsed - i * starDelay) / popDuration);

                yield return null;
            }
        }

        void ApplyPop(Image star, float progress)
        {
            if (progress <= 0f) return;

            progress = Mathf.Clamp01(progress);
            star.color = earnedColor;

            float scale = progress < 0.55f
                ? Mathf.Lerp(0f, overshoot, progress / 0.55f)
                : Mathf.Lerp(overshoot, 1f, (progress - 0.55f) / 0.45f);
            star.rectTransform.localScale = Vector3.one * scale;
        }
    }
}
