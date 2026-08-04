using UnityEngine;

namespace Game.Gameplay
{
    [RequireComponent(typeof(Rigidbody))]
    public class BreakableTarget : TargetBase
    {
        [SerializeField] float impactThreshold = 8f;

        void OnCollisionEnter(Collision collision)
        {
            float impactForce = collision.relativeVelocity.magnitude;
            if (impactForce >= impactThreshold)
                MarkCleared();
        }
    }
}
