using UnityEngine;
using UnityEngine.UI;
using Game.Core;
using Game.Gameplay;

namespace Game.UI
{
    public class SettingsController : MonoBehaviour
    {
        [SerializeField] Text musicButtonLabel;
        [SerializeField] Text sfxButtonLabel;

        public void Show()
        {
            gameObject.SetActive(true);
            RefreshLabels();
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        public void OnMusicTogglePressed()
        {
            var audio = ServiceLocator.Get<AudioManager>();
            audio.SetMusicEnabled(!audio.MusicEnabled);
            RefreshLabels();
        }

        public void OnSfxTogglePressed()
        {
            var audio = ServiceLocator.Get<AudioManager>();
            audio.SetSfxEnabled(!audio.SfxEnabled);
            RefreshLabels();
        }

        void RefreshLabels()
        {
            var audio = ServiceLocator.Get<AudioManager>();
            musicButtonLabel.text = "Music: " + (audio.MusicEnabled ? "ON" : "OFF");
            sfxButtonLabel.text = "SFX: " + (audio.SfxEnabled ? "ON" : "OFF");
        }
    }
}
