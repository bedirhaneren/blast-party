using System;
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
            [Tooltip("One line on what the object does. Left blank the popup just shows the name.")]
            [TextArea] public string description;
            [Min(1)] public int unlockLevelId = 1;
            public Sprite sprite;
            public bool showEveryTime;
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

        void Start()
        {
            if (levelLoader != null && levelLoader.CurrentLevel != null)
                HandleLevelLoaded(levelLoader.CurrentLevel);
        }

        void HandleLevelLoaded(LevelDataSO level)
        {
            if (level == null || popup == null || unlocks == null) return;

            foreach (var definition in unlocks)
            {
                if (definition == null ||
                    (definition.showEveryTime
                        ? definition.unlockLevelId != level.levelId
                        : definition.unlockLevelId > level.levelId))
                    continue;

                if (definition.showEveryTime)
                    popup.ShowUnlockedObjectEveryTime(definition.sprite, definition.objectName, definition.description);
                else
                    popup.ShowUnlockedObject(definition.sprite, definition.objectName, definition.objectId, definition.description);

                break;
            }
        }

        public bool ShowUnlockedObject(Sprite objectSprite, string objectName)
        {
            return popup != null && popup.ShowUnlockedObject(objectSprite, objectName);
        }
    }
}
