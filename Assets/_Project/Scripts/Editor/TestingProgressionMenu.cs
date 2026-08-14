using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Game.Core;
using Game.Gameplay;

namespace Game.Editor
{
    /// <summary>
    /// Editor-only shortcuts for getting at the later levels without playing up to them.
    /// These write the same save file the game does, so the result survives a domain reload and
    /// looks exactly like ordinary progress to every system that reads it.
    /// </summary>
    public static class TestingProgressionMenu
    {
        // Mirrors ProgressionManager.SaveKey, which is private to that class.
        const string SaveKey = "level_progress";
        const string BackupFileName = "level_progress.backup.json";

        const int TestCoins = 10000;
        const int TestCharges = 5;

        static readonly string[] PowerUpIds = { "mega_top", "unlimited_shots", "missile_mayhem" };

        static string SaveFilePath => Path.Combine(Application.persistentDataPath, SaveKey + ".json");
        static string BackupFilePath => Path.Combine(Application.persistentDataPath, BackupFileName);

        [MenuItem("BlastParty/Testing/Unlock All Levels + Grant Coins", priority = 0)]
        static void UnlockEverything()
        {
            int lastLevel = HighestAuthoredLevelId();
            if (lastLevel <= 0)
            {
                Debug.LogError("[Testing] No LevelDataSO assets found - nothing to unlock.");
                return;
            }

            BackupExistingSave();

            var save = new SaveSystem();
            if (!save.TryLoad(SaveKey, out LevelProgressData data) || data == null)
                data = new LevelProgressData();

            // Unlock every authored level while leaving completion and stars alone, so real test
            // progress is not wiped just to reach a later level.
            for (int id = 1; id <= lastLevel; id++)
            {
                var entry = data.levels.FirstOrDefault(l => l.levelId == id);
                if (entry == null)
                {
                    entry = new LevelProgressEntry { levelId = id };
                    data.levels.Add(entry);
                }
                entry.unlocked = true;
            }

            foreach (var id in PowerUpIds)
            {
                var entry = data.powerUps.FirstOrDefault(p => p.powerUpId == id);
                if (entry == null)
                {
                    entry = new PowerUpInventoryEntry { powerUpId = id };
                    data.powerUps.Add(entry);
                }
                entry.charges = Mathf.Max(entry.charges, TestCharges);
                entry.unlockGiftClaimed = true;
            }

            data.coins = Mathf.Max(data.coins, TestCoins);

            save.Save(SaveKey, data);

            Debug.Log($"[Testing] Levels 1-{lastLevel} unlocked, {data.coins} coins, " +
                      $"{TestCharges} charges per power-up.\nSaved to {SaveFilePath}");
        }

        [MenuItem("BlastParty/Testing/Restore Backup", priority = 20)]
        static void RestoreBackup()
        {
            if (!File.Exists(BackupFilePath))
            {
                Debug.LogWarning($"[Testing] No backup at {BackupFilePath}.");
                return;
            }

            File.Copy(BackupFilePath, SaveFilePath, true);
            Debug.Log($"[Testing] Restored save from {BackupFilePath}.");
        }

        [MenuItem("BlastParty/Testing/Restore Backup", true)]
        static bool RestoreBackupValidate() => File.Exists(BackupFilePath);

        [MenuItem("BlastParty/Testing/Reset Progress", priority = 21)]
        static void ResetProgress()
        {
            if (!EditorUtility.DisplayDialog(
                    "Reset progress?",
                    "Deletes the save file and starts from level 1 with no coins.\n\n" +
                    "A backup is written first, so this can be undone with Restore Backup.",
                    "Reset", "Cancel"))
                return;

            BackupExistingSave();

            if (File.Exists(SaveFilePath))
                File.Delete(SaveFilePath);

            Debug.Log("[Testing] Progress reset.");
        }

        [MenuItem("BlastParty/Testing/Open Save Folder", priority = 40)]
        static void OpenSaveFolder() => EditorUtility.RevealInFinder(SaveFilePath);

        static void BackupExistingSave()
        {
            if (!File.Exists(SaveFilePath)) return;
            File.Copy(SaveFilePath, BackupFilePath, true);
        }

        /// <summary>
        /// Read from the authored level assets rather than a hardcoded count, so adding levels does
        /// not silently leave the new ones locked.
        /// </summary>
        static int HighestAuthoredLevelId()
        {
            int highest = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:LevelDataSO"))
            {
                var level = AssetDatabase.LoadAssetAtPath<LevelDataSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (level != null && level.levelId > highest)
                    highest = level.levelId;
            }
            return highest;
        }
    }
}
