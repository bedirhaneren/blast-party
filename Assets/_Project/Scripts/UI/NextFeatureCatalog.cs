using System;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// What the win screen teases as the next thing coming to the player, and how close they are to
    /// it. Every entry names the level that introduces the feature; the win screen shows the first
    /// entry the player has not reached yet, filling from the previous entry towards it.
    /// </summary>
    [CreateAssetMenu(menuName = "BlastParty/Next Feature Catalog", fileName = "NextFeatureCatalog")]
    public class NextFeatureCatalog : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            [Tooltip("The level this feature shows up in. Level 2 and level 10 can each announce " +
                     "something different.")]
            [Min(1)] public int unlockLevelId = 1;
            public string displayName;
            public Sprite icon;
        }

        [SerializeField] Entry[] entries;

        public struct Teaser
        {
            public bool valid;
            public Sprite icon;
            public string displayName;
            /// <summary>0 to 1, how far the player has walked from the last feature to this one.</summary>
            public float progress;
        }

        /// <summary>
        /// Picks the teaser to show after clearing <paramref name="clearedLevelId"/>. Returns an
        /// invalid teaser when the player has already seen everything in the list.
        /// </summary>
        public Teaser GetTeaser(int clearedLevelId)
        {
            var result = default(Teaser);
            if (entries == null || entries.Length == 0) return result;

            Entry next = null;
            // Everything already reached pushes the starting point of the bar forward, so the bar
            // measures the current gap rather than progress from level zero.
            int previousLevel = 0;

            foreach (var entry in entries)
            {
                if (entry == null) continue;

                if (entry.unlockLevelId > clearedLevelId)
                {
                    if (next == null || entry.unlockLevelId < next.unlockLevelId)
                        next = entry;
                }
                else if (entry.unlockLevelId > previousLevel)
                {
                    previousLevel = entry.unlockLevelId;
                }
            }

            if (next == null) return result;

            int span = Mathf.Max(1, next.unlockLevelId - previousLevel);
            result.valid = true;
            result.icon = next.icon;
            result.displayName = next.displayName;
            // The win screen is shown after a level has been cleared, so include the next step
            // the player has just unlocked. This lets the bar reach 100% on the win immediately
            // before the feature's introduction level.
            result.progress = Mathf.Clamp01((clearedLevelId - previousLevel + 1) / (float)span);
            return result;
        }
    }
}
