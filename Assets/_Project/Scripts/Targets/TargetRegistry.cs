using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Gameplay
{
    public class TargetRegistry : MonoBehaviour
    {
        public static TargetRegistry Instance { get; private set; }

        public event Action OnRemainingChanged;

        readonly HashSet<TargetBase> activeTargets = new HashSet<TargetBase>();

        public IReadOnlyCollection<TargetBase> ActiveTargets => activeTargets;
        public int RemainingCount => activeTargets.Count;
        public bool HasTargets { get; private set; }

        /// <summary>True while a target that no longer counts is still waiting to be removed.</summary>
        public bool HasTargetsLeavingPlay
        {
            get
            {
                foreach (var target in activeTargets)
                {
                    if (target != null && target.IsLeavingPlay) return true;
                }

                return false;
            }
        }

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void Register(TargetBase target)
        {
            activeTargets.Add(target);
            HasTargets = true;
            OnRemainingChanged?.Invoke();
        }

        public void Unregister(TargetBase target, bool notifyRemainingChanged = true)
        {
            activeTargets.Remove(target);
            if (notifyRemainingChanged)
                OnRemainingChanged?.Invoke();
        }
    }
}
