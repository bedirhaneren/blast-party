using UnityEngine;
using Game.Core;

namespace Game.Gameplay
{
    public struct SceneSettledEvent { }

    public class PhysicsLevelWatcher : MonoBehaviour
    {
        [SerializeField] float checkInterval = 0.25f;
        [SerializeField] float sleepVelocityThreshold = 0.05f;

        float timer;
        bool wasSettled = true;

        void Update()
        {
            timer += Time.deltaTime;
            if (timer < checkInterval) return;
            timer = 0f;

            bool settledNow = IsSceneSettled();
            if (settledNow && !wasSettled)
                EventBus.Publish(new SceneSettledEvent());

            wasSettled = settledNow;
        }

        public bool IsSceneSettled()
        {
            var rigidbodies = FindObjectsByType<Rigidbody>(FindObjectsSortMode.None);
            float thresholdSqr = sleepVelocityThreshold * sleepVelocityThreshold;

            foreach (var rb in rigidbodies)
            {
                if (!rb.isKinematic && rb.linearVelocity.sqrMagnitude > thresholdSqr)
                    return false;
            }

            return true;
        }
    }
}
