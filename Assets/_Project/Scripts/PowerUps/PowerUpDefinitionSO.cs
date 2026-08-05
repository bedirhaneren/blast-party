using UnityEngine;

namespace Game.Gameplay
{
    [CreateAssetMenu(fileName = "PowerUp_", menuName = "BlastParty/Power-Up Definition")]
    public class PowerUpDefinitionSO : ScriptableObject
    {
        public string powerUpId;
        public string displayName;
        public int unlockLevelId;
        public GameObject projectilePrefabOverride;
        public int chargesPerLevel = 1;
    }
}
