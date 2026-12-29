using System.Linq;
using UnityEngine;
using Game.Core;

namespace Game.Gameplay
{
    public class ProgressionManager : MonoBehaviour
    {
        const string SaveKey = "level_progress";
        const int FirstLevelId = 1;

        public LevelProgressData Data { get; private set; }

        void Awake()
        {
            Load();
            ServiceLocator.Register(this);
        }

        void Load()
        {
            var saveSystem = ServiceLocator.Get<SaveSystem>();
            if (!saveSystem.TryLoad(SaveKey, out LevelProgressData data))
                data = new LevelProgressData();
            Data = data;

            // Without the first level open there is no way into the game at all.
            if (!Data.levels.Any(l => l.levelId == FirstLevelId))
                Data.levels.Add(new LevelProgressEntry { levelId = FirstLevelId, unlocked = true });
        }

        public void Save()
        {
            ServiceLocator.Get<SaveSystem>().Save(SaveKey, Data);
        }

        public bool IsUnlocked(int levelId)
        {
            return Data.levels.Any(l => l.levelId == levelId && l.unlocked);
        }

        public bool IsCompleted(int levelId)
        {
            return Data.levels.Any(l => l.levelId == levelId && l.completed);
        }

        public int GetBestStars(int levelId)
        {
            var entry = Data.levels.FirstOrDefault(l => l.levelId == levelId);
            return entry != null ? entry.bestStars : 0;
        }

        public void ReportLevelComplete(int levelId, int stars)
        {
            var entry = Data.levels.FirstOrDefault(l => l.levelId == levelId);
            if (entry == null)
            {
                entry = new LevelProgressEntry { levelId = levelId };
                Data.levels.Add(entry);
            }

            entry.unlocked = true;
            entry.completed = true;
            entry.bestStars = Mathf.Max(entry.bestStars, stars);

            int nextId = levelId + 1;
            if (!Data.levels.Any(l => l.levelId == nextId))
                Data.levels.Add(new LevelProgressEntry { levelId = nextId, unlocked = true, completed = false, bestStars = 0 });

            Save();
        }
    }
}
