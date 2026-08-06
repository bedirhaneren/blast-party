using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Game.Core;

namespace Game.Gameplay
{
    public class PowerUpManager : MonoBehaviour
    {
        [SerializeField] PowerUpDefinitionSO[] allPowerUps;

        public PowerUpDefinitionSO SelectedPowerUp { get; private set; }

        readonly Dictionary<string, int> remainingCharges = new Dictionary<string, int>();

        void Awake()
        {
            ResetForNewLevel();
        }

        public IEnumerable<PowerUpDefinitionSO> AllPowerUps => allPowerUps;

        public bool IsUnlocked(PowerUpDefinitionSO powerUp)
        {
            if (powerUp == null) return false;
            var progression = ServiceLocator.Get<ProgressionManager>();
            return progression.IsCompleted(powerUp.unlockLevelId);
        }

        public int GetRemainingCharges(PowerUpDefinitionSO powerUp)
        {
            return remainingCharges.TryGetValue(powerUp.powerUpId, out int charges) ? charges : 0;
        }

        public void ResetForNewLevel()
        {
            SelectedPowerUp = null;
            remainingCharges.Clear();
            if (allPowerUps == null) return;

            foreach (var p in allPowerUps)
                remainingCharges[p.powerUpId] = p.chargesPerLevel;
        }

        public void SelectPowerUp(PowerUpDefinitionSO powerUp)
        {
            if (powerUp == null)
            {
                SelectedPowerUp = null;
                return;
            }

            if (!IsUnlocked(powerUp)) return;
            if (GetRemainingCharges(powerUp) <= 0) return;

            SelectedPowerUp = SelectedPowerUp == powerUp ? null : powerUp;
        }

        public GameObject ConsumeSelectedProjectile(GameObject defaultProjectile)
        {
            if (SelectedPowerUp == null) return defaultProjectile;

            var prefab = SelectedPowerUp.projectilePrefabOverride;
            if (remainingCharges.ContainsKey(SelectedPowerUp.powerUpId))
                remainingCharges[SelectedPowerUp.powerUpId] = Mathf.Max(0, remainingCharges[SelectedPowerUp.powerUpId] - 1);

            if (ServiceLocator.TryGet<AudioManager>(out var audio))
                audio.PlayPowerUpUse();

            SelectedPowerUp = null;
            return prefab != null ? prefab : defaultProjectile;
        }
    }
}
