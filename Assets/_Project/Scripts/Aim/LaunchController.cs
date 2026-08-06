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

        [SerializeField] float shotSpeed = 270f;
        [SerializeField] float gravityScale = 0.15f;

        public event Action OnLaunched;

        readonly HashSet<string> loggedLaunchErrors = new HashSet<string>();

        public Transform LaunchPoint => launchPoint;

        /// <summary>Launches a projectile from launchPoint straight toward targetPoint.</summary>
        public void LaunchAt(Vector3 targetPoint)
        {
            if (launchPoint == null)
            {
                LogLaunchErrorOnce("launchPoint", "LaunchPoint is not assigned.");
                return;
            }

            var direction = targetPoint - launchPoint.position;
            if (direction.sqrMagnitude <= 0.000001f)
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
            if (powerUpManager != null && powerUpManager.SelectedPowerUp != null &&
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

            var targetDirection = direction.normalized;
            var velocity = targetDirection * shotSpeed;

            GameObject prefabToUse = projectilePrefab;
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

            proj.GravityScale = gravityScale;

            if (trajectoryLineRenderer != null)
                trajectoryLineRenderer.Hide();

            if (ServiceLocator.TryGet<AudioManager>(out var audio))
                audio.PlayLaunch();

            if (loadedBallVisual != null)
            {
                loadedBallVisual.SetActive(false);
                StartCoroutine(RestoreLoadedBallNextFrame());
            }

            OnLaunched?.Invoke();
        }

        void LogLaunchErrorOnce(string key, string message)
        {
            if (loggedLaunchErrors.Add(key))
                Debug.LogError($"[LaunchController] {message}", this);
        }

        IEnumerator RestoreLoadedBallNextFrame()
        {
            yield return null;
            if (loadedBallVisual != null)
                loadedBallVisual.SetActive(true);
        }
    }
}
