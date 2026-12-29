using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Game.Gameplay;

namespace Game.UI
{
    public class GameplayBackgroundTheme : MonoBehaviour
    {
        [SerializeField] LevelLoader levelLoader;
        [SerializeField] RawImage backgroundImage;
        [SerializeField] AspectRatioFitter aspectRatioFitter;
        [SerializeField] Texture[] backgrounds;
        [SerializeField, Min(1)] int levelsPerTheme = 10;
        [SerializeField] ThemeLighting themeLighting;

        int appliedThemeIndex = -1;

        void OnEnable()
        {
            if (levelLoader != null)
                levelLoader.OnLevelLoaded += ApplyForLevel;
        }

        void OnDisable()
        {
            if (levelLoader != null)
                levelLoader.OnLevelLoaded -= ApplyForLevel;
        }

        IEnumerator Start()
        {
            if (!HasRequiredReferences())
            {
                enabled = false;
                yield break;
            }

            while (levelLoader.CurrentLevel == null)
                yield return null;

            ApplyForLevel(levelLoader.CurrentLevel);
        }

        void ApplyForLevel(LevelDataSO level)
        {
            if (level == null || backgrounds == null || backgrounds.Length == 0)
                return;

            int themeIndex = Mathf.Clamp(
                (Mathf.Max(1, level.levelId) - 1) / Mathf.Max(1, levelsPerTheme),
                0,
                backgrounds.Length - 1);

            if (themeIndex == appliedThemeIndex && backgroundImage.texture == backgrounds[themeIndex])
                return;

            Texture selected = backgrounds[themeIndex];
            if (selected == null)
            {
                Debug.LogWarning($"[GameplayBackgroundTheme] Background {themeIndex + 1} is not assigned.", this);
                return;
            }

            appliedThemeIndex = themeIndex;
            backgroundImage.texture = selected;
            backgroundImage.uvRect = new Rect(0f, 0f, 1f, 1f);
            if (themeLighting != null)
                themeLighting.Apply(themeIndex);

            if (aspectRatioFitter != null && selected.height > 0)
                aspectRatioFitter.aspectRatio = (float)selected.width / selected.height;
        }

        bool HasRequiredReferences()
        {
            bool valid = levelLoader != null && backgroundImage != null &&
                         backgrounds != null && backgrounds.Length > 0;
            if (!valid)
                Debug.LogError("[GameplayBackgroundTheme] Required reference is missing; background themes disabled.", this);
            return valid;
        }
    }
}
