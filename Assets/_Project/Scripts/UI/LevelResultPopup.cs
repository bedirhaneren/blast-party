using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// End-of-level result card. Stars pop in one by one on a win and the coin reward counts up;
    /// a loss reuses the same card with the star and reward rows collapsed away.
    /// </summary>
    public class LevelResultPopup : MonoBehaviour
    {
        [SerializeField] GameObject panelRoot;
        [SerializeField] RectTransform card;
        [SerializeField] TMP_Text titleText;

        [Header("Stars")]
        [SerializeField] GameObject starsRow;
        [SerializeField] Image[] stars = new Image[3];
        [SerializeField] RectTransform[] starTransforms = new RectTransform[3];

        [Header("Reward")]
        [SerializeField] GameObject coinRow;
        [SerializeField] TMP_Text coinsText;

        [Header("Buttons")]
        [SerializeField] Button nextButton;
        [SerializeField] Button retryButton;
        [SerializeField] Button backButton;

        [Header("Look")]
        [SerializeField] Color wonTitleColor = new Color(1f, 0.78f, 0.22f);
        [SerializeField] Color lostTitleColor = new Color(1f, 0.54f, 0.45f);
        [SerializeField] Color starEarnedColor = new Color(1f, 0.78f, 0.22f);
        [SerializeField] Color starEmptyColor = new Color(1f, 1f, 1f, 0.13f);
        [SerializeField] string wonTitle = "KAZANDIN!";
        [SerializeField] string lostTitle = "KAYBETTİN";

        [Header("Feel")]
        [SerializeField] float cardPopDuration = 0.24f;
        [SerializeField] float starDelay = 0.14f;
        [SerializeField] float starPopDuration = 0.30f;
        [SerializeField] float starOvershoot = 1.35f;
        [SerializeField] float coinCountDuration = 0.5f;

        Coroutine showRoutine;

        public void ShowWon(int stars, int coinsEarned, bool hasNextLevel)
        {
            titleText.text = wonTitle;
            titleText.color = wonTitleColor;

            starsRow.SetActive(true);
            // A replay of an already-cleared level pays nothing, so drop the row entirely
            // rather than showing a "+0" that reads like a bug.
            coinRow.SetActive(coinsEarned > 0);
            coinsText.text = "+0";

            nextButton.gameObject.SetActive(hasNextLevel);
            retryButton.gameObject.SetActive(false);
            backButton.gameObject.SetActive(true);

            Open();
            Restart(WonRoutine(Mathf.Clamp(stars, 0, this.stars.Length), coinsEarned));
        }

        public void ShowLost()
        {
            titleText.text = lostTitle;
            titleText.color = lostTitleColor;

            // Collapsing these lets the layout group shrink the card for the simpler state.
            starsRow.SetActive(false);
            coinRow.SetActive(false);

            nextButton.gameObject.SetActive(false);
            retryButton.gameObject.SetActive(true);
            backButton.gameObject.SetActive(true);

            Open();
            Restart(CardPopRoutine());
        }

        public void Hide()
        {
            StopAllCoroutines();
            showRoutine = null;
            card.localScale = Vector3.one;
            panelRoot.SetActive(false);
        }

        void Open()
        {
            panelRoot.SetActive(true);
            card.localScale = Vector3.one * 0.86f;
        }

        void Restart(IEnumerator routine)
        {
            // Also clears the per-star pops spawned by the previous run, so a quick
            // re-show cannot leave an old coroutine writing to a star's scale.
            StopAllCoroutines();
            showRoutine = StartCoroutine(routine);
        }

        IEnumerator WonRoutine(int earned, int coinsEarned)
        {
            for (int i = 0; i < stars.Length; i++)
            {
                bool won = i < earned;
                stars[i].color = won ? starEarnedColor : starEmptyColor;
                // Earned stars fly in; empty sockets are simply already there.
                starTransforms[i].localScale = won ? Vector3.zero : Vector3.one;
            }

            yield return CardPopRoutine();

            // Stars overlap rather than queueing up - each one starts while the previous is
            // still settling, which reads as a run of stars instead of three separate beats.
            for (int i = 0; i < earned; i++)
            {
                StartCoroutine(PopStar(starTransforms[i]));
                if (i < earned - 1) yield return WaitUnscaled(starDelay);
            }

            if (earned > 0) yield return WaitUnscaled(starPopDuration);

            yield return CountCoins(coinsEarned);
            showRoutine = null;
        }

        IEnumerator CardPopRoutine()
        {
            float t = 0f;
            while (t < cardPopDuration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / cardPopDuration);
                card.localScale = Vector3.one * Mathf.Lerp(0.86f, 1f, k * k * (3f - 2f * k));
                yield return null;
            }
            card.localScale = Vector3.one;
        }

        IEnumerator PopStar(RectTransform star)
        {
            float t = 0f;
            while (t < starPopDuration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / starPopDuration);
                // rise past 1 then settle back, so the star lands with a snap
                float s = k < 0.55f
                    ? Mathf.Lerp(0f, starOvershoot, k / 0.55f)
                    : Mathf.Lerp(starOvershoot, 1f, (k - 0.55f) / 0.45f);
                star.localScale = Vector3.one * s;
                yield return null;
            }
            star.localScale = Vector3.one;
        }

        IEnumerator CountCoins(int total)
        {
            if (total <= 0) { coinsText.text = "+0"; yield break; }

            float t = 0f;
            while (t < coinCountDuration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / coinCountDuration);
                coinsText.text = "+" + Mathf.RoundToInt(Mathf.Lerp(0f, total, k));
                yield return null;
            }
            coinsText.text = "+" + total;
        }

        static IEnumerator WaitUnscaled(float seconds)
        {
            float t = 0f;
            while (t < seconds) { t += Time.unscaledDeltaTime; yield return null; }
        }
    }
}
