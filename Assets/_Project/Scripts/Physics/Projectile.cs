using System.Collections;
using System.Collections.Generic;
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

        static readonly HashSet<Projectile> active = new HashSet<Projectile>();

        /// <summary>Every ball currently in the scene.</summary>
        public static IReadOnlyCollection<Projectile> Active => active;

        public Rigidbody Body => rb;

        [SerializeField] MovementMode movementMode = MovementMode.Straight;
        [SerializeField] float lifetime = 8f;
        [SerializeField] float gravityScale = 0.15f;
        [SerializeField] float impactSfxThreshold = 3f;

        [Header("Despawn")]
        [Tooltip("Safety net: a ball that somehow leaves the floor should not fall forever.")]
        [SerializeField] float despawnBelowY = -6f;
        [Tooltip("Far enough away that the ball has already landed and rolled out of sight. " +
                 "Keep this well past the landing point or the ball vanishes in mid-air.")]
        [SerializeField] float despawnBeyondZ = 70f;
        [SerializeField] float despawnBeyondX = 40f;
        [Tooltip("Once the ball has settled this slowly for a moment, clear it away. " +
                 "Long enough that the ball visibly comes to rest before it goes.")]
        [SerializeField] float restSpeed = 0.5f;
        [SerializeField] float restDelay = 2.2f;

        [Header("Pop despawn effect")]
        [SerializeField, Min(0.05f)] float popDuration = 0.2f;
        [SerializeField, Min(1f)] float popScale = 1.22f;

        [Header("After impact")]
        [Tooltip("Drag applied from the first contact onwards so the ball drops near what it hit " +
                 "instead of skipping away past the painted floor. Flight before impact is untouched.")]
        [SerializeField] float postImpactDrag = 4f;
        [SerializeField] float postImpactAngularDrag = 2f;

        float restTimer;
        bool hasImpacted;
        bool isDespawning;
        Vector3 initialScale;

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
            initialScale = transform.localScale;
        }

        void OnEnable() => active.Add(this);

        void OnDisable() => active.Remove(this);

        void Start()
        {
            StartCoroutine(LifetimeRoutine());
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
            if (CheckDespawn()) return;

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

        /// <summary>True when the ball has been cleared away this step.</summary>
        bool CheckDespawn()
        {
            if (isDespawning) return true;

            var p = rb.position;
            if (p.y < despawnBelowY || p.z > despawnBeyondZ || Mathf.Abs(p.x) > despawnBeyondX)
            {
                BeginPopDespawn();
                return true;
            }

            // Still holding its launch line, so it has not landed yet.
            if (holdingLine) return false;

            if (rb.linearVelocity.sqrMagnitude > restSpeed * restSpeed)
            {
                restTimer = 0f;
                return false;
            }

            restTimer += Time.fixedDeltaTime;
            if (restTimer < restDelay) return false;

            BeginPopDespawn();
            return true;
        }

        IEnumerator LifetimeRoutine()
        {
            yield return new WaitForSeconds(lifetime);
            BeginPopDespawn();
        }

        void BeginPopDespawn()
        {
            if (isDespawning) return;
            isDespawning = true;
            holdingLine = false;

            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;

            foreach (var ownCollider in GetComponentsInChildren<Collider>())
                ownCollider.enabled = false;

            StartCoroutine(PopAndDespawnRoutine());
        }

        IEnumerator PopAndDespawnRoutine()
        {
            float duration = Mathf.Max(0.05f, popDuration);
            float growEnd = duration * 0.38f;
            float elapsed = 0f;
            Vector3 peakScale = initialScale * popScale;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;

                if (elapsed < growEnd)
                {
                    float t = Mathf.Clamp01(elapsed / growEnd);
                    float eased = 1f - (1f - t) * (1f - t);
                    transform.localScale = Vector3.LerpUnclamped(initialScale, peakScale, eased);
                }
                else
                {
                    float t = Mathf.Clamp01((elapsed - growEnd) / (duration - growEnd));
                    float eased = t * t;
                    transform.localScale = Vector3.LerpUnclamped(peakScale, Vector3.zero, eased);
                }

                yield return null;
            }

            Destroy(gameObject);
        }

        void OnCollisionEnter(Collision collision)
        {
            if (isDespawning) return;

            // First contact hands the ball over to ordinary physics.
            holdingLine = false;

            if (!hasImpacted)
            {
                hasImpacted = true;
                rb.linearDamping = postImpactDrag;
                rb.angularDamping = postImpactAngularDrag;
            }

            if (collision.relativeVelocity.magnitude < impactSfxThreshold) return;

            if (ServiceLocator.TryGet<AudioManager>(out var audio))
                audio.PlayImpact();
        }
    }
}
