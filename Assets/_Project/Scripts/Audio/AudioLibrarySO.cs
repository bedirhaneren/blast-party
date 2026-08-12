using UnityEngine;

namespace Game.Gameplay
{
    [CreateAssetMenu(fileName = "AudioLibrary", menuName = "BlastParty/Audio Library")]
    public class AudioLibrarySO : ScriptableObject
    {
        public AudioClip backgroundMusic;
        public AudioClip launchClip;
        public AudioClip impactClip;
        public AudioClip targetClearedClip;
        public AudioClip levelWonClip;
        public AudioClip levelLostClip;
        public AudioClip powerUpUseClip;
        public AudioClip uiClickClip;
        [Header("Gameplay material sounds")]
        public AudioClip glassBreakClip;
        public AudioClip iceBreakClip;
        public AudioClip woodBreakClip;
        public AudioClip explosionClip;

        [Header("Missile Mayhem")]
        [Tooltip("Held while the rockets are in the air, then cut the moment they land.")]
        public AudioClip rocketLaunchClip;
        public AudioClip rocketExplosionClip;
    }
}
