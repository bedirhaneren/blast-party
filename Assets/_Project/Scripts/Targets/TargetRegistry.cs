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

        public int RemainingCount => activeTargets.Count;
        public bool HasTargets { get; private set; }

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
