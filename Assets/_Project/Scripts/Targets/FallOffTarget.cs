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

        bool falling;

        public void NotifyFellOff()
        {
            if (falling || IsCleared) return;
            falling = true;
            StartCoroutine(ClearAfterLanding());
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
