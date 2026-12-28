using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Gameplay
{
    /// <summary>
    /// The player's saved power-up charges: how many are owned, spending them and buying more.
    /// Independent of any level, so the main menu shop and the gameplay slots share one set of rules.
    /// </summary>
    public static class PowerUpInventory
    {
        public const int ChargePrice = 500;
        const int UnlockGiftCharges = 2;

        /// <summary>True once the player has reached the level that introduces the power-up.</summary>
        public static bool IsUnlocked(PowerUpDefinitionSO powerUp)
        {
            if (powerUp == null) return false;
            if (powerUp.unlockLevelId <= 0) return true;
            return ServiceLocator.TryGet<ProgressionManager>(out var progression) &&
                   progression.IsUnlocked(powerUp.unlockLevelId);
        }

        public static int GetCharges(PowerUpDefinitionSO powerUp)
        {
            GrantUnlockGiftIfNeeded(powerUp);
            var entry = GetEntry(powerUp, false);
            return entry != null && entry.charges > 0 ? entry.charges : 0;
        }

        public static bool CanAffordCharge()
        {
            return ServiceLocator.TryGet<EconomyManager>(out var economy) && economy.Coins >= ChargePrice;
        }

        public static bool TryPurchaseCharge(PowerUpDefinitionSO powerUp)
        {
            if (!IsUnlocked(powerUp)) return false;
            if (!ServiceLocator.TryGet<EconomyManager>(out var economy) || !economy.TrySpend(ChargePrice))
                return false;

            GetEntry(powerUp, true).charges++;
            Save();
            return true;
        }

        public static void SpendCharge(PowerUpDefinitionSO powerUp)
        {
            var entry = GetEntry(powerUp, false);
            if (entry == null || entry.charges <= 0) return;
            entry.charges--;
            Save();
        }

        public static void GrantUnlockGiftIfNeeded(PowerUpDefinitionSO powerUp)
        {
            if (!IsUnlocked(powerUp)) return;
            var entry = GetEntry(powerUp, true);
            if (entry == null || entry.unlockGiftClaimed) return;

            entry.unlockGiftClaimed = true;
            entry.charges += UnlockGiftCharges;
            Save();
        }

        static PowerUpInventoryEntry GetEntry(PowerUpDefinitionSO powerUp, bool create)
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

        static void Save()
        {
            ServiceLocator.Get<ProgressionManager>().Save();
        }
    }
}
