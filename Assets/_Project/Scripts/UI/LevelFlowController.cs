using System;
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
        [SerializeField] PowerUpUnlockPopup powerUpUnlockPopup;
        [SerializeField] PowerUpManager powerUpManager;
        [SerializeField] LevelDataSO[] allLevels;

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
            resultPopup.ShowWon(stars, coinsEarned, hasNext);

            if (!wasAlreadyCompleted && powerUpManager != null && powerUpUnlockPopup != null)
            {
                var newlyUnlocked = powerUpManager.AllPowerUps.FirstOrDefault(p => p.unlockLevelId == currentLevel.levelId);
                if (newlyUnlocked != null)
                    powerUpUnlockPopup.Show(newlyUnlocked.displayName);
            }
        }

        void HandleLost()
        {
            resultPopup.ShowLost();
        }

        public void LoadNextLevel()
        {
            var current = levelLoader.CurrentLevel;
            var next = Array.Find(allLevels, l => l != null && l.levelId == current.levelId + 1);
            if (next == null) return;

            resultPopup.Hide();
            levelManager.ResetForNewLevel();
            if (powerUpManager != null) powerUpManager.ResetForNewLevel();
            levelLoader.LoadLevel(next);
        }

        public void RetryLevel()
        {
            var current = levelLoader.CurrentLevel;
            resultPopup.Hide();
            levelManager.ResetForNewLevel();
            if (powerUpManager != null) powerUpManager.ResetForNewLevel();
            levelLoader.LoadLevel(current);
        }

        public void BackToLevelSelect()
        {
            resultPopup.Hide();
            GameManager.Instance.GoToLevelSelect();
        }
    }
}
