using System;
using System.Collections;
using UnityEngine;
using Game.Core;

namespace Game.Gameplay
{
    public class LevelManager : MonoBehaviour
    {
        [SerializeField] LevelLoader levelLoader;
        [SerializeField] ShotCounter shotCounter;
        [SerializeField] AimInputController aimInputController;
        [SerializeField] PowerUpManager powerUpManager;
        [SerializeField] float loseCheckDelay = 2.5f;

        public event Action<int> OnLevelWon;
        public event Action OnLevelLost;

        bool levelEnded;

        void Start()
        {
            if (TargetRegistry.Instance != null)
                TargetRegistry.Instance.OnRemainingChanged += CheckWinCondition;

            if (shotCounter != null)
                shotCounter.OnShotsExhausted += HandleShotsExhausted;
        }

        void OnDestroy()
        {
            if (TargetRegistry.Instance != null)
                TargetRegistry.Instance.OnRemainingChanged -= CheckWinCondition;

            if (shotCounter != null)
                shotCounter.OnShotsExhausted -= HandleShotsExhausted;
        }

        public void ResetForNewLevel()
        {
            levelEnded = false;
            if (aimInputController != null)
                aimInputController.enabled = true;
        }

        void CheckWinCondition()
        {
            if (levelEnded) return;
            if (TargetRegistry.Instance == null) return;
            if (!TargetRegistry.Instance.HasTargets) return;

            if (TargetRegistry.Instance.RemainingCount == 0)
            {
                int remaining = shotCounter != null ? shotCounter.RemainingShots : 0;
                int stars = 0;
                if (levelLoader != null && levelLoader.CurrentLevel != null)
                    stars = StarScoreCalculator.Calculate(remaining, levelLoader.CurrentLevel.starThresholds);

                Debug.Log($"[LevelManager] Level Won - {stars} star(s), {remaining} shot(s) remaining.");
                EndLevel();
                if (ServiceLocator.TryGet<AudioManager>(out var audio))
                    audio.PlayLevelWon();
                OnLevelWon?.Invoke(stars);
            }
        }

        void HandleShotsExhausted()
        {
            StartCoroutine(DelayedLoseCheck());
        }

        IEnumerator DelayedLoseCheck()
        {
            yield return new WaitForSeconds(loseCheckDelay);

            if (powerUpManager != null && powerUpManager.IsUnlimitedNormalShotsActive)
            {
                while (powerUpManager.IsUnlimitedNormalShotsActive)
                    yield return null;

                // Give the final free projectile the same settle window as an ordinary last shot.
                yield return new WaitForSeconds(loseCheckDelay);
            }

            if (levelEnded) yield break;
            if (TargetRegistry.Instance == null) yield break;
            if (shotCounter != null && shotCounter.RemainingShots > 0) yield break;

            if (TargetRegistry.Instance.RemainingCount > 0)
            {
                Debug.Log("[LevelManager] Level Lost - out of shots with targets remaining.");
                EndLevel();
                if (ServiceLocator.TryGet<AudioManager>(out var audio))
                    audio.PlayLevelLost();
                OnLevelLost?.Invoke();
            }
        }

        void EndLevel()
        {
            levelEnded = true;

            if (aimInputController != null)
                aimInputController.enabled = false;
        }
    }
}
