using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Game.Core;

namespace Game.Gameplay
{
    public class PowerUpManager : MonoBehaviour
    {
        [SerializeField] PowerUpDefinitionSO[] allPowerUps;
        [Tooltip("A power-up belongs to its introduction level onwards, so the slot needs to know " +
                 "which level is being played, not just how far the player has got.")]
        [SerializeField] LevelLoader levelLoader;

        public PowerUpDefinitionSO SelectedPowerUp { get; private set; }
        public PowerUpDefinitionSO ActiveTimedPowerUp { get; private set; }

        public bool IsUnlimitedNormalShotsActive =>
            ActiveTimedPowerUp != null &&
            ActiveTimedPowerUp.effectType == PowerUpEffectType.UnlimitedNormalShots;

        public float ActiveTimeRemaining => ActiveTimedPowerUp == null
            ? 0f
            : Mathf.Max(0f, activeUntil - Time.unscaledTime);

        readonly Dictionary<string, int> remainingCharges = new Dictionary<string, int>();
        Coroutine timedEffectRoutine;
        float activeUntil;

        void Awake()
        {
            ResetForNewLevel();
        }

        public IEnumerable<PowerUpDefinitionSO> AllPowerUps => allPowerUps;

        public bool IsUnlocked(PowerUpDefinitionSO powerUp)
        {
            if (powerUp == null) return false;
            if (powerUp.unlockLevelId <= 0) return true;

            // Tied to the level being played rather than to progress: replaying an earlier level
            // shows the slot locked again, so the level that teaches the power-up stays the first
            // place it can ever be used. Locked until the level is known, or a player who is past
            // the unlock flashes an open slot on the first frame of an earlier level.
            if (levelLoader != null)
            {
                var level = levelLoader.CurrentLevel;
                return level != null && level.levelId >= powerUp.unlockLevelId;
            }

            // No level context at all (menus, tests): fall back to how far the player has reached.
            return ServiceLocator.TryGet<ProgressionManager>(out var progression) &&
                   progression.IsUnlocked(powerUp.unlockLevelId);
        }

        public int GetRemainingCharges(PowerUpDefinitionSO powerUp)
        {
            return remainingCharges.TryGetValue(powerUp.powerUpId, out int charges) ? charges : 0;
        }

        public void ResetForNewLevel()
        {
            if (timedEffectRoutine != null)
                StopCoroutine(timedEffectRoutine);

            timedEffectRoutine = null;
            ActiveTimedPowerUp = null;
            activeUntil = 0f;
            SelectedPowerUp = null;
            remainingCharges.Clear();
            if (allPowerUps == null) return;

            foreach (var p in allPowerUps)
                remainingCharges[p.powerUpId] = p.chargesPerLevel;
        }

        public void SelectPowerUp(PowerUpDefinitionSO powerUp)
        {
            if (powerUp == null)
            {
                SelectedPowerUp = null;
                return;
            }

            if (!IsUnlocked(powerUp)) return;
            if (GetRemainingCharges(powerUp) <= 0) return;

            if (powerUp.effectType == PowerUpEffectType.UnlimitedNormalShots)
            {
                // Arm the timed effect first. Its countdown starts on the player's first actual
                // shot, so time spent reading a tutorial or lining up the cannon is never wasted.
                if (ActiveTimedPowerUp != null) return;
                SelectedPowerUp = SelectedPowerUp == powerUp ? null : powerUp;
                return;
            }

            if (ActiveTimedPowerUp != null) return;

            SelectedPowerUp = SelectedPowerUp == powerUp ? null : powerUp;
        }

        public GameObject ConsumeSelectedProjectile(GameObject defaultProjectile)
        {
            if (IsUnlimitedNormalShotsActive)
                return defaultProjectile;

            if (SelectedPowerUp == null) return defaultProjectile;

            if (SelectedPowerUp.effectType == PowerUpEffectType.UnlimitedNormalShots)
            {
                var timedPowerUp = SelectedPowerUp;
                ActivateTimedPowerUp(timedPowerUp);
                return defaultProjectile;
            }

            var prefab = SelectedPowerUp.projectilePrefabOverride;
            if (remainingCharges.ContainsKey(SelectedPowerUp.powerUpId))
                remainingCharges[SelectedPowerUp.powerUpId] = Mathf.Max(0, remainingCharges[SelectedPowerUp.powerUpId] - 1);

            if (ServiceLocator.TryGet<AudioManager>(out var audio))
                audio.PlayPowerUpUse();

            SelectedPowerUp = null;
            return prefab != null ? prefab : defaultProjectile;
        }

        public bool IsActive(PowerUpDefinitionSO powerUp)
        {
            return powerUp != null && ActiveTimedPowerUp == powerUp;
        }

        void ActivateTimedPowerUp(PowerUpDefinitionSO powerUp)
        {
            if (ActiveTimedPowerUp != null) return;

            SelectedPowerUp = null;
            remainingCharges[powerUp.powerUpId] = Mathf.Max(0, GetRemainingCharges(powerUp) - 1);
            ActiveTimedPowerUp = powerUp;
            activeUntil = Time.unscaledTime + Mathf.Max(0.1f, powerUp.duration);

            if (ServiceLocator.TryGet<AudioManager>(out var audio))
                audio.PlayPowerUpUse();

            timedEffectRoutine = StartCoroutine(TimedEffectRoutine());
        }

        IEnumerator TimedEffectRoutine()
        {
            while (Time.unscaledTime < activeUntil)
                yield return null;

            ActiveTimedPowerUp = null;
            activeUntil = 0f;
            timedEffectRoutine = null;
        }
    }
}
