using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Gameplay
{
    public class LevelLoader : MonoBehaviour
    {
        [SerializeField] Transform levelRoot;
        [SerializeField] ShotCounter shotCounter;
        [SerializeField] LevelDataSO initialLevel;
        [SerializeField] BoxCollider tabletopCollider;

        public LevelDataSO CurrentLevel { get; private set; }
        public event Action<LevelDataSO> OnLevelLoaded;

        readonly List<GameObject> spawnedObjects = new List<GameObject>();
        public IReadOnlyList<GameObject> SpawnedObjects => spawnedObjects;
        public BoxCollider TabletopCollider => tabletopCollider;

        void Start()
        {
            var level = LevelSelection.PendingLevel != null ? LevelSelection.PendingLevel : initialLevel;
            LevelSelection.PendingLevel = null;

            if (level != null)
                LoadLevel(level);
        }

        public void LoadLevel(LevelDataSO levelData)
        {
            if (levelData == null)
            {
                Debug.LogError("[LevelLoader] Cannot load a null level.", this);
                return;
            }

            ClearLevel();
            CurrentLevel = levelData;

            if (levelData.targetPlacements != null)
            {
                for (int i = 0; i < levelData.targetPlacements.Count; i++)
                {
                    var placement = levelData.targetPlacements[i];
                    if (placement == null || placement.targetPrefab == null) continue;

                    var instance = Instantiate(
                        placement.targetPrefab,
                        placement.position,
                        Quaternion.Euler(placement.eulerRotation),
                        levelRoot);
                    spawnedObjects.Add(instance);

                // Put spawned rigidbodies to sleep immediately, before they can take a single physics
                // step. This holds them stable without ever changing isKinematic - toggling isKinematic
                // on a body that starts already inside the TableBounds trigger resets PhysX's trigger
                // overlap tracking for it and fires a spurious OnTriggerExit despite zero movement.
                // Sleeping keeps the body a normal dynamic actor: PhysX wakes it on its own, correctly,
                // the moment a real collision (the player's shot, or a genuine authored overlap) needs
                // resolving.
                    var rb = instance.GetComponent<Rigidbody>();
                    if (rb != null)
                    {
                        rb.linearVelocity = Vector3.zero;
                        rb.angularVelocity = Vector3.zero;
                        rb.Sleep();
                    }
                }
            }

            // Spawned colliders are placed and asleep now - safe to sync and check for overlaps
            // before physics ever gets a chance to react to them.
            Physics.SyncTransforms();
            ValidateOverlaps(levelData);

            if (shotCounter != null)
                shotCounter.Initialize(levelData.shotLimit);

            OnLevelLoaded?.Invoke(levelData);
        }

        void ValidateOverlaps(LevelDataSO levelData)
        {
            for (int i = 0; i < spawnedObjects.Count; i++)
            {
                var obj = spawnedObjects[i];
                if (obj == null) continue;

                var collider = obj.GetComponent<Collider>();
                if (collider == null) continue;

                var bounds = collider.bounds;

                if (tabletopCollider != null && bounds.min.y < tabletopCollider.bounds.max.y - 0.01f)
                {
                    Debug.LogWarning($"[LevelLoader] Level {levelData.levelId}: '{obj.name}' (placement {i}) starts embedded in the tabletop.");
                }

                for (int j = i + 1; j < spawnedObjects.Count; j++)
                {
                    var other = spawnedObjects[j];
                    if (other == null) continue;

                    var otherCollider = other.GetComponent<Collider>();
                    if (otherCollider == null) continue;

                    if (bounds.Intersects(otherCollider.bounds))
                    {
                        Debug.LogWarning($"[LevelLoader] Level {levelData.levelId}: '{obj.name}' (placement {i}) overlaps '{other.name}' (placement {j}) at spawn.");
                    }
                }
            }
        }

        public void ClearLevel()
        {
            foreach (var obj in spawnedObjects)
            {
                if (obj != null)
                    Destroy(obj);
            }
            spawnedObjects.Clear();

            // Projectiles are spawned outside levelRoot and can otherwise survive into the next
            // layout for several seconds. Remove both ordinary balls and active missiles while
            // the loading screen covers the cleanup frame.
            foreach (var projectile in FindObjectsByType<Projectile>(FindObjectsSortMode.None))
                if (projectile != null) Destroy(projectile.gameObject);

            foreach (var missile in FindObjectsByType<MissileProjectile>(FindObjectsSortMode.None))
                if (missile != null) Destroy(missile.gameObject);
        }
    }
}
