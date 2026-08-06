using UnityEngine;
using Game.Core;

namespace Game.Gameplay
{
    [RequireComponent(typeof(Rigidbody))]
    public class Projectile : MonoBehaviour
    {
        [SerializeField] float lifetime = 8f;
        [SerializeField] float gravityScale = 0.15f;
        [SerializeField] float impactSfxThreshold = 3f;

        public float GravityScale
        {
            get => gravityScale;
            set => gravityScale = value;
        }

        Rigidbody rb;

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.useGravity = false;
        }

        void Start()
        {
            Destroy(gameObject, lifetime);
        }

        void FixedUpdate()
        {
            rb.AddForce(Physics.gravity * gravityScale, ForceMode.Acceleration);
        }

        void OnCollisionEnter(Collision collision)
        {
            if (collision.relativeVelocity.magnitude < impactSfxThreshold) return;

            if (ServiceLocator.TryGet<AudioManager>(out var audio))
                audio.PlayImpact();
        }
    }
}
