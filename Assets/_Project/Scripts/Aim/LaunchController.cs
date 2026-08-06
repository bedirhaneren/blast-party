using System;
using System.Collections;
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
        [SerializeField] float groundY = 0f;

        public event Action OnLaunched;

        readonly TrajectoryPredictor predictor = new TrajectoryPredictor();

        public void Launch(Vector3 direction)
        {
            var velocity = direction.normalized * shotSpeed;

            GameObject prefabToUse = projectilePrefab;
            if (powerUpManager != null)
                prefabToUse = powerUpManager.ConsumeSelectedProjectile(projectilePrefab);

            var projectile = Instantiate(prefabToUse, launchPoint.position, Quaternion.identity);
            var rb = projectile.GetComponent<Rigidbody>();
            rb.linearVelocity = velocity;

            var proj = projectile.GetComponent<Projectile>();
            if (proj != null)
                proj.GravityScale = gravityScale;

            var points = predictor.Predict(launchPoint.position, velocity, Physics.gravity * gravityScale, groundY);
            trajectoryLineRenderer.Show(points);

            if (ServiceLocator.TryGet<AudioManager>(out var audio))
                audio.PlayLaunch();

            if (loadedBallVisual != null)
            {
                loadedBallVisual.SetActive(false);
                StartCoroutine(RestoreLoadedBallNextFrame());
            }

            OnLaunched?.Invoke();
        }

        IEnumerator RestoreLoadedBallNextFrame()
        {
            yield return null;
            if (loadedBallVisual != null)
                loadedBallVisual.SetActive(true);
        }
    }
}
