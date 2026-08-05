using System;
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
            progression.ReportLevelComplete(currentLevel.levelId, stars);

            var economy = ServiceLocator.Get<EconomyManager>();
            int coinsEarned = economy.AwardForStars(stars);

            bool hasNext = Array.Exists(allLevels, l => l.levelId == currentLevel.levelId + 1);
            resultPopup.ShowWon(stars, coinsEarned, hasNext);
        }

        void HandleLost()
        {
            resultPopup.ShowLost();
        }

        public void LoadNextLevel()
        {
            var current = levelLoader.CurrentLevel;
            var next = Array.Find(allLevels, l => l.levelId == current.levelId + 1);
            if (next == null) return;

            resultPopup.Hide();
            levelManager.ResetForNewLevel();
            levelLoader.LoadLevel(next);
        }

        public void RetryLevel()
        {
            var current = levelLoader.CurrentLevel;
            resultPopup.Hide();
            levelManager.ResetForNewLevel();
            levelLoader.LoadLevel(current);
        }

        public void BackToLevelSelect()
        {
            resultPopup.Hide();
            GameManager.Instance.GoToLevelSelect();
        }
    }
}
