using System.Collections;
using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>
    /// The single combined blast the three missiles produce. Three layers on top of each other:
    /// a white flash that is gone almost immediately, the main fireball behind it, and a spark
    /// burst. Removes itself once the slowest layer has finished.
    /// </summary>
    public class MissileMayhemExplosion : MonoBehaviour
    {
        [Header("Flash")]
        [SerializeField] SpriteRenderer flash;
        [SerializeField] float flashStartScale = 0.4f;
        [SerializeField] float flashEndScale = 1.5f;
        [SerializeField, Min(0.02f)] float flashDuration = 0.2f;

        [Header("Main blast")]
        [SerializeField] SpriteRenderer main;
        [SerializeField] float mainStartScale = 0.5f;
        [SerializeField] float mainPeakScale = 1.25f;
        [SerializeField] float mainRestScale = 1f;
        [Tooltip("Grow phase. The fade runs after it.")]
        [SerializeField, Min(0.05f)] float mainDuration = 0.5f;
        [SerializeField, Min(0.05f)] float mainFadeDuration = 0.28f;

        [Header("Sparks")]
        [SerializeField] ParticleSystem sparks;

        [Header("Sizing")]
        [Tooltip("Overall multiplier so one prefab can serve blasts of different radii.")]
        [SerializeField] float sizeMultiplier = 1f;

        [Header("Billboard")]
        [SerializeField] bool faceCamera = true;

        Camera cachedCamera;

        /// <summary>Scales the whole blast to match the radius the controller actually used.</summary>
        public void SetScale(float multiplier)
        {
            sizeMultiplier = Mathf.Max(0.01f, multiplier);
            transform.localScale = Vector3.one * sizeMultiplier;
        }

        void Awake()
        {
            cachedCamera = Camera.main;
            transform.localScale = Vector3.one * sizeMultiplier;

            if (flash != null) flash.transform.localScale = Vector3.one * flashStartScale;
            if (main != null) main.transform.localScale = Vector3.one * mainStartScale;
        }

        void Start()
        {
            StartCoroutine(Run());
        }

        void LateUpdate()
        {
            if (!faceCamera) return;
            if (cachedCamera == null) cachedCamera = Camera.main;
            if (cachedCamera == null) return;

            transform.rotation = cachedCamera.transform.rotation;
        }

        IEnumerator Run()
        {
            if (sparks != null) sparks.Play();

            StartCoroutine(FlashRoutine());
            yield return StartCoroutine(MainRoutine());

            // Let whatever the spark system still has in the air play out.
            float sparkTail = sparks != null
                ? sparks.main.startLifetime.constantMax + sparks.main.duration
                : 0f;
            if (sparkTail > 0f)
                yield return new WaitForSeconds(sparkTail);

            Destroy(gameObject);
        }

        IEnumerator FlashRoutine()
        {
            if (flash == null) yield break;

            var startColor = flash.color;
            float t = 0f;
            while (t < flashDuration)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / flashDuration);
                flash.transform.localScale = Vector3.one * Mathf.Lerp(flashStartScale, flashEndScale, EaseOut(k));

                var c = startColor;
                c.a = startColor.a * (1f - k);
                flash.color = c;
                yield return null;
            }

            flash.gameObject.SetActive(false);
        }

        IEnumerator MainRoutine()
        {
            if (main == null) yield break;

            var startColor = main.color;

            float t = 0f;
            while (t < mainDuration)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / mainDuration);

                // Overshoot past the rest size in the first 55%, then settle.
                float scale = k < 0.55f
                    ? Mathf.Lerp(mainStartScale, mainPeakScale, EaseOut(k / 0.55f))
                    : Mathf.Lerp(mainPeakScale, mainRestScale, Smooth((k - 0.55f) / 0.45f));
                main.transform.localScale = Vector3.one * scale;
                yield return null;
            }

            t = 0f;
            while (t < mainFadeDuration)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / mainFadeDuration);
                var c = startColor;
                c.a = startColor.a * (1f - k);
                main.color = c;
                yield return null;
            }

            main.gameObject.SetActive(false);
        }

        static float EaseOut(float t)
        {
            t = Mathf.Clamp01(t);
            return 1f - (1f - t) * (1f - t);
        }

        static float Smooth(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }
    }
}
