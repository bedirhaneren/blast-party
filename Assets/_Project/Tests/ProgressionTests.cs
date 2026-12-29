using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Game.Core;
using Game.Gameplay;

namespace Game.Tests
{
    public class ProgressionTests
    {
        const string SaveFile = "level_progress.json";

        TempSaveFolder folder;
        GameObject host;
        PowerUpDefinitionSO powerUp;

        [SetUp]
        public void SetUp()
        {
            folder = new TempSaveFolder();
            ServiceLocator.Clear();
            ServiceLocator.Register(new SaveSystem(folder.Path));
        }

        [TearDown]
        public void TearDown()
        {
            if (host != null) Object.DestroyImmediate(host);
            if (powerUp != null) Object.DestroyImmediate(powerUp);
            ServiceLocator.Clear();
            folder.Dispose();
        }

        /// <summary>Starts the services as a fresh launch would, reading whatever is on disk.</summary>
        (ProgressionManager progression, EconomyManager economy) Launch()
        {
            if (host != null) Object.DestroyImmediate(host);
            host = new GameObject("Services");
            return (host.AddComponent<ProgressionManager>(), host.AddComponent<EconomyManager>());
        }

        PowerUpDefinitionSO CreatePowerUp(int unlockLevelId)
        {
            powerUp = ScriptableObject.CreateInstance<PowerUpDefinitionSO>();
            powerUp.powerUpId = "test_power_up";
            powerUp.unlockLevelId = unlockLevelId;
            return powerUp;
        }

        [Test]
        public void NewPlayer_HasOnlyTheFirstLevelOpen()
        {
            var (progression, economy) = Launch();

            Assert.IsTrue(progression.IsUnlocked(1));
            Assert.IsFalse(progression.IsUnlocked(2));
            Assert.AreEqual(0, economy.Coins);
        }

        [Test]
        public void DamagedSave_StillStartsWithTheFirstLevelOpen()
        {
            folder.Write(SaveFile, "{\"levels\":[{\"levelId\":1,");
            LogAssert.Expect(LogType.Warning, new Regex("is unreadable"));

            var (progression, _) = Launch();

            Assert.IsTrue(progression.IsUnlocked(1));
        }

        [Test]
        public void SaveWithoutLevels_OpensTheFirstLevelAndKeepsCoins()
        {
            folder.Write(SaveFile, "{\"coins\":300}");

            var (progression, economy) = Launch();

            Assert.IsTrue(progression.IsUnlocked(1));
            Assert.AreEqual(300, economy.Coins);
        }

        [Test]
        public void CompletingALevel_OpensTheNextAndSurvivesARelaunch()
        {
            Launch().progression.ReportLevelComplete(1, 2);

            var (progression, _) = Launch();

            Assert.IsTrue(progression.IsCompleted(1));
            Assert.IsTrue(progression.IsUnlocked(2));
            Assert.IsFalse(progression.IsUnlocked(3));
            Assert.AreEqual(2, progression.GetBestStars(1));
        }

        [Test]
        public void WorseReplay_KeepsTheBestStars()
        {
            var (progression, _) = Launch();
            progression.ReportLevelComplete(1, 3);
            progression.ReportLevelComplete(1, 1);

            Assert.AreEqual(3, progression.GetBestStars(1));
        }

        [Test]
        public void Coins_AreAwardedPerStarAndSpentOnlyWhenAffordable()
        {
            var (_, economy) = Launch();

            Assert.AreEqual(300, economy.AwardForStars(3));
            Assert.IsFalse(economy.TrySpend(301));
            Assert.IsFalse(economy.TrySpend(-1));
            Assert.AreEqual(300, economy.Coins);

            Assert.IsTrue(economy.TrySpend(200));
            Assert.AreEqual(100, Launch().economy.Coins);
        }

        [Test]
        public void UnlockedPowerUp_GivesTheGiftChargesOnce()
        {
            Launch();
            var item = CreatePowerUp(unlockLevelId: 1);

            Assert.AreEqual(2, PowerUpInventory.GetCharges(item));
            PowerUpInventory.SpendCharge(item);
            Assert.AreEqual(1, PowerUpInventory.GetCharges(item));
        }

        [Test]
        public void BuyingACharge_TakesThePriceAndAddsOne()
        {
            var (_, economy) = Launch();
            var item = CreatePowerUp(unlockLevelId: 1);
            economy.AwardForStars(6);

            Assert.IsTrue(PowerUpInventory.TryPurchaseCharge(item));
            Assert.AreEqual(3, PowerUpInventory.GetCharges(item));
            Assert.AreEqual(600 - PowerUpInventory.ChargePrice, economy.Coins);

            Assert.IsFalse(PowerUpInventory.TryPurchaseCharge(item), "Not enough coins left for a second one.");
            Assert.AreEqual(3, PowerUpInventory.GetCharges(item));
        }

        [Test]
        public void LockedPowerUp_CannotBeBought()
        {
            var (_, economy) = Launch();
            var item = CreatePowerUp(unlockLevelId: 8);
            economy.AwardForStars(10);

            Assert.IsFalse(PowerUpInventory.TryPurchaseCharge(item));
            Assert.AreEqual(1000, economy.Coins);
            Assert.AreEqual(0, PowerUpInventory.GetCharges(item));
        }
    }
}
