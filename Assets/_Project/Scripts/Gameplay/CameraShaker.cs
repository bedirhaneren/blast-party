using System.Collections;
using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>
    /// Sits on the gameplay camera and takes shake requests from anywhere - a bomb going off, for
    /// instance. Owns the camera's resting position so overlapping requests cannot drift it.
    /// </summary>
    public class CameraShaker : MonoBehaviour
    {
        [SerializeField, Min(1f)] float frequency = 30f;

        static CameraShaker instance;

        Vector3 restLocalPosition;
        Coroutine routine;

        void Awake()
        {
            instance = this;
            restLocalPosition = transform.localPosition;
        }

        void OnDisable()
        {
            if (routine != null) { StopCoroutine(routine); routine = null; }
            transform.localPosition = restLocalPosition;
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        /// <summary>No-op when there is no shaker in the scene, so callers need no null checks.</summary>
        public static void Request(float strength, float duration)
        {
            if (instance != null) instance.Play(strength, duration);
        }

        public void Play(float strength, float duration)
        {
            if (!isActiveAndEnabled) return;
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(ShakeRoutine(strength, Mathf.Max(0.05f, duration)));
        }

        IEnumerator ShakeRoutine(float strength, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float falloff = 1f - Mathf.Clamp01(elapsed / duration);
                float phase = elapsed * frequency;
                var offset = new Vector3(Mathf.Sin(phase * 1.17f), Mathf.Cos(phase), 0f) * (strength * falloff);
                transform.localPosition = restLocalPosition + offset;
                yield return null;
            }

            transform.localPosition = restLocalPosition;
            routine = null;
        }
    }
}
