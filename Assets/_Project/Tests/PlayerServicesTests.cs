using NUnit.Framework;
using UnityEngine;
using Game.Core;
using Game.Gameplay;

namespace Game.Tests
{
    public class PlayerServicesTests
    {
        TempSaveFolder folder;

        [SetUp]
        public void SetUp()
        {
            folder = new TempSaveFolder();
            ServiceLocator.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var manager in Object.FindObjectsByType<ProgressionManager>(FindObjectsSortMode.None))
                Object.DestroyImmediate(manager.gameObject);
            foreach (var manager in Object.FindObjectsByType<EconomyManager>(FindObjectsSortMode.None))
                Object.DestroyImmediate(manager.gameObject);
            ServiceLocator.Clear();
            folder.Dispose();
        }

        [Test]
        public void MissingManagers_AreCreated()
        {
            ServiceLocator.Register(new SaveSystem(folder.Path));

            PlayerServices.EnsureRegistered();

            Assert.IsTrue(ServiceLocator.Get<ProgressionManager>().IsUnlocked(1));
            Assert.AreEqual(0, ServiceLocator.Get<EconomyManager>().Coins);
        }

        [Test]
        public void ExistingServices_AreKept()
        {
            var saveSystem = new SaveSystem(folder.Path);
            ServiceLocator.Register(saveSystem);
            var progression = new GameObject("Progression").AddComponent<ProgressionManager>();

            PlayerServices.EnsureRegistered();
            var economy = ServiceLocator.Get<EconomyManager>();
            PlayerServices.EnsureRegistered();

            Assert.AreSame(saveSystem, ServiceLocator.Get<SaveSystem>());
            Assert.AreSame(progression, ServiceLocator.Get<ProgressionManager>());
            Assert.AreSame(economy, ServiceLocator.Get<EconomyManager>());
            Assert.AreEqual(1, Object.FindObjectsByType<EconomyManager>(FindObjectsSortMode.None).Length);
        }
    }
}
