using UnityEngine;
using UnityEngine.UI;
using Game.Gameplay;

namespace Game.UI
{
    public class PowerUpSelectorUI : MonoBehaviour
    {
        [SerializeField] PowerUpManager powerUpManager;
        [SerializeField] PowerUpDefinitionSO powerUp;
        [SerializeField] Button button;
        [SerializeField] Image background;
        [SerializeField] Text label;

        static readonly Color LockedColor = new Color(0.4f, 0.4f, 0.4f);
        static readonly Color UnlockedColor = new Color(0.3f, 0.5f, 0.8f);
        static readonly Color SelectedColor = new Color(0.9f, 0.6f, 0.1f);

        void Update()
        {
            bool unlocked = powerUpManager.IsUnlocked(powerUp);
            bool hasCharges = powerUpManager.GetRemainingCharges(powerUp) > 0;
            button.interactable = unlocked && hasCharges;

            if (!unlocked)
                background.color = LockedColor;
            else if (powerUpManager.SelectedPowerUp == powerUp)
                background.color = SelectedColor;
            else
                background.color = UnlockedColor;

            if (label != null)
                label.text = unlocked ? $"{powerUp.displayName} ({powerUpManager.GetRemainingCharges(powerUp)})" : "???";
        }

        public void OnClick()
        {
            powerUpManager.SelectPowerUp(powerUp);
        }
    }
}
