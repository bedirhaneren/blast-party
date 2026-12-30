using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>Tells whether anything on the table or in flight is still moving.</summary>
    public class PhysicsLevelWatcher : MonoBehaviour
    {
        [SerializeField] float sleepVelocityThreshold = 0.05f;

        public bool IsSceneSettled()
        {
            foreach (var projectile in Projectile.Active)
            {
                if (IsMoving(projectile.Body)) return false;
            }

            var registry = TargetRegistry.Instance;
            if (registry == null) return true;

            foreach (var target in registry.ActiveTargets)
            {
                if (IsMoving(target.Body)) return false;
            }

            return true;
        }

        bool IsMoving(Rigidbody body)
        {
            return body != null && !body.isKinematic &&
                   body.linearVelocity.sqrMagnitude > sleepVelocityThreshold * sleepVelocityThreshold;
        }
    }
}
