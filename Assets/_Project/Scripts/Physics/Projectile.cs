using UnityEngine;

namespace Game.Gameplay
{
    [RequireComponent(typeof(Rigidbody))]
    public class Projectile : MonoBehaviour
    {
        [SerializeField] float lifetime = 8f;
        [SerializeField] float gravityScale = 0.15f;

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
    }
}
