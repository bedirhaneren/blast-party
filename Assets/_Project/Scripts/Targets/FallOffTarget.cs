using UnityEngine;

namespace Game.Gameplay
{
    public class FallOffTarget : TargetBase
    {
        [Header("Ground impact")]
        [Tooltip("When enabled, this target clears immediately on touching the Ground after leaving the table.")]
        [SerializeField] bool clearOnGroundCollision;

        void OnCollisionEnter(Collision collision)
        {
            if (!clearOnGroundCollision || !IsFalling || IsCleared)
                return;

            // The target must first leave TableBounds, so projectile impacts and collisions
            // with other targets on the tabletop can never trigger the ground effect.
            if (!collision.gameObject.name.Equals("Ground", System.StringComparison.Ordinal))
                return;

            StopAllCoroutines();
            MarkCleared();
        }
    }
}
