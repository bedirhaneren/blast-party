using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Game.Gameplay;

namespace Game.UI
{
    /// <summary>
    /// Top-of-screen ammo readout: the ball the player fires plus how many shots are left.
    /// Fades in with the first value, punches on every change and turns warm when running low.
    /// </summary>
    public class ShotCounterHUD : MonoBehaviour
    {
        [SerializeField] ShotCounter shotCounter;
        [SerializeField] CanvasGroup canvasGroup;
        [SerializeField] RectTransform punchTarget;
        [SerializeField] TMP_Text countText;

        [Header("Low ammo")]
        [SerializeField, Min(0)] int lowShotThreshold = 2;
        [SerializeField] Color normalColor = Color.white;
        [SerializeField] Color lowColor = new Color(1f, 0.45f, 0.36f);

        [Header("Feel")]
        [SerializeField] float punchScale = 1.16f;
        [SerializeField] float punchDuration = 0.26f;
        [SerializeField] float fadeInDuration = 0.28f;

        Coroutine punchRoutine;
        Coroutine fadeRoutine;
        bool hasValue;

        void Awake()
        {
            if (shotCounter == null || canvasGroup == null || punchTarget == null || countText == null)
            {
                Debug.LogError($"[ShotCounterHUD] Missing reference(s) on '{name}': " +
                    $"ShotCounter={shotCounter != null}, CanvasGroup={canvasGroup != null}, " +
                    $"PunchTarget={punchTarget != null}, CountText={countText != null}. Disabling HUD.", this);
                enabled = false;
                return;
            }

            // Stay invisible until the level tells us how many shots it grants.
            canvasGroup.alpha = 0f;
        }

        void OnEnable()
        {
            shotCounter.OnShotsChanged += HandleShotsChanged;

            // Covers the case where the HUD is enabled after the level has already been loaded.
            if (shotCounter.RemainingShots > 0)
                HandleShotsChanged(shotCounter.RemainingShots);
        }

        void OnDisable()
        {
            shotCounter.OnShotsChanged -= HandleShotsChanged;
        }

        void HandleShotsChanged(int remainingShots)
        {
            countText.text = $"<size=60%><alpha=#70>×</size><alpha=#FF>{remainingShots}";
            countText.color = remainingShots <= lowShotThreshold ? lowColor : normalColor;

            if (!hasValue)
            {
                hasValue = true;
                Restart(ref fadeRoutine, FadeInRoutine());
                return;
            }

            Restart(ref punchRoutine, PunchRoutine());
        }

        void Restart(ref Coroutine slot, IEnumerator routine)
        {
            if (slot != null) StopCoroutine(slot);
            slot = StartCoroutine(routine);
        }

        IEnumerator FadeInRoutine()
        {
            float t = 0f;
            while (t < fadeInDuration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / fadeInDuration);
                canvasGroup.alpha = k;
                punchTarget.localScale = Vector3.one * Mathf.Lerp(0.82f, 1f, k * k * (3f - 2f * k));
                yield return null;
            }

            canvasGroup.alpha = 1f;
            punchTarget.localScale = Vector3.one;
            fadeRoutine = null;
        }

        IEnumerator PunchRoutine()
        {
            float t = 0f;
            while (t < punchDuration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / punchDuration);
                // One clean rise-and-settle arc that decays as it returns to rest.
                float amount = Mathf.Sin(k * Mathf.PI) * (1f - k * 0.35f);
                punchTarget.localScale = Vector3.one * (1f + (punchScale - 1f) * amount);
                yield return null;
            }

            punchTarget.localScale = Vector3.one;
            punchRoutine = null;
        }
    }
}
