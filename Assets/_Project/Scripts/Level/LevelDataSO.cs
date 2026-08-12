using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Gameplay
{
    [Serializable]
    public class TargetPlacementData
    {
        public GameObject targetPrefab;
        public Vector3 position;
        public Vector3 eulerRotation;
    }

    [CreateAssetMenu(fileName = "Level_", menuName = "BlastParty/Level Data")]
    public class LevelDataSO : ScriptableObject
    {
        public int levelId;
        public string levelName;
        public int shotLimit = 5;
        public int[] starThresholds = new int[3] { 0, 1, 2 };
        public List<TargetPlacementData> targetPlacements = new List<TargetPlacementData>();
    }
}
