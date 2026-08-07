using UnityEngine;
using Game.Core;

namespace Game.Gameplay
{
    [RequireComponent(typeof(Rigidbody))]
    public class Projectile : MonoBehaviour
    {
        public enum MovementMode
        {
            Straight,
            Arc
        }

        [SerializeField] MovementMode movementMode = MovementMode.Straight;
        [SerializeField] float lifetime = 8f;
        [SerializeField] float gravityScale = 0.15f;
        [SerializeField] float impactSfxThreshold = 3f;

        public MovementMode Mode
        {
            get => movementMode;
            set => movementMode = value;
        }

        public float GravityScale
        {
            get => gravityScale;
            set => gravityScale = value;
        }

        Rigidbody rb;

        Vector3 lineTargetPoint;
        Vector3 lineDirection;
        bool holdingLine;

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.useGravity = false;
        }

        void Start()
        {
            Destroy(gameObject, lifetime);
        }

        /// <summary>
        /// Straight mode only: keep a dead-straight line until the aimed point is reached, so the
        /// shot lands exactly where the player tapped. Past that point gravity takes over and the
        /// ball falls away naturally instead of sailing off forever.
        /// </summary>
        public void HoldLineUntil(Vector3 targetPoint, Vector3 direction)
        {
            lineTargetPoint = targetPoint;
            lineDirection = direction;
            holdingLine = true;
        }

        void FixedUpdate()
        {
            if (movementMode == MovementMode.Straight)
            {
                if (!holdingLine)
                {
                    rb.AddForce(Physics.gravity * gravityScale, ForceMode.Acceleration);
                    return;
                }

                if (Vector3.Dot(rb.position - lineTargetPoint, lineDirection) >= 0f)
                    holdingLine = false;

                return;
            }

            rb.AddForce(Physics.gravity * gravityScale, ForceMode.Acceleration);
        }

        void OnCollisionEnter(Collision collision)
        {
            // First contact hands the ball over to ordinary physics.
            holdingLine = false;

            if (collision.relativeVelocity.magnitude < impactSfxThreshold) return;

            if (ServiceLocator.TryGet<AudioManager>(out var audio))
                audio.PlayImpact();
        }
    }
}
