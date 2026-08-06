using UnityEngine;
using Game.Core;

namespace Game.Gameplay
{
    public class AudioManager : MonoBehaviour
    {
        const string SaveKey = "audio_settings";

        [SerializeField] AudioLibrarySO library;

        AudioSource musicSource;
        AudioSource sfxSource;
        AudioSettingsData settings;

        public bool MusicEnabled => settings.musicEnabled;
        public bool SfxEnabled => settings.sfxEnabled;

        void Awake()
        {
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.loop = false;
            sfxSource.playOnAwake = false;

            var saveSystem = ServiceLocator.Get<SaveSystem>();
            if (!saveSystem.TryLoad(SaveKey, out settings) || settings == null)
                settings = new AudioSettingsData();

            ServiceLocator.Register(this);
            ApplyMusicState();
        }

        void Start()
        {
            if (library != null && library.backgroundMusic != null)
            {
                musicSource.clip = library.backgroundMusic;
                if (settings.musicEnabled)
                    musicSource.Play();
            }
        }

        public void SetMusicEnabled(bool isEnabled)
        {
            settings.musicEnabled = isEnabled;
            ApplyMusicState();
            Save();
        }

        public void SetSfxEnabled(bool isEnabled)
        {
            settings.sfxEnabled = isEnabled;
            Save();
        }

        void ApplyMusicState()
        {
            if (settings.musicEnabled)
            {
                if (musicSource.clip != null && !musicSource.isPlaying)
                    musicSource.Play();
            }
            else
            {
                musicSource.Pause();
            }
        }

        void Save()
        {
            ServiceLocator.Get<SaveSystem>().Save(SaveKey, settings);
        }

        void PlaySfx(AudioClip clip)
        {
            if (!settings.sfxEnabled || clip == null) return;
            sfxSource.PlayOneShot(clip);
        }

        public void PlayLaunch() => PlaySfx(library != null ? library.launchClip : null);
        public void PlayImpact() => PlaySfx(library != null ? library.impactClip : null);
        public void PlayTargetCleared() => PlaySfx(library != null ? library.targetClearedClip : null);
        public void PlayLevelWon() => PlaySfx(library != null ? library.levelWonClip : null);
        public void PlayLevelLost() => PlaySfx(library != null ? library.levelLostClip : null);
        public void PlayPowerUpUse() => PlaySfx(library != null ? library.powerUpUseClip : null);
        public void PlayUiClick() => PlaySfx(library != null ? library.uiClickClip : null);
    }
}
