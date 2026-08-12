using UnityEngine;

namespace Game.Gameplay
{
    public enum PowerUpEffectType
    {
        ProjectileOverride,
        UnlimitedNormalShots,
        /// <summary>
        /// Fires nothing from the cannon. Arming it hands control to a separate controller that
        /// asks the player to pick a target - Missile Mayhem.
        /// </summary>
        TargetedStrike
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
