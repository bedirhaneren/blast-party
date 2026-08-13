using UnityEngine;
using Game.Core;
using Game.Gameplay;

namespace Game.UI
{
    public class LevelSelectController : MonoBehaviour
    {
        [SerializeField] LevelDataSO[] levels;
        [SerializeField] RectTransform buttonContainer;
        [SerializeField] LevelButtonUI buttonPrefab;

        void Awake()
        {
            EnsureProgressionService();
        }

        void Start()
        {
            BuildButtons();
        }

        void BuildButtons()
        {
            if (buttonPrefab == null || buttonContainer == null)
            {
                Debug.LogError($"[LevelSelectController] Button prefab or container is not assigned on '{name}'.", this);
                return;
            }

            var progression = ServiceLocator.Get<ProgressionManager>();

            foreach (var level in levels)
            {
                // A gap in the inspector list should cost one button, not the whole screen.
                if (level == null)
                {
                    Debug.LogWarning($"[LevelSelectController] Empty slot in the level list on '{name}'; skipping it.", this);
                    continue;
                }

                var card = Instantiate(buttonPrefab, buttonContainer);
                card.name = $"LevelButton_{level.levelId}";

                var captured = level;
                card.Bind(
                    level.levelId,
                    progression.IsUnlocked(level.levelId),
                    progression.IsCompleted(level.levelId),
                    progression.GetBestStars(level.levelId),
                    () => SelectLevel(captured));
            }
        }

        void SelectLevel(LevelDataSO level)
        {
            LevelSelection.PendingLevel = level;
            GameManager.EnsureExists().GoToGameplay();
        }

        public void OnHomePressed()
        {
            GameManager.EnsureExists().GoToMainMenu();
        }

        static void EnsureProgressionService()
        {
            // Bootstrap owns these in the normal flow. This keeps LevelSelect usable when the
            // scene is opened directly in the editor or as an isolated Web build test.
            if (!ServiceLocator.TryGet<SaveSystem>(out _))
                ServiceLocator.Register(new SaveSystem());

            if (!ServiceLocator.TryGet<ProgressionManager>(out _))
                new GameObject("ProgressionManager (LevelSelect)").AddComponent<ProgressionManager>();
        }
    }
}
