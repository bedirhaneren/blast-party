using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Game.Core;
using Game.Gameplay;

namespace Game.UI
{
    /// <summary>
    /// In-game settings: a gear in the corner opens a panel with the music and SFX toggles.
    /// Talks to <see cref="AudioManager"/> directly so the gameplay screen does not depend on
    /// the main menu's settings wiring.
    /// </summary>
    public class SettingsPanelUI : MonoBehaviour
    {
        [SerializeField] GameObject panelRoot;
        [SerializeField] RectTransform popTarget;
        [SerializeField] Button openButton;
        [SerializeField] Button closeButton;

        [Header("Music row")]
        [SerializeField] Button musicButton;
        [SerializeField] Image musicPill;
        [SerializeField] TMP_Text musicLabel;

        [Header("SFX row")]
        [SerializeField] Button sfxButton;
        [SerializeField] Image sfxPill;
        [SerializeField] TMP_Text sfxLabel;

        [Header("Main menu")]
        [Tooltip("Off on the main menu itself, where there is nowhere to go back to.")]
        [SerializeField] bool showMainMenuButton = true;
        [SerializeField] Button mainMenuButton;

        [Header("Behaviour")]
        [SerializeField] bool pauseWhileOpen = true;
        [SerializeField] Color onColor = new Color(0.24f, 0.76f, 0.44f);
        [SerializeField] Color offColor = new Color(0.34f, 0.35f, 0.42f);
        [SerializeField] string onText = "AÇIK";
        [SerializeField] string offText = "KAPALI";
        [SerializeField] float popDuration = 0.18f;

        bool isOpen;
        float cachedTimeScale = 1f;
        Coroutine popRoutine;

        void Awake()
        {
            if (panelRoot == null || popTarget == null || openButton == null || closeButton == null ||
                musicButton == null || musicPill == null || musicLabel == null ||
                sfxButton == null || sfxPill == null || sfxLabel == null)
            {
                Debug.LogError($"[SettingsPanelUI] Missing reference(s) on '{name}'. Disabling.", this);
                enabled = false;
                return;
            }

            openButton.onClick.AddListener(Open);
            closeButton.onClick.AddListener(Close);
            musicButton.onClick.AddListener(ToggleMusic);
            sfxButton.onClick.AddListener(ToggleSfx);

            if (mainMenuButton != null)
            {
                mainMenuButton.gameObject.SetActive(showMainMenuButton);
                if (showMainMenuButton)
                    mainMenuButton.onClick.AddListener(GoToMainMenu);
            }

            panelRoot.SetActive(false);
        }

        void OnDestroy()
        {
            if (openButton != null) openButton.onClick.RemoveListener(Open);
            if (closeButton != null) closeButton.onClick.RemoveListener(Close);
            if (musicButton != null) musicButton.onClick.RemoveListener(ToggleMusic);
            if (sfxButton != null) sfxButton.onClick.RemoveListener(ToggleSfx);
            if (mainMenuButton != null) mainMenuButton.onClick.RemoveListener(GoToMainMenu);
        }

        void GoToMainMenu()
        {
            // Close first: it restores the time scale, so the menu is not left frozen.
            Close();

            if (GameManager.Instance == null)
            {
                // Gameplay can be started directly while iterating in the Editor. In that case
                // Bootstrap never ran, so rebuild the normal application flow before returning.
                SceneManager.LoadScene("Bootstrap", LoadSceneMode.Single);
                return;
            }

            GameManager.Instance.GoToMainMenu();
        }

        // Never leave the game frozen if this object goes away while the panel is open.
        void OnDisable()
        {
            RestoreTimeScale();
        }

        public void Open()
        {
            if (isOpen) return;
            isOpen = true;

            if (pauseWhileOpen)
            {
                cachedTimeScale = Time.timeScale;
                Time.timeScale = 0f;
            }

            panelRoot.SetActive(true);
            Refresh();

            if (popRoutine != null) StopCoroutine(popRoutine);
            popRoutine = StartCoroutine(PopRoutine());
        }

        public void Close()
        {
            if (!isOpen) return;
            isOpen = false;

            if (popRoutine != null) { StopCoroutine(popRoutine); popRoutine = null; }
            popTarget.localScale = Vector3.one;

            panelRoot.SetActive(false);
            RestoreTimeScale();
        }

        void RestoreTimeScale()
        {
            if (!pauseWhileOpen) return;
            if (Time.timeScale != 0f) return;
            Time.timeScale = cachedTimeScale <= 0f ? 1f : cachedTimeScale;
        }

        void ToggleMusic()
        {
            if (!ServiceLocator.TryGet<AudioManager>(out var audio)) return;
            audio.SetMusicEnabled(!audio.MusicEnabled);
            Refresh();
        }

        void ToggleSfx()
        {
            if (!ServiceLocator.TryGet<AudioManager>(out var audio)) return;
            audio.SetSfxEnabled(!audio.SfxEnabled);
            Refresh();
        }

        void Refresh()
        {
            if (!ServiceLocator.TryGet<AudioManager>(out var audio))
            {
                Debug.LogWarning("[SettingsPanelUI] AudioManager is not registered; toggles will not reflect real state.", this);
                return;
            }

            ApplyRow(musicPill, musicLabel, audio.MusicEnabled);
            ApplyRow(sfxPill, sfxLabel, audio.SfxEnabled);
        }

        void ApplyRow(Image pill, TMP_Text label, bool value)
        {
            pill.color = value ? onColor : offColor;
            label.text = value ? onText : offText;
        }

        IEnumerator PopRoutine()
        {
            float t = 0f;
            while (t < popDuration)
            {
                // Unscaled, because opening the panel is what stopped the clock.
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / popDuration);
                popTarget.localScale = Vector3.one * Mathf.Lerp(0.88f, 1f, k * k * (3f - 2f * k));
                yield return null;
            }

            popTarget.localScale = Vector3.one;
            popRoutine = null;
        }
    }
}
