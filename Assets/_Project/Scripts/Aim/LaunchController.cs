using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Game.Core;

namespace Game.Gameplay
{
    public class LaunchController : MonoBehaviour
    {
        [SerializeField] Transform launchPoint;
        [SerializeField] GameObject projectilePrefab;
        [SerializeField] TrajectoryLineRenderer trajectoryLineRenderer;
        [SerializeField] PowerUpManager powerUpManager;
        [SerializeField] GameObject loadedBallVisual;
        [SerializeField] ShotCounter shotCounter;

        [Header("Cannon visual aiming")]
        [Tooltip("Optional visual body whose barrel points along its local -Z axis.")]
        [SerializeField] Transform cannonVisual;

        [SerializeField] float shotSpeed = 270f;
        [SerializeField] float gravityScale = 0.15f;
        [Tooltip("When enabled, shots use the exact target direction without vertical angle limits.")]
        [SerializeField] bool unrestrictedAim = true;
        [SerializeField, Range(-45f, 0f)] private float minimumVerticalAngle = -5f;

        public event Action OnLaunched;

        readonly HashSet<string> loggedLaunchErrors = new HashSet<string>();
        readonly Vector3[] aimLine = new Vector3[2];
        bool loggedMissingShotCounter;
        Quaternion cannonRestRotation;
        Vector3 cannonRestBarrelDirection;
        bool hasCannonVisualReference;

        public Transform LaunchPoint => launchPoint;
        public bool CanLaunchWithoutShots =>
            powerUpManager != null && powerUpManager.IsUnlimitedNormalShotsActive;
        public bool LastLaunchConsumesShot { get; private set; } = true;
        public PowerUpDefinitionSO LastLaunchedPowerUp { get; private set; }

        void Awake()
        {
            if (cannonVisual == null)
                return;

            cannonRestRotation = cannonVisual.rotation;
            cannonRestBarrelDirection = -cannonVisual.forward;
            hasCannonVisualReference = cannonRestBarrelDirection.sqrMagnitude > 0.000001f;
        }

        /// <summary>Turns the cannon toward targetPoint and draws the path the shot would take.</summary>
        public void ShowAim(Vector3 targetPoint)
        {
            if (launchPoint == null) return;

            var origin = launchPoint.position;
            var direction = ResolveLaunchDirection(targetPoint - origin);
            if (direction.sqrMagnitude <= 0.000001f) return;

            AimCannonVisual(direction);

            if (trajectoryLineRenderer == null) return;

            // The ball holds a straight line until it draws level with the target point, so the
            // preview ends there too - even when the angle limit bends the shot away from it.
            float reach = Mathf.Max(0f, Vector3.Dot(targetPoint - origin, direction));
            aimLine[0] = origin;
            aimLine[1] = origin + direction * reach;
            trajectoryLineRenderer.Show(aimLine);
        }

        public void HideAim()
        {
            if (trajectoryLineRenderer != null)
                trajectoryLineRenderer.Hide();
        }

        /// <summary>Launches a projectile from launchPoint straight toward targetPoint.</summary>
        public void LaunchAt(Vector3 targetPoint)
        {
            if (launchPoint == null)
            {
                LogLaunchErrorOnce("launchPoint", "LaunchPoint is not assigned.");
                return;
            }

            var rawDirection = targetPoint - launchPoint.position;
            if (rawDirection.sqrMagnitude <= 0.000001f)
            {
                LogLaunchErrorOnce("direction", "Target point is too close to LaunchPoint.");
                return;
            }

            if (projectilePrefab == null)
            {
                LogLaunchErrorOnce("defaultPrefab", "Default projectile prefab is not assigned.");
                return;
            }

            GameObject candidatePrefab = projectilePrefab;
            if (!CanLaunchWithoutShots && powerUpManager != null && powerUpManager.SelectedPowerUp != null &&
                powerUpManager.SelectedPowerUp.projectilePrefabOverride != null)
            {
                candidatePrefab = powerUpManager.SelectedPowerUp.projectilePrefabOverride;
            }

            if (candidatePrefab.GetComponent<Rigidbody>() == null || candidatePrefab.GetComponent<Projectile>() == null)
            {
                LogLaunchErrorOnce(candidatePrefab.GetInstanceID().ToString(),
                    $"Projectile prefab '{candidatePrefab.name}' must contain Rigidbody and Projectile components.");
                return;
            }

            var targetDirection = ResolveLaunchDirection(rawDirection);
            if (targetDirection.sqrMagnitude <= 0.000001f)
            {
                LogLaunchErrorOnce("clampedDirection", "Could not produce a valid launch direction.");
                return;
            }

            var velocity = targetDirection * shotSpeed;

            GameObject prefabToUse = projectilePrefab;
            LastLaunchedPowerUp = powerUpManager != null ? powerUpManager.SelectedPowerUp : null;
            if (powerUpManager != null)
                prefabToUse = powerUpManager.ConsumeSelectedProjectile(projectilePrefab);

            if (prefabToUse == null)
            {
                LogLaunchErrorOnce("selectedPrefab", "Selected projectile prefab is null.");
                return;
            }

            var projectile = Instantiate(prefabToUse, launchPoint.position, Quaternion.identity);
            var rb = projectile.GetComponent<Rigidbody>();
            var proj = projectile.GetComponent<Projectile>();
            if (rb == null || proj == null)
            {
                LogLaunchErrorOnce(prefabToUse.GetInstanceID().ToString() + "-runtime",
                    $"Instantiated projectile '{prefabToUse.name}' is missing Rigidbody or Projectile; destroying invalid instance.");
                Destroy(projectile);
                return;
            }

            rb.linearVelocity = velocity;
            rb.angularVelocity = Vector3.zero;

            AimCannonVisual(targetDirection);

            proj.GravityScale = gravityScale;
            proj.HoldLineUntil(targetPoint, targetDirection);

            HideAim();

            if (ServiceLocator.TryGet<AudioManager>(out var audio))
                audio.PlayLaunch();

            if (loadedBallVisual != null)
            {
                loadedBallVisual.SetActive(false);
                StartCoroutine(RestoreLoadedBallNextFrame());
            }

            LastLaunchConsumesShot = !CanLaunchWithoutShots;
            OnLaunched?.Invoke();
        }

        void AimCannonVisual(Vector3 targetDirection)
        {
            if (!hasCannonVisualReference || targetDirection.sqrMagnitude <= 0.000001f)
                return;

            Quaternion aimDelta = Quaternion.FromToRotation(
                cannonRestBarrelDirection,
                targetDirection.normalized);

            cannonVisual.rotation = aimDelta * cannonRestRotation;
        }

        Vector3 ResolveLaunchDirection(Vector3 rawDirection)
        {
            return unrestrictedAim ? rawDirection.normalized : ClampVerticalDirection(rawDirection);
        }

        Vector3 ClampVerticalDirection(Vector3 rawDirection)
        {
            var horizontal = Vector3.ProjectOnPlane(rawDirection, Vector3.up);
            float horizontalMagnitude = horizontal.magnitude;

            if (horizontalMagnitude <= 0.0001f)
            {
                if (rawDirection.y > 0f)
                    return Vector3.up;

                horizontal = Vector3.ProjectOnPlane(launchPoint.forward, Vector3.up);
                if (horizontal.sqrMagnitude <= 0.000001f)
                    horizontal = Vector3.forward;

                horizontalMagnitude = horizontal.magnitude;
            }

            float verticalAngle = Mathf.Atan2(rawDirection.y, horizontalMagnitude) * Mathf.Rad2Deg;
            float clampedAngle = Mathf.Max(verticalAngle, minimumVerticalAngle);
            float angleRadians = clampedAngle * Mathf.Deg2Rad;

            return (horizontal.normalized * Mathf.Cos(angleRadians) +
                    Vector3.up * Mathf.Sin(angleRadians)).normalized;
        }

        void LogLaunchErrorOnce(string key, string message)
        {
            if (loggedLaunchErrors.Add(key))
                Debug.LogError($"[LaunchController] {message}", this);
        }

        IEnumerator RestoreLoadedBallNextFrame()
        {
            yield return null;

            if (loadedBallVisual == null) yield break;

            if (shotCounter == null)
            {
                if (!loggedMissingShotCounter)
                {
                    loggedMissingShotCounter = true;
                    Debug.LogError("[LaunchController] ShotCounter is not assigned; keeping the loaded-ball preview hidden after launch.", this);
                }

                yield break;
            }

            loadedBallVisual.SetActive(shotCounter.RemainingShots > 0);
        }
    }
}
