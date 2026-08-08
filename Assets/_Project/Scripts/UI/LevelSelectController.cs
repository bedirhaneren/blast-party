using UnityEngine;
using UnityEngine.UI;
using Game.Core;
using Game.Gameplay;

namespace Game.UI
{
    public class LevelSelectController : MonoBehaviour
    {
        [SerializeField] LevelDataSO[] levels;
        [SerializeField] RectTransform buttonContainer;

        void Start()
        {
            BuildButtons();
        }

        void BuildButtons()
        {
            var progression = ServiceLocator.Get<ProgressionManager>();

            foreach (var level in levels)
            {
                // A gap in the inspector list should cost one button, not the whole screen.
                if (level == null)
                {
                    Debug.LogWarning($"[LevelSelectController] Empty slot in the level list on '{name}'; skipping it.", this);
                    continue;
                }

                var buttonGo = new GameObject($"LevelButton_{level.levelId}", typeof(RectTransform), typeof(Image), typeof(Button));
                buttonGo.transform.SetParent(buttonContainer, false);

                var textGo = new GameObject("Label", typeof(RectTransform));
                textGo.transform.SetParent(buttonGo.transform, false);
                var textRect = textGo.GetComponent<RectTransform>();
                textRect.anchorMin = Vector2.zero;
                textRect.anchorMax = Vector2.one;
                textRect.offsetMin = Vector2.zero;
                textRect.offsetMax = Vector2.zero;

                var text = textGo.AddComponent<Text>();
                text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                text.alignment = TextAnchor.MiddleCenter;
                text.color = Color.black;
                text.fontSize = 20;

                bool unlocked = progression.IsUnlocked(level.levelId);
                int stars = progression.GetBestStars(level.levelId);

                text.text = unlocked
                    ? $"{level.levelId}\n{new string('*', stars)}{new string('-', Mathf.Max(0, 3 - stars))}"
                    : "LOCKED";

                var image = buttonGo.GetComponent<Image>();
                image.color = unlocked ? new Color(0.35f, 0.75f, 0.45f) : new Color(0.55f, 0.55f, 0.55f);

                var button = buttonGo.GetComponent<Button>();
                button.interactable = unlocked;

                var capturedLevel = level;
                button.onClick.AddListener(() => SelectLevel(capturedLevel));
            }
        }

        void SelectLevel(LevelDataSO level)
        {
            LevelSelection.PendingLevel = level;
            GameManager.Instance.GoToGameplay();
        }

        public void OnHomePressed()
        {
            GameManager.Instance.GoToMainMenu();
        }
    }
}
