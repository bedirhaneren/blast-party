using System;
using System.Collections;
using UnityEngine;
using Game.Core;

namespace Game.Gameplay
{
    public abstract class TargetBase : MonoBehaviour
    {
        public event Action<TargetBase> OnCleared;

        public bool IsCleared { get; private set; }

        [SerializeField] float clearShrinkDuration = 0.12f;

        [Header("Clear effect")]
        [Tooltip("Spawned at the target's centre when it is cleared. Optional.")]
        [SerializeField] GameObject clearEffectPrefab;
        [Tooltip("Off for targets that burst instead of shrinking away, such as breakable glass.")]
        [SerializeField] bool shrinkOnClear = true;

        protected virtual void Start()
        {
            TargetRegistry.Instance?.Register(this);
        }

        protected virtual void OnDestroy()
        {
            TargetRegistry.Instance?.Unregister(this);
        }

        protected void MarkCleared()
        {
            if (IsCleared) return;
            IsCleared = true;

            if (ServiceLocator.TryGet<AudioManager>(out var audio))
                audio.PlayTargetCleared();

            SpawnClearEffect();
            OnCleared?.Invoke(this);

            if (shrinkOnClear)
                StartCoroutine(ShrinkAndDestroy());
            else
                Destroy(gameObject);
        }

        void SpawnClearEffect()
        {
            if (clearEffectPrefab == null) return;

            // Use the collider's centre rather than the transform: these models are authored
            // with their pivot at the base, so the transform sits under the object.
            var col = GetComponent<Collider>();
            var origin = col != null ? col.bounds.center : transform.position;
            Instantiate(clearEffectPrefab, origin, Quaternion.identity);
        }

        IEnumerator ShrinkAndDestroy()
        {
            var startScale = transform.localScale;
            float t = 0f;

            while (t < clearShrinkDuration)
            {
                t += Time.deltaTime;
                transform.localScale = Vector3.Lerp(startScale, Vector3.zero, t / clearShrinkDuration);
                yield return null;
            }

            Destroy(gameObject);
        }
    }
}
