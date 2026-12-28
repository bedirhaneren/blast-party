using System;
using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>Matches the scene lighting to the light painted into each background.</summary>
    [RequireComponent(typeof(Light))]
    public class ThemeLighting : MonoBehaviour
    {
        [Serializable]
        struct Preset
        {
            public string name;
            public Color lightColor;
            [Min(0f)] public float lightIntensity;
            public Color ambientColor;
        }

        [Tooltip("One per background theme, in the same order.")]
        [SerializeField] Preset[] presets;

        public void Apply(int themeIndex)
        {
            if (presets == null || themeIndex < 0 || themeIndex >= presets.Length)
            {
                Debug.LogWarning($"[ThemeLighting] No lighting preset for theme {themeIndex + 1}.", this);
                return;
            }

            var preset = presets[themeIndex];
            var sceneLight = GetComponent<Light>();
            sceneLight.color = preset.lightColor;
            sceneLight.intensity = preset.lightIntensity;
            RenderSettings.ambientLight = preset.ambientColor;
        }
    }
}
