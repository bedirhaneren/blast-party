using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>
    /// Moves the table to suit the taller camera framing of later levels, and keeps the level's
    /// objects standing on it.
    /// </summary>
    public class TablePlacement : MonoBehaviour
    {
        [SerializeField] LevelLoader levelLoader;
        [Tooltip("First level that uses the offset. Earlier levels keep the table where the scene has it.")]
        [SerializeField, Min(1)] int offsetStartLevel = 11;
        [SerializeField] Vector3 tableOffset = new Vector3(0f, -0.5f, -3f);

        Vector3 baseLocalPosition;

        void Awake()
        {
            baseLocalPosition = transform.localPosition;

            if (levelLoader == null)
            {
                Debug.LogError("[TablePlacement] LevelLoader reference is missing; the table will not move.", this);
                enabled = false;
            }
        }

        void OnEnable()
        {
            if (levelLoader != null)
                levelLoader.OnLevelLoaded += ApplyForLevel;
        }

        void OnDisable()
        {
            if (levelLoader != null)
                levelLoader.OnLevelLoaded -= ApplyForLevel;
        }

        void ApplyForLevel(LevelDataSO level)
        {
            bool isOffset = Mathf.Max(1, level.levelId) >= offsetStartLevel;
            Vector3 localOffset = isOffset ? tableOffset : Vector3.zero;
            Vector3 worldOffset = transform.parent != null
                ? transform.parent.TransformVector(localOffset)
                : localOffset;

            var originalWorldPositions = new Vector3[levelLoader.SpawnedObjects.Count];
            for (int i = 0; i < levelLoader.SpawnedObjects.Count; i++)
            {
                var spawned = levelLoader.SpawnedObjects[i];
                if (spawned != null)
                    originalWorldPositions[i] = spawned.transform.position;
            }

            transform.localPosition = baseLocalPosition + localOffset;

            // Level placements are authored and instantiated in world space. Re-apply the same
            // table offset explicitly so freshly spawned objects stay on the shifted tabletop,
            // including when moving between two consecutive offset levels.
            for (int i = 0; i < levelLoader.SpawnedObjects.Count; i++)
            {
                var spawned = levelLoader.SpawnedObjects[i];
                if (spawned != null)
                    spawned.transform.position = originalWorldPositions[i] + worldOffset;
            }

            Physics.SyncTransforms();

            if (isOffset)
            {
                CenterSpawnedObjectsOnTable();
                ResolveSpawnedOverlaps();
            }

            Physics.SyncTransforms();
            StabilizeSpawnedObjects();
        }

        void CenterSpawnedObjectsOnTable()
        {
            if (levelLoader.TabletopCollider == null) return;

            bool hasBounds = false;
            Bounds groupBounds = default;
            for (int i = 0; i < levelLoader.SpawnedObjects.Count; i++)
            {
                var spawned = levelLoader.SpawnedObjects[i];
                if (spawned == null) continue;

                var colliders = spawned.GetComponentsInChildren<Collider>();
                for (int j = 0; j < colliders.Length; j++)
                {
                    if (!colliders[j].enabled || colliders[j].isTrigger) continue;
                    if (!hasBounds)
                    {
                        groupBounds = colliders[j].bounds;
                        hasBounds = true;
                    }
                    else
                    {
                        groupBounds.Encapsulate(colliders[j].bounds);
                    }
                }
            }

            if (!hasBounds) return;

            Vector3 tableCenter = levelLoader.TabletopCollider.bounds.center;
            float tableTop = levelLoader.TabletopCollider.bounds.max.y;
            Vector3 centerOffset = new Vector3(
                tableCenter.x - groupBounds.center.x,
                tableTop - groupBounds.min.y,
                tableCenter.z - groupBounds.center.z);

            for (int i = 0; i < levelLoader.SpawnedObjects.Count; i++)
            {
                var spawned = levelLoader.SpawnedObjects[i];
                if (spawned == null) continue;

                spawned.transform.position += centerOffset;
            }
        }

        void StabilizeSpawnedObjects()
        {
            for (int i = 0; i < levelLoader.SpawnedObjects.Count; i++)
            {
                var spawned = levelLoader.SpawnedObjects[i];
                if (spawned == null) continue;

                var body = spawned.GetComponent<Rigidbody>();
                if (body == null) continue;

                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.Sleep();
            }
        }

        void ResolveSpawnedOverlaps()
        {
            const int maxIterations = 8;
            const float separationPadding = 0.003f;

            for (int iteration = 0; iteration < maxIterations; iteration++)
            {
                bool movedAny = false;

                for (int i = 0; i < levelLoader.SpawnedObjects.Count; i++)
                {
                    var first = levelLoader.SpawnedObjects[i];
                    if (first == null) continue;
                    var firstCollider = GetSolidCollider(first);
                    if (firstCollider == null) continue;

                    for (int j = i + 1; j < levelLoader.SpawnedObjects.Count; j++)
                    {
                        var second = levelLoader.SpawnedObjects[j];
                        if (second == null) continue;
                        var secondCollider = GetSolidCollider(second);
                        if (secondCollider == null) continue;

                        if (!Physics.ComputePenetration(
                                firstCollider, firstCollider.transform.position, firstCollider.transform.rotation,
                                secondCollider, secondCollider.transform.position, secondCollider.transform.rotation,
                                out Vector3 direction, out float distance) || distance <= 0.0001f)
                            continue;

                        float separation = distance + separationPadding;
                        float heightDifference = secondCollider.bounds.center.y - firstCollider.bounds.center.y;

                        if (Mathf.Abs(heightDifference) > 0.05f)
                        {
                            // Preserve authored stacks: lift only the collider that is already higher.
                            var upper = heightDifference > 0f ? second : first;
                            upper.transform.position += Vector3.up * separation;
                        }
                        else
                        {
                            // Same-row objects separate horizontally so their tabletop height is unchanged.
                            Vector3 horizontal = Vector3.ProjectOnPlane(direction, Vector3.up);
                            if (horizontal.sqrMagnitude <= 0.000001f)
                                horizontal = (first.transform.position - second.transform.position).normalized;
                            if (horizontal.sqrMagnitude <= 0.000001f)
                                horizontal = Vector3.right;

                            horizontal.Normalize();
                            first.transform.position += horizontal * (separation * 0.5f);
                            second.transform.position -= horizontal * (separation * 0.5f);
                        }

                        movedAny = true;
                    }
                }

                Physics.SyncTransforms();
                if (!movedAny) break;
            }
        }

        static Collider GetSolidCollider(GameObject target)
        {
            var colliders = target.GetComponentsInChildren<Collider>();
            for (int i = 0; i < colliders.Length; i++)
            {
                if (colliders[i].enabled && !colliders[i].isTrigger)
                    return colliders[i];
            }

            return null;
        }
    }
}
