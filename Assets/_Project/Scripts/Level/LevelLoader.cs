using System.Collections.Generic;
using UnityEngine;

namespace Game.Gameplay
{
    public class LevelLoader : MonoBehaviour
    {
        [SerializeField] Transform levelRoot;
        [SerializeField] ShotCounter shotCounter;
        [SerializeField] LevelDataSO initialLevel;

        public LevelDataSO CurrentLevel { get; private set; }

        readonly List<GameObject> spawnedObjects = new List<GameObject>();

        void Start()
        {
            var level = LevelSelection.PendingLevel != null ? LevelSelection.PendingLevel : initialLevel;
            LevelSelection.PendingLevel = null;

            if (level != null)
                LoadLevel(level);
        }

        public void LoadLevel(LevelDataSO levelData)
        {
            ClearLevel();
            CurrentLevel = levelData;

            foreach (var placement in levelData.targetPlacements)
            {
                if (placement.targetPrefab == null) continue;
                var instance = Instantiate(placement.targetPrefab, placement.position, Quaternion.identity, levelRoot);
                spawnedObjects.Add(instance);
            }

            if (shotCounter != null)
                shotCounter.Initialize(levelData.shotLimit);
        }

        public void ClearLevel()
        {
            foreach (var obj in spawnedObjects)
            {
                if (obj != null)
                    Destroy(obj);
            }
            spawnedObjects.Clear();
        }
    }
}
