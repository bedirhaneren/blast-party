using UnityEngine;

namespace Game.Gameplay
{
    public class LevelManager : MonoBehaviour
    {
        bool levelEnded;

        void Start()
        {
            if (TargetRegistry.Instance != null)
                TargetRegistry.Instance.OnRemainingChanged += CheckWinCondition;
        }

        void OnDestroy()
        {
            if (TargetRegistry.Instance != null)
                TargetRegistry.Instance.OnRemainingChanged -= CheckWinCondition;
        }

        void CheckWinCondition()
        {
            if (levelEnded) return;
            if (TargetRegistry.Instance == null) return;
            if (!TargetRegistry.Instance.HasTargets) return;

            if (TargetRegistry.Instance.RemainingCount == 0)
            {
                levelEnded = true;
                Debug.Log("[LevelManager] Level Won - all targets cleared.");
            }
        }
    }
}
