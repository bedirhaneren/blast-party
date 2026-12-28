using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Game.Core;

namespace Game.Gameplay
{
    public class PowerUpManager : MonoBehaviour
    {
        /// <summary>
        /// Raised when a TargetedStrike power-up is armed. Nothing is spent yet - the controller
        /// that answers this takes over the screen and calls <see cref="ConsumeTargetedStrike"/>
        /// only once the player has committed to a target.
        /// </summary>
        public event Action<PowerUpDefinitionSO> OnTargetedStrikeSelected;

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
            : Mathf.Max(0f, activeUntil - Time.time);

        Coroutine timedEffectRoutine;
        // Game time, not unscaled: the countdown has to stop while a menu pauses the game.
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
            GrantUnlockGiftIfNeeded(powerUp);
            var entry = GetInventory(powerUp, false);
            return entry != null ? Mathf.Max(0, entry.charges) : 0;
        }

        public void ResetForNewLevel()
        {
            if (timedEffectRoutine != null)
                StopCoroutine(timedEffectRoutine);

            timedEffectRoutine = null;
            ActiveTimedPowerUp = null;
            activeUntil = 0f;
            SelectedPowerUp = null;
            if (allPowerUps == null) return;

            foreach (var p in allPowerUps)
                GrantUnlockGiftIfNeeded(p);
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

            if (powerUp.effectType == PowerUpEffectType.TargetedStrike)
            {
                // Re-tapping an armed strike does nothing: its controller already owns the input,
                // and cancelling half way through a lock-on is not a state worth supporting.
                if (SelectedPowerUp == powerUp) return;

                SelectedPowerUp = powerUp;
                OnTargetedStrikeSelected?.Invoke(powerUp);
                return;
            }

            SelectedPowerUp = SelectedPowerUp == powerUp ? null : powerUp;
        }

        /// <summary>Drops the armed power-up without spending a charge.</summary>
        public void ClearSelection()
        {
            SelectedPowerUp = null;
        }

        /// <summary>
        /// Spends one charge of a TargetedStrike. Separate from
        /// <see cref="ConsumeSelectedProjectile"/> because a strike never reaches the cannon.
        /// </summary>
        public void ConsumeTargetedStrike(PowerUpDefinitionSO powerUp)
        {
            if (powerUp == null || powerUp.effectType != PowerUpEffectType.TargetedStrike) return;

            SpendCharge(powerUp);

            if (ServiceLocator.TryGet<AudioManager>(out var audio))
                audio.PlayPowerUpUse();
        }

        public GameObject ConsumeSelectedProjectile(GameObject defaultProjectile)
        {
            if (IsUnlimitedNormalShotsActive)
                return defaultProjectile;

            if (SelectedPowerUp == null) return defaultProjectile;

            // A strike never leaves the cannon. Should a shot get through anyway, it fires an
            // ordinary ball and the armed strike is left alone for its controller to finish.
            if (SelectedPowerUp.effectType == PowerUpEffectType.TargetedStrike)
                return defaultProjectile;

            if (SelectedPowerUp.effectType == PowerUpEffectType.UnlimitedNormalShots)
            {
                var timedPowerUp = SelectedPowerUp;
                ActivateTimedPowerUp(timedPowerUp);
                return defaultProjectile;
            }

            var prefab = SelectedPowerUp.projectilePrefabOverride;
            SpendCharge(SelectedPowerUp);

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
            SpendCharge(powerUp);
            ActiveTimedPowerUp = powerUp;
            activeUntil = Time.time + Mathf.Max(0.1f, powerUp.duration);

            if (ServiceLocator.TryGet<AudioManager>(out var audio))
                audio.PlayPowerUpUse();

            timedEffectRoutine = StartCoroutine(TimedEffectRoutine());
        }

        public bool TryPurchaseCharge(PowerUpDefinitionSO powerUp, int price)
        {
            if (powerUp == null || !IsUnlocked(powerUp)) return false;
            if (!ServiceLocator.TryGet<EconomyManager>(out var economy) || !economy.TrySpend(price))
                return false;

            var entry = GetInventory(powerUp, true);
            entry.charges++;
            ServiceLocator.Get<ProgressionManager>().Save();
            return true;
        }

        void SpendCharge(PowerUpDefinitionSO powerUp)
        {
            var entry = GetInventory(powerUp, false);
            if (entry == null || entry.charges <= 0) return;
            entry.charges--;
            ServiceLocator.Get<ProgressionManager>().Save();
        }

        void GrantUnlockGiftIfNeeded(PowerUpDefinitionSO powerUp)
        {
            if (powerUp == null || !IsUnlockedByProgress(powerUp)) return;
            var entry = GetInventory(powerUp, true);
            if (entry.unlockGiftClaimed) return;

            entry.unlockGiftClaimed = true;
            entry.charges += 2;
            ServiceLocator.Get<ProgressionManager>().Save();
        }

        bool IsUnlockedByProgress(PowerUpDefinitionSO powerUp)
        {
            if (powerUp.unlockLevelId <= 0) return true;
            if (!ServiceLocator.TryGet<ProgressionManager>(out var progression)) return false;
            return progression.IsUnlocked(powerUp.unlockLevelId);
        }

        PowerUpInventoryEntry GetInventory(PowerUpDefinitionSO powerUp, bool create)
        {
            if (powerUp == null || !ServiceLocator.TryGet<ProgressionManager>(out var progression))
                return null;

            if (progression.Data.powerUps == null)
                progression.Data.powerUps = new List<PowerUpInventoryEntry>();

            var entry = progression.Data.powerUps.FirstOrDefault(x => x.powerUpId == powerUp.powerUpId);
            if (entry == null && create)
            {
                entry = new PowerUpInventoryEntry { powerUpId = powerUp.powerUpId };
                progression.Data.powerUps.Add(entry);
            }
            return entry;
        }

        IEnumerator TimedEffectRoutine()
        {
            while (Time.time < activeUntil)
                yield return null;

            ActiveTimedPowerUp = null;
            activeUntil = 0f;
            timedEffectRoutine = null;
        }
    }
}
