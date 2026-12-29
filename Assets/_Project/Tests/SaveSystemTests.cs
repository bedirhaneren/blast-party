using System;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Game.Core;

namespace Game.Tests
{
    public class SaveSystemTests
    {
        const string Key = "sample";

        [Serializable]
        class Sample
        {
            public int value;
        }

        TempSaveFolder folder;
        SaveSystem saveSystem;

        [SetUp]
        public void SetUp()
        {
            folder = new TempSaveFolder();
            saveSystem = new SaveSystem(folder.Path);
        }

        [TearDown]
        public void TearDown() => folder.Dispose();

        [Test]
        public void SavedData_LoadsBack()
        {
            saveSystem.Save(Key, new Sample { value = 42 });

            Assert.IsTrue(saveSystem.TryLoad(Key, out Sample loaded));
            Assert.AreEqual(42, loaded.value);
        }

        [Test]
        public void MissingFile_LoadsNothing()
        {
            Assert.IsFalse(saveSystem.TryLoad(Key, out Sample loaded));
            Assert.IsNull(loaded);
        }

        [TestCase("{\"value\": 4")]
        [TestCase("not json")]
        [TestCase("")]
        public void DamagedFile_IsSetAsideInsteadOfThrowing(string content)
        {
            folder.Write(Key + ".json", content);
            LogAssert.Expect(LogType.Warning, new Regex("is unreadable"));

            Assert.IsFalse(saveSystem.TryLoad(Key, out Sample loaded));
            Assert.IsNull(loaded);
            Assert.AreEqual(content, File.ReadAllText(Path.Combine(folder.Path, Key + ".corrupt.json")));
        }

        [Test]
        public void DamagedFile_CanBeSavedOver()
        {
            folder.Write(Key + ".json", "not json");
            LogAssert.Expect(LogType.Warning, new Regex("is unreadable"));
            saveSystem.TryLoad(Key, out Sample _);

            saveSystem.Save(Key, new Sample { value = 7 });

            Assert.IsTrue(saveSystem.TryLoad(Key, out Sample loaded));
            Assert.AreEqual(7, loaded.value);
        }
    }
}
