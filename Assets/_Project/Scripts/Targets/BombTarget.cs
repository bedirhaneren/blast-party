using System.Collections;
using TMPro;
using UnityEngine;
using Game.Core;

namespace Game.Gameplay
{
    /// <summary>
    /// A crate with a fuse printed on it. Every shot the player fires burns one off - landing it is
    /// not required - and at zero the crate detonates and throws whatever is stacked around it.
    /// Buried in a pile it is worth far more than a direct hit, which is the point of it.
    /// </summary>
    public class BombTarget : TargetBase
    {
        [Header("Fuse")]
        [Tooltip("Shots the player gets before this goes off. Shown on the crate.")]
        [SerializeField, Min(1)] int fuseShots = 4;
        [SerializeField] TMP_Text fuseLabel;

        [Header("Blast")]
        [SerializeField, Min(0.1f)] float blastRadius = 2.2f;
        [SerializeField, Min(0f)] float blastForce = 900f;
        [Tooltip("Lifts the blast centre so the throw carries pieces up and out rather than " +
                 "flattening them into the tabletop.")]
        [SerializeField] float blastUpwardsModifier = 0.9f;
        [SerializeField] GameObject blastEffectPrefab;
        [Tooltip("Size of the blast effect relative to the blast radius.")]
        [SerializeField, Min(0.1f)] float blastEffectScalePerRadius = 1.3f;
        [SerializeField, Min(0f)] float shakeStrength = 0.16f;
        [SerializeField, Min(0f)] float shakeDuration = 0.35f;

        [Header("Warning")]
        [Tooltip("Pulse while the last shots tick away, so the blast is never a surprise.")]
        [SerializeField, Min(0)] int warnAtShotsLeft = 2;
        [SerializeField] float warnPulseSpeed = 7f;
        [SerializeField] float warnPulseScale = 1.08f;

        int shotsLeft;
        LaunchController launcher;
        Vector3 restScale;
        bool detonated;

        protected override void Start()
        {
            base.Start();
            restScale = transform.localScale;
            shotsLeft = fuseShots;
            RefreshLabel();

            // Spawned with the level, so the launcher is already in the scene by now.
            launcher = FindAnyObjectByType<LaunchController>();
            if (launcher != null)
                launcher.OnLaunched += HandleLaunched;
            else
                Debug.LogWarning("[BombTarget] No LaunchController found; the fuse will never burn.", this);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (launcher != null)
                launcher.OnLaunched -= HandleLaunched;
        }

        void Update()
        {
            if (detonated || shotsLeft > warnAtShotsLeft) return;

            float pulse = (Mathf.Sin(Time.time * warnPulseSpeed) + 1f) * 0.5f;
            transform.localScale = restScale * Mathf.Lerp(1f, warnPulseScale, pulse);
        }

        /// <summary>
        /// A blast from something else sets the fuse off there and then instead of just clearing
        /// the crate - catching a bomb in a missile strike should go off, not quietly vanish.
        /// </summary>
        public override void TakeBlastDamage(float damage)
        {
            if (detonated || IsCleared || damage <= 0f) return;
            detonated = true;
            Detonate();
        }

        void HandleLaunched()
        {
            if (detonated || IsCleared) return;

            shotsLeft = Mathf.Max(0, shotsLeft - 1);
            RefreshLabel();

            if (shotsLeft == 0)
                StartCoroutine(DetonateNextFrame());
        }

        // One frame of grace so the shot that ran the fuse out is already on its way; detonating
        // inside the launch callback would blow the pile apart before the ball has left the barrel.
        IEnumerator DetonateNextFrame()
        {
            detonated = true;
            yield return null;
            Detonate();
        }

        void Detonate()
        {
            var col = GetComponent<Collider>();
            Vector3 centre = col != null ? col.bounds.center : transform.position;
            transform.localScale = restScale;

            SpawnBlastEffect(centre);

            var hits = Physics.OverlapSphere(centre, blastRadius, ~0, QueryTriggerInteraction.Ignore);
            foreach (var hit in hits)
            {
                var body = hit.attachedRigidbody;
                if (body == null || body.isKinematic || body.gameObject == gameObject) continue;

                // Asleep is the normal resting state for a stack, so every body has to be woken
                // before the impulse means anything.
                body.WakeUp();
                body.AddExplosionForce(blastForce, centre, blastRadius, blastUpwardsModifier);
            }

            if (ServiceLocator.TryGet<AudioManager>(out var audio))
                audio.PlayExplosion();

            CameraShaker.Request(shakeStrength, shakeDuration);

            MarkCleared();
        }

        void SpawnBlastEffect(Vector3 centre)
        {
            if (blastEffectPrefab == null) return;

            var effect = Instantiate(blastEffectPrefab, centre, Quaternion.identity);
            if (effect.TryGetComponent<MissileMayhemExplosion>(out var explosion))
                explosion.SetScale(blastRadius * blastEffectScalePerRadius);
        }

        void RefreshLabel()
        {
            if (fuseLabel != null) fuseLabel.text = shotsLeft.ToString();
        }
    }
}
