using System;
using System.Collections;
using UnityEngine;
using Game.Gameplay;

namespace Game.UI
{
    public class NewObjectUnlockController : MonoBehaviour
    {
        [Serializable]
        public class ObjectUnlockDefinition
        {
            public string objectId;
            public string objectName;
            [Min(1)] public int unlockLevelId = 1;
            public Sprite sprite;
        }

        [SerializeField] LevelLoader levelLoader;
        [SerializeField] NewObjectUnlockedPopup popup;
        [SerializeField] ObjectUnlockDefinition[] unlocks;

        void OnEnable()
        {
            if (levelLoader != null)
                levelLoader.OnLevelLoaded += HandleLevelLoaded;
        }

        void OnDisable()
        {
            if (levelLoader != null)
                levelLoader.OnLevelLoaded -= HandleLevelLoaded;
        }

        void HandleLevelLoaded(LevelDataSO level)
        {
            if (level == null || popup == null || unlocks == null) return;

            foreach (var definition in unlocks)
            {
                if (definition == null || definition.unlockLevelId > level.levelId)
                    continue;

                StartCoroutine(ShowAfterLevelInitialization(definition));
                break;
            }
        }

        IEnumerator ShowAfterLevelInitialization(ObjectUnlockDefinition definition)
        {
            // Keep the popup away from the pointer-up event that selected the next level.
            // Realtime delay still runs if another transition briefly pauses gameplay.
            yield return new WaitForSecondsRealtime(0.35f);
            popup.ShowUnlockedObject(definition.sprite, definition.objectName, definition.objectId);
        }

        public bool ShowUnlockedObject(Sprite objectSprite, string objectName)
        {
            return popup != null && popup.ShowUnlockedObject(objectSprite, objectName);
        }
    }
}
