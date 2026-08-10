using System.Collections;
using UnityEngine;

namespace Game.Gameplay
{
    public class FallOffTarget : TargetBase
    {
        [Header("Falling")]
        [Tooltip("The target leaves the table bounds while still level with the tabletop, so it " +
                 "is only cleared once it has dropped to about this height - otherwise it pops " +
                 "out of existence in mid-air.")]
        [SerializeField] float clearBelowY = 0.5f;
        [Tooltip("Beat spent resting on the floor before it fades away.")]
        [SerializeField] float settleDelay = 0.35f;
        [Tooltip("Safety net for a target that never reaches the floor.")]
        [SerializeField] float maxFallWait = 2f;

        [Header("Ground impact")]
        [Tooltip("When enabled, this target clears immediately on touching the Ground after leaving the table.")]
        [SerializeField] bool clearOnGroundCollision;

        bool falling;

        public void NotifyFellOff()
        {
            if (falling || IsCleared) return;
            falling = true;
            StartCoroutine(ClearAfterLanding());
        }

        void OnCollisionEnter(Collision collision)
        {
            if (!clearOnGroundCollision || !falling || IsCleared)
                return;

            // The target must first leave TableBounds, so projectile impacts and collisions
            // with other targets on the tabletop can never trigger the ground effect.
            if (!collision.gameObject.name.Equals("Ground", System.StringComparison.Ordinal))
                return;

            StopAllCoroutines();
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
    }
}
