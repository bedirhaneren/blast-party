using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Game.Core;

namespace Game.Gameplay
{
    /// <summary>
    /// Drives the whole Missile Mayhem sequence: arm, let the player pick a block, lock on, fan
    /// three rockets out along different curves, and fire a single combined blast once all three
    /// have landed. Owns the gameplay lock for the duration, so normal cannon control is off from
    /// the moment the power is armed until the blast is done.
    /// </summary>
    public class MissileMayhemController : MonoBehaviour
    {
        public enum State { Idle, SelectingTarget, LockedOn, Launching, Impact, Finished }

        const int MissileCount = 3;

        [Header("Wiring")]
        [SerializeField] PowerUpManager powerUpManager;
        [Tooltip("The definition whose effectType is TargetedStrike. Only this one triggers the sequence.")]
        [SerializeField] PowerUpDefinitionSO powerUp;
        [SerializeField] AimInputController aimInputController;
        [SerializeField] MissileTargetSelector targetSelector;
        [Tooltip("Falls back to LaunchController.LaunchPoint, then to this transform.")]
        [SerializeField] Transform missileSpawnPoint;
        [SerializeField] LaunchController launchController;

        [Header("Prefabs")]
        [SerializeField] GameObject missilePrefab;
        [SerializeField] GameObject targetCrosshairPrefab;
        [SerializeField] GameObject explosionPrefab;

        [Header("Targeting")]
        [Tooltip("Layers a tap may pick. Targetable in this project.")]
        [SerializeField] LayerMask destructibleMask = 1 << 3;
        [Tooltip("Beat the crosshair holds before the missiles leave, so the lock-on reads.")]
        [SerializeField, Min(0f)] float lockOnDuration = 0.35f;

        [Header("Flight")]
        [SerializeField, Range(0.7f, 1.4f)] float flightDuration = 1f;
        [Tooltip("Stagger between the three launches. Flights are shortened to match, so they " +
                 "still land together.")]
        [SerializeField, Min(0f)] float launchDelay = 0.04f;
        [Tooltip("How far left and right the outer two are thrown on the way out.")]
        [SerializeField] float spreadWidth = 3f;
        [SerializeField] float trajectoryHeight = 3.2f;
        [Tooltip("The middle missile climbs higher than the other two.")]
        [SerializeField] float centerTrajectoryHeight = 5f;
        [Tooltip("Sideways offset of the second control point. This is what makes the outer two " +
                 "swing back in over the last third instead of arriving straight.")]
        [SerializeField] float targetSpread = 1.5f;
        [SerializeField] float approachHeight = 2.4f;
        [Tooltip("Safety net: fires the blast anyway if a missile never reports in.")]
        [SerializeField, Min(0.5f)] float arrivalTimeout = 3f;

        [Header("Explosion")]
        [Tooltip("Destruction crater. Keep this small - the table is only 5x3 units and blocks " +
                 "are about 0.4 across, so a radius much over 1 wipes the whole level.")]
        [SerializeField, Min(0.1f)] float explosionRadius = 0.9f;
        [Tooltip("Damage handed to each target in range. Blocks in this project clear on any " +
                 "damage above zero; the value is here for a future health system.")]
        [SerializeField, Min(0f)] float explosionDamage = 100f;
        [Tooltip("Shockwave reach, deliberately wider than the crater: the blast flattens a small " +
                 "hole and topples the rest of the stack rather than deleting it. Matches the " +
                 "Mega Ball's 2.5 so the two powers feel like they belong to the same game.")]
        [SerializeField, Min(0f)] float blastForceRadius = 2.5f;
        [Tooltip("Moderate shove for whatever is inside the shockwave. 0 disables it.")]
        [SerializeField, Min(0f)] float blastForce = 6f;
        [SerializeField] float blastUpwardsModifier = 0.6f;
        [Tooltip("World size of the fireball per unit of radius. The art is about 1.14 units " +
                 "across, so 1.75 makes the blast read at roughly the size it actually damages.")]
        [SerializeField, Min(0.1f)] float explosionVisualScalePerRadius = 1.75f;

        [Header("Feedback")]
        [SerializeField, Min(0f)] float cameraShakeStrength = 0.2f;
        [SerializeField, Min(0f)] float cameraShakeDuration = 0.22f;
        [Tooltip("Very short freeze on impact. Runs on unscaled time so UI keeps animating.")]
        [SerializeField, Range(0f, 0.15f)] float hitStopDuration = 0.05f;
        [SerializeField, Range(0.01f, 1f)] float hitStopTimeScale = 0.05f;

        State state = State.Idle;
        TargetBase selectedTarget;
        Vector3 impactPoint;
        GameObject crosshairInstance;
        int arrivedMissiles;
        bool explosionTriggered;
        bool aimWasSuspended;
        readonly List<MissileProjectile> liveMissiles = new List<MissileProjectile>();
        Coroutine sequenceRoutine;

        public State CurrentState => state;
        public bool IsRunning => state != State.Idle && state != State.Finished;

        void OnEnable()
        {
            if (powerUpManager != null)
                powerUpManager.OnTargetedStrikeSelected += HandleTargetedStrikeSelected;
        }

        void OnDisable()
        {
            if (powerUpManager != null)
                powerUpManager.OnTargetedStrikeSelected -= HandleTargetedStrikeSelected;

            // Never leave the cannon locked because the object went away mid-sequence.
            if (IsRunning) Abort();
        }

        void HandleTargetedStrikeSelected(PowerUpDefinitionSO selected)
        {
            if (selected == null || selected != powerUp) return;
            if (IsRunning) return;
            Begin();
        }

        void Begin()
        {
            if (missilePrefab == null || explosionPrefab == null)
            {
                Debug.LogError("[MissileMayhem] Missile or explosion prefab is not assigned; " +
                               "aborting before the cannon gets locked.", this);
                powerUpManager?.ClearSelection();
                return;
            }

            state = State.SelectingTarget;
            arrivedMissiles = 0;
            explosionTriggered = false;
            selectedTarget = null;
            liveMissiles.Clear();

            SuspendCannon(true);

            if (targetSelector != null)
                targetSelector.BeginSelection(HandleTargetPicked);
            else
                Debug.LogError("[MissileMayhem] No MissileTargetSelector assigned; no target can be picked.", this);
        }

        void HandleTargetPicked(TargetBase target, Vector3 point)
        {
            if (state != State.SelectingTarget) return;

            state = State.LockedOn;
            selectedTarget = target;
            impactPoint = ResolveImpactPoint(target, point);

            // Only now is the charge actually spent - arming and then changing your mind while
            // still choosing costs nothing.
            powerUpManager?.ConsumeTargetedStrike(powerUp);

            SpawnCrosshair();

            sequenceRoutine = StartCoroutine(SequenceRoutine());
        }

        /// <summary>
        /// Aims at the block's collider centre rather than the point the ray happened to graze,
        /// so the blast is centred on the thing the player pointed at.
        /// </summary>
        static Vector3 ResolveImpactPoint(TargetBase target, Vector3 fallback)
        {
            if (target == null) return fallback;
            var col = target.GetComponentInChildren<Collider>();
            return col != null ? col.bounds.center : target.transform.position;
        }

        IEnumerator SequenceRoutine()
        {
            yield return new WaitForSeconds(lockOnDuration);

            LaunchMissiles();

            float waited = 0f;
            while (!explosionTriggered && waited < arrivalTimeout)
            {
                waited += Time.deltaTime;
                yield return null;
            }

            if (!explosionTriggered)
            {
                Debug.LogWarning($"[MissileMayhem] Only {arrivedMissiles}/{MissileCount} missiles " +
                                 "reported in; firing the blast on the timeout.", this);
                Detonate();
            }

            sequenceRoutine = null;
        }

        void LaunchMissiles()
        {
            state = State.Launching;

            // Held for the whole flight and cut in Detonate, so the roar hands straight over to
            // the blast instead of the two overlapping.
            if (ServiceLocator.TryGet<AudioManager>(out var audio))
                audio.PlayRocketLaunch();

            var spawn = ResolveSpawnPoint();
            var target = CurrentImpactPoint();

            var flat = target - spawn;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.0001f) flat = Vector3.forward;
            flat.Normalize();

            // Right-hand perpendicular to the run, so left/right stay correct wherever the target is.
            var right = Vector3.Cross(Vector3.up, flat).normalized;

            for (int i = 0; i < MissileCount; i++)
            {
                // -1 = left, 0 = centre, +1 = right
                int lane = i - 1;
                float delay = launchDelay * i;

                // Barely apart at the muzzle - the fan comes from the curves, not the spawn.
                var start = spawn + right * (lane * 0.1f);

                Vector3 c1, c2;
                if (lane == 0)
                {
                    c1 = start + Vector3.up * centerTrajectoryHeight;
                    c2 = target + Vector3.up * approachHeight;
                }
                else
                {
                    c1 = start + right * (lane * spreadWidth) + Vector3.up * trajectoryHeight;
                    c2 = target + right * (lane * targetSpread) + Vector3.up * approachHeight;
                }

                var missile = Instantiate(missilePrefab, start, Quaternion.identity);
                var projectile = missile.GetComponent<MissileProjectile>();
                if (projectile == null)
                {
                    Debug.LogError($"[MissileMayhem] '{missilePrefab.name}' has no MissileProjectile component.", this);
                    Destroy(missile);
                    HandleMissileArrived(null);
                    continue;
                }

                liveMissiles.Add(projectile);

                // Shorter flight for the later launches, so all three land on the same beat.
                float duration = Mathf.Max(0.1f, flightDuration - delay);
                projectile.Launch(start, c1, c2, target, duration, delay, HandleMissileArrived);
            }
        }

        void HandleMissileArrived(MissileProjectile missile)
        {
            if (missile != null) liveMissiles.Remove(missile);

            arrivedMissiles++;
            if (arrivedMissiles < MissileCount) return;

            Detonate();
        }

        void Detonate()
        {
            if (explosionTriggered) return;
            explosionTriggered = true;
            state = State.Impact;

            var centre = CurrentImpactPoint();

            RemoveCrosshair();
            SpawnExplosion(centre);

            if (ServiceLocator.TryGet<AudioManager>(out var audio))
            {
                audio.StopSustained();
                audio.PlayRocketExplosion();
            }

            CameraShaker.Request(cameraShakeStrength, cameraShakeDuration);

            ApplyBlast(centre);

            StartCoroutine(FinishRoutine());
        }

        void SpawnExplosion(Vector3 centre)
        {
            if (explosionPrefab == null) return;

            var instance = Instantiate(explosionPrefab, centre, Quaternion.identity);
            var explosion = instance.GetComponent<MissileMayhemExplosion>();
            if (explosion != null)
                explosion.SetScale(explosionRadius * explosionVisualScalePerRadius);
        }

        /// <summary>
        /// Damage goes through <see cref="TargetBase"/>, the same path a normal hit uses, so a
        /// block cleared by a missile scores, sounds and clears exactly like one the cannon hit.
        /// </summary>
        void ApplyBlast(Vector3 centre)
        {
            var damaged = new HashSet<TargetBase>();

            // The block the player actually chose is always destroyed, even if it drifted to the
            // edge of the radius while the missiles were in the air.
            if (selectedTarget != null && !selectedTarget.IsCleared)
                damaged.Add(selectedTarget);

            var hits = Physics.OverlapSphere(centre, explosionRadius, destructibleMask,
                                             QueryTriggerInteraction.Ignore);
            foreach (var hit in hits)
            {
                var target = hit.GetComponentInParent<TargetBase>();
                if (target != null && !target.IsCleared)
                    damaged.Add(target);
            }

            foreach (var target in damaged)
                target.TakeBlastDamage(explosionDamage);

            if (blastForce <= 0f) return;

            // The shockwave reaches past the crater on purpose. Bodies rest asleep in this
            // project, so they have to be woken or the impulse is ignored.
            float forceRadius = Mathf.Max(blastForceRadius, explosionRadius);
            var bodies = new HashSet<Rigidbody>();
            foreach (var hit in Physics.OverlapSphere(centre, forceRadius, ~0, QueryTriggerInteraction.Ignore))
            {
                var body = hit.attachedRigidbody;
                if (body != null && !body.isKinematic) bodies.Add(body);
            }

            foreach (var body in bodies)
            {
                body.WakeUp();
                body.AddExplosionForce(blastForce, centre, forceRadius, blastUpwardsModifier,
                                       ForceMode.Impulse);
            }
        }

        IEnumerator FinishRoutine()
        {
            if (hitStopDuration > 0f)
            {
                // Restore whatever was there rather than assuming 1, so this cannot fight a popup
                // that has the game paused.
                float previous = Time.timeScale;
                Time.timeScale = hitStopTimeScale;

                float t = 0f;
                while (t < hitStopDuration)
                {
                    t += Time.unscaledDeltaTime;
                    yield return null;
                }

                Time.timeScale = previous;
            }

            // Let the blast read before handing the cannon back.
            yield return new WaitForSeconds(0.25f);

            state = State.Finished;
            Cleanup();
            state = State.Idle;
        }

        /// <summary>Drops the sequence and hands control back without firing anything.</summary>
        public void Abort()
        {
            if (sequenceRoutine != null)
            {
                StopCoroutine(sequenceRoutine);
                sequenceRoutine = null;
            }

            foreach (var missile in liveMissiles)
                if (missile != null) Destroy(missile.gameObject);
            liveMissiles.Clear();

            // Dropping the sequence mid-flight must not leave the flight roar looping forever.
            if (ServiceLocator.TryGet<AudioManager>(out var audio))
                audio.StopSustained();

            RemoveCrosshair();
            Cleanup();
            state = State.Idle;
        }

        void Cleanup()
        {
            RemoveCrosshair();
            targetSelector?.CancelSelection();
            SuspendCannon(false);
            powerUpManager?.ClearSelection();
            selectedTarget = null;
        }

        void SpawnCrosshair()
        {
            if (targetCrosshairPrefab == null) return;

            RemoveCrosshair();
            crosshairInstance = Instantiate(targetCrosshairPrefab, CurrentImpactPoint(), Quaternion.identity);
        }

        void RemoveCrosshair()
        {
            if (crosshairInstance == null) return;
            Destroy(crosshairInstance);
            crosshairInstance = null;
        }

        void Update()
        {
            // Keep the marker on the block if the stack shifts while the missiles are in the air.
            if (crosshairInstance != null)
                crosshairInstance.transform.position = CurrentImpactPoint();
        }

        /// <summary>
        /// Follows the chosen block while it still exists, otherwise stays at the point it was
        /// standing on when it was picked.
        /// </summary>
        Vector3 CurrentImpactPoint()
        {
            if (selectedTarget != null && !selectedTarget.IsCleared)
            {
                var col = selectedTarget.GetComponentInChildren<Collider>();
                if (col != null) impactPoint = col.bounds.center;
                else impactPoint = selectedTarget.transform.position;
            }

            return impactPoint;
        }

        Vector3 ResolveSpawnPoint()
        {
            if (missileSpawnPoint != null) return missileSpawnPoint.position;
            if (launchController != null && launchController.LaunchPoint != null)
                return launchController.LaunchPoint.position;
            return transform.position;
        }

        void SuspendCannon(bool suspended)
        {
            if (aimInputController == null) return;

            if (suspended)
            {
                aimWasSuspended = aimInputController.AimingSuspended;
                aimInputController.AimingSuspended = true;
            }
            else
            {
                aimInputController.AimingSuspended = aimWasSuspended;
            }
        }

        /// <summary>
        /// Transfers the aim lock applied by the unlock tutorial to this sequence. The cannon
        /// stays locked during targeting and flight, but Cleanup restores normal aiming instead
        /// of restoring the tutorial's stale lock.
        /// </summary>
        public void AdoptTutorialCannonLock()
        {
            if (state == State.SelectingTarget)
                aimWasSuspended = false;
        }

        void OnDrawGizmosSelected()
        {
            var centre = Application.isPlaying ? impactPoint : transform.position;

            // Inner sphere is what gets destroyed, outer is what merely gets shoved.
            Gizmos.color = new Color(1f, 0.25f, 0.1f, 0.8f);
            Gizmos.DrawWireSphere(centre, explosionRadius);
            Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.3f);
            Gizmos.DrawWireSphere(centre, Mathf.Max(blastForceRadius, explosionRadius));
        }
    }
}
