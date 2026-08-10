using System;
using UnityEngine;

namespace Game.Gameplay
{
    public class ShotCounter : MonoBehaviour
    {
        [SerializeField] LaunchController launchController;

        public int RemainingShots { get; private set; }
        public event Action<int> OnShotsChanged;
        public event Action OnShotsExhausted;

        public void Initialize(int shotLimit)
        {
            RemainingShots = shotLimit;
            OnShotsChanged?.Invoke(RemainingShots);
        }

        void OnEnable()
        {
            if (launchController != null)
                launchController.OnLaunched += HandleShotFired;
        }

        void OnDisable()
        {
            if (launchController != null)
                launchController.OnLaunched -= HandleShotFired;
        }

        void HandleShotFired()
        {
            if (launchController != null && !launchController.LastLaunchConsumesShot) return;
            if (RemainingShots <= 0) return;

            RemainingShots = Mathf.Max(0, RemainingShots - 1);
            OnShotsChanged?.Invoke(RemainingShots);

            if (RemainingShots == 0)
                OnShotsExhausted?.Invoke();
        }
    }
}
