using UnityEngine;

namespace Game.Gameplay
{
    public enum PowerUpEffectType
    {
        ProjectileOverride,
        UnlimitedNormalShots
    }

    [CreateAssetMenu(fileName = "PowerUp_", menuName = "BlastParty/Power-Up Definition")]
    public class PowerUpDefinitionSO : ScriptableObject
    {
        public string powerUpId;
        public string displayName;
        public int unlockLevelId;
        public GameObject projectilePrefabOverride;
        public int chargesPerLevel = 1;
        public PowerUpEffectType effectType;
        [Min(0.1f)] public float duration = 6f;
    }
}
