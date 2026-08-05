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
        public int coins;
    }
}
