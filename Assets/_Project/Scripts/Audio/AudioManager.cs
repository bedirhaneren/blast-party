using System.Collections.Generic;
using UnityEngine;
using Game.Core;

namespace Game.Gameplay
{
    public class AudioManager : MonoBehaviour
    {
        const string SaveKey = "audio_settings";

        [SerializeField] AudioLibrarySO library;
        [Tooltip("Kept low so the music sits under the gameplay sounds.")]
        [SerializeField, Range(0f, 1f)] float musicVolume = 0.35f;

        AudioSource musicSource;
        AudioSource sfxSource;
        /// <summary>
        /// For sounds that have to be held and then cut on cue - the missile flight, for one.
        /// PlayOneShot cannot be stopped once fired, so those need a source of their own.
        /// </summary>
        AudioSource sustainedSfxSource;
        AudioSettingsData settings;

        const int MaxConcurrentInstancesPerClip = 3;
        readonly Dictionary<AudioClip, List<double>> activeClipEndTimes =
            new Dictionary<AudioClip, List<double>>();

        public bool MusicEnabled => settings.musicEnabled;
        public bool SfxEnabled => settings.sfxEnabled;

        void Awake()
        {
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;
            musicSource.volume = musicVolume;

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.loop = false;
            sfxSource.playOnAwake = false;

            sustainedSfxSource = gameObject.AddComponent<AudioSource>();
            sustainedSfxSource.loop = true;
            sustainedSfxSource.playOnAwake = false;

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

            // A held sound would otherwise keep playing after the player turned sfx off.
            if (!isEnabled) StopSustained();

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

            double now = AudioSettings.dspTime;
            if (!activeClipEndTimes.TryGetValue(clip, out var endTimes))
            {
                endTimes = new List<double>(MaxConcurrentInstancesPerClip);
                activeClipEndTimes.Add(clip, endTimes);
            }

            // Remove instances whose playback window has elapsed. A new call may overlap the
            // previous ones, but the fourth simultaneous copy of the same clip is suppressed.
            for (int i = endTimes.Count - 1; i >= 0; i--)
            {
                if (endTimes[i] <= now)
                    endTimes.RemoveAt(i);
            }

            if (endTimes.Count >= MaxConcurrentInstancesPerClip)
                return;

            endTimes.Add(now + clip.length);
            sfxSource.PlayOneShot(clip);
        }

        public void PlayLaunch() => PlaySfx(library != null ? library.launchClip : null);
        public void PlayImpact() => PlaySfx(library != null ? library.impactClip : null);
        public void PlayTargetCleared() => PlaySfx(library != null ? library.targetClearedClip : null);
        public void PlayLevelWon() => PlaySfx(library != null ? library.levelWonClip : null);
        public void PlayLevelLost() => PlaySfx(library != null ? library.levelLostClip : null);
        public void PlayPowerUpUse() => PlaySfx(library != null ? library.powerUpUseClip : null);
        public void PlayUiClick() => PlaySfx(library != null ? library.uiClickClip : null);
        public void PlayExplosion() => PlaySfx(library != null ? library.explosionClip : null);
        public void PlayRocketExplosion() => PlaySfx(library != null ? library.rocketExplosionClip : null);

        /// <summary>
        /// Starts the missile flight sound and holds it. Loops, so the length of the clip does not
        /// have to match the flight time. Always paired with <see cref="StopSustained"/>.
        /// </summary>
        public void PlayRocketLaunch() => PlaySustained(library != null ? library.rocketLaunchClip : null);

        void PlaySustained(AudioClip clip)
        {
            if (!settings.sfxEnabled || clip == null || sustainedSfxSource == null) return;

            sustainedSfxSource.clip = clip;
            sustainedSfxSource.time = 0f;
            sustainedSfxSource.Play();
        }

        /// <summary>Cuts whatever is being held. Safe to call when nothing is playing.</summary>
        public void StopSustained()
        {
            if (sustainedSfxSource == null) return;
            sustainedSfxSource.Stop();
            sustainedSfxSource.clip = null;
        }
        public void PlayBreak(TargetBreakSound sound)
        {
            if (library == null) return;
            switch (sound)
            {
                case TargetBreakSound.Glass: PlaySfx(library.glassBreakClip); break;
                case TargetBreakSound.Ice: PlaySfx(library.iceBreakClip); break;
                default: PlaySfx(library.woodBreakClip); break;
            }
        }
    }
}
