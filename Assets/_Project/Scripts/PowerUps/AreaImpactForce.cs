using UnityEngine;

namespace Game.Gameplay
{
    public class AreaImpactForce : MonoBehaviour
    {
        [SerializeField] float radius = 3f;
        [SerializeField] float force = 15f;

        bool triggered;

        void OnCollisionEnter(Collision collision)
        {
            if (triggered) return;
            triggered = true;

            var hits = Physics.OverlapSphere(transform.position, radius);
            foreach (var hit in hits)
            {
                var rb = hit.attachedRigidbody;
                if (rb == null || rb.gameObject == gameObject) continue;
                rb.AddExplosionForce(force, transform.position, radius, 0.5f, ForceMode.Impulse);
            }
        }
    }
}
