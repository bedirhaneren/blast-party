using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using Game.Core;
using Game.Gameplay;

namespace Game.UI
{
    public class LevelFlowController : MonoBehaviour
    {
        [SerializeField] LevelManager levelManager;
        [SerializeField] LevelLoader levelLoader;
        [SerializeField] LevelResultPopup resultPopup;
        [SerializeField] WinScreenUI winScreen;
        [SerializeField] LoseScreenUI loseScreen;
        [SerializeField] PowerUpUnlockPopup powerUpUnlockPopup;
        [SerializeField] PowerUpManager powerUpManager;
        [SerializeField] NextFeatureCatalog nextFeatures;
        [SerializeField] LevelDataSO[] allLevels;
        [SerializeField] LevelLoadingScreenUI loadingScreen;
        [SerializeField, Min(0f)] float minimumLoadingDuration = 1.25f;

        Coroutine levelTransitionRoutine;

        void OnEnable()
        {
            levelManager.OnLevelWon += HandleWon;
            levelManager.OnLevelLost += HandleLost;
        }

        void OnDisable()
        {
            levelManager.OnLevelWon -= HandleWon;
            levelManager.OnLevelLost -= HandleLost;
        }

        void HandleWon(int stars)
        {
            EnsureWinServices();
            var currentLevel = levelLoader.CurrentLevel;
            var progression = ServiceLocator.Get<ProgressionManager>();

            bool wasAlreadyCompleted = progression.IsCompleted(currentLevel.levelId);
            progression.ReportLevelComplete(currentLevel.levelId, stars);

            // Coins are the reward for clearing a level, not for repeating one - otherwise the
            // first level can be farmed for an unlimited balance.
            var economy = ServiceLocator.Get<EconomyManager>();
            int coinsEarned = wasAlreadyCompleted ? 0 : economy.AwardForStars(stars);

            // Tolerate a gap in the inspector list rather than throwing mid-win.
            bool hasNext = Array.Exists(allLevels, l => l != null && l.levelId == currentLevel.levelId + 1);
            if (winScreen != null)
            {
                var teaser = nextFeatures != null
                    ? nextFeatures.GetTeaser(currentLevel.levelId)
                    : default;
                winScreen.Show(currentLevel.levelId, coinsEarned, teaser.valid, teaser.icon,
                               teaser.displayName, teaser.progress);
            }
            else
            {
                resultPopup.ShowWon(stars, coinsEarned, hasNext);
            }

            if (!wasAlreadyCompleted && powerUpManager != null && powerUpUnlockPopup != null)
            {
                var newlyUnlocked = powerUpManager.AllPowerUps.FirstOrDefault(p => p.unlockLevelId == currentLevel.levelId);
                // Mega Ball already introduces itself with the full Level 8 interactive tutorial;
                // the old green generic unlock panel is redundant and visually out of place.
                if (newlyUnlocked != null && newlyUnlocked.powerUpId != "mega_top")
                    powerUpUnlockPopup.Show(newlyUnlocked.displayName);
            }
        }

        void HandleLost()
        {
            if (loseScreen != null)
                loseScreen.Show(levelLoader.CurrentLevel != null ? levelLoader.CurrentLevel.levelId : 1);
            else
                resultPopup.ShowLost();
        }

        static void EnsureWinServices()
        {
            // Bootstrap normally registers these. Gameplay is also run directly while testing,
            // so create only the missing services at the moment the result flow needs them.
            if (!ServiceLocator.TryGet<SaveSystem>(out _))
                ServiceLocator.Register(new SaveSystem());

            if (!ServiceLocator.TryGet<ProgressionManager>(out _))
                new GameObject("ProgressionManager (Gameplay)").AddComponent<ProgressionManager>();

            if (!ServiceLocator.TryGet<EconomyManager>(out _))
                new GameObject("EconomyManager (Gameplay)").AddComponent<EconomyManager>();
        }

        public void LoadNextLevel()
        {
            var current = levelLoader.CurrentLevel;
            var next = Array.Find(allLevels, l => l != null && l.levelId == current.levelId + 1);
            if (next == null) return;

            BeginLevelTransition(next);
        }

        public void RetryLevel()
        {
            var current = levelLoader.CurrentLevel;
            BeginLevelTransition(current);
        }

        void BeginLevelTransition(LevelDataSO level)
        {
            if (level == null || levelTransitionRoutine != null) return;
            levelTransitionRoutine = StartCoroutine(LevelTransitionRoutine(level));
        }

        IEnumerator LevelTransitionRoutine(LevelDataSO level)
        {
            float shownAt = Time.unscaledTime;
            loadingScreen?.ShowImmediate();

            if (resultPopup != null) resultPopup.Hide();
            if (winScreen != null) winScreen.Hide();
            if (loseScreen != null) loseScreen.Hide();

            // Give the loading art one rendered frame before cleanup starts.
            yield return null;

            levelLoader.ClearLevel();

            // Destroy is deferred until the frame boundary. Waiting here guarantees the previous
            // level cannot coexist visually or physically with the next one.
            yield return null;
            Physics.SyncTransforms();

            levelManager.ResetForNewLevel();
            if (powerUpManager != null) powerUpManager.ResetForNewLevel();
            levelLoader.LoadLevel(level);

            // Let layout, physics and level-specific UI settle behind the loading image.
            yield return null;
            Physics.SyncTransforms();

            // Keep the transition readable even when cleanup and spawning finish almost instantly.
            float remainingDisplayTime = minimumLoadingDuration - (Time.unscaledTime - shownAt);
            if (remainingDisplayTime > 0f)
                yield return new WaitForSecondsRealtime(remainingDisplayTime);

            loadingScreen?.HideAnimated();
            levelTransitionRoutine = null;
        }

        public void BackToLevelSelect()
        {
            resultPopup.Hide();
            if (winScreen != null) winScreen.Hide();
            if (loseScreen != null) loseScreen.Hide();
            GameManager.Instance.GoToLevelSelect();
        }
    }
}
