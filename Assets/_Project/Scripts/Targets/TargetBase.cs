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
        public Rigidbody Body { get; private set; }

        [SerializeField] float clearShrinkDuration = 0.12f;

        [Header("Clear effect")]
        [Tooltip("Spawned at the target's centre when it is cleared. Optional.")]
        [SerializeField] GameObject clearEffectPrefab;
        [Tooltip("Off for targets that burst instead of shrinking away, such as breakable glass.")]
        [SerializeField] bool shrinkOnClear = true;
        [SerializeField] TargetBreakSound breakSound = TargetBreakSound.Wood;

        [Header("Falling off the table")]
        [Tooltip("The target leaves the table bounds while still level with the tabletop, so it " +
                 "is only cleared once it has dropped to about this height - otherwise it pops " +
                 "out of existence in mid-air.")]
        [SerializeField] float clearBelowY = 0.5f;
        [Tooltip("Beat spent resting on the floor before it goes.")]
        [SerializeField] float settleDelay = 0.35f;
        [Tooltip("Safety net for a target that never reaches the floor.")]
        [SerializeField] float maxFallWait = 2f;

        Bounds clearedBounds;
        bool hasClearedBounds;
        bool falling;

        /// <summary>
        /// Called when the target leaves the table. Every target counts towards finishing the
        /// level, so anything that ends up on the floor has to clear itself - a jar that was
        /// nudged off rather than hit would otherwise sit there and keep the level open forever.
        /// </summary>
        public void NotifyFellOff()
        {
            if (falling || IsCleared) return;
            falling = true;
            StartCoroutine(ClearAfterLanding());
        }

        protected bool IsFalling => falling;

        /// <summary>On its way out: off the table or already cleared, but not yet removed.</summary>
        public bool IsLeavingPlay => falling || IsCleared;

        /// <summary>
        /// Damage from an area effect such as Missile Mayhem. Targets here have no health - a hit
        /// either clears them or it does not - so any damage above zero clears, and the amount is
        /// carried for whatever health system comes later. Overridden by targets that do something
        /// of their own when hit, such as a bomb going off.
        /// </summary>
        public virtual void TakeBlastDamage(float damage)
        {
            if (IsCleared || damage <= 0f) return;
            MarkCleared();
        }

        IEnumerator ClearAfterLanding()
        {
            float t = 0f;
            while (t < maxFallWait && transform.position.y > clearBelowY)
            {
                t += Time.deltaTime;
                yield return null;
            }

            float settle = 0f;
            while (settle < settleDelay)
            {
                settle += Time.deltaTime;
                yield return null;
            }

            MarkCleared();
        }

        protected virtual void Start()
        {
            Body = GetComponent<Rigidbody>();
            TargetRegistry.Instance?.Register(this);
        }

        protected virtual void OnDestroy()
        {
            // Scene unloads and level resets also destroy every target. Those are cleanup, not
            // successful hits, and must never turn an abandoned level into a win.
            TargetRegistry.Instance?.Unregister(this, IsCleared);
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
