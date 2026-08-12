using System;
using System.Collections;
using UnityEngine;
using Game.Core;

namespace Game.Gameplay
{
    public enum TargetBreakSound { Wood, Glass, Ice }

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
        [SerializeField] TargetBreakSound breakSound = TargetBreakSound.Wood;

        Bounds clearedBounds;
        bool hasClearedBounds;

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
                audio.PlayBreak(breakSound);

            SpawnClearEffect();
            OnCleared?.Invoke(this);
            WakeNeighbours();

            if (shrinkOnClear)
                StartCoroutine(ShrinkAndDestroy());
            else
                Destroy(gameObject);
        }

        /// <summary>
        /// Targets spawn asleep so the authored stack holds still, and clearing one shrinks its
        /// collider away rather than removing it outright - neither of which PhysX treats as a
        /// reason to wake the bodies that were resting on it. Without this the pieces above a
        /// cleared target hang in mid-air.
        /// </summary>
        void WakeNeighbours()
        {
            // Captured on the first call: by the second the collider has shrunk to nothing and
            // would no longer reach anything.
            if (!hasClearedBounds)
            {
                var col = GetComponent<Collider>();
                if (col == null) return;
                clearedBounds = col.bounds;
                hasClearedBounds = true;
            }

            var bounds = clearedBounds;
            var hits = Physics.OverlapBox(bounds.center, bounds.extents + Vector3.one * 0.08f,
                                          transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            foreach (var hit in hits)
            {
                var body = hit.attachedRigidbody;
                if (body == null || body.gameObject == gameObject || body.isKinematic) continue;
                body.WakeUp();
            }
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

            // Again on the way out: anything that dozed off during the shrink still has to drop.
            WakeNeighbours();
            Destroy(gameObject);
        }
    }
}
