using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    [Serializable]
    public class LevelProgressEntry
    {
        public int levelId;
        public bool unlocked;
        public bool completed;
        public int bestStars;
    }

    [Serializable]
    public class LevelProgressData
    {
        public List<LevelProgressEntry> levels = new List<LevelProgressEntry>();
        public List<PowerUpInventoryEntry> powerUps = new List<PowerUpInventoryEntry>();
        public int coins;
    }

    [Serializable]
    public class PowerUpInventoryEntry
    {
        public string powerUpId;
        public int charges;
        public bool unlockGiftClaimed;
    }
}
