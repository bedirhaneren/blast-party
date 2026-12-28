using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Game.Gameplay;

namespace Game.UI
{
    /// <summary>One shop row: a power-up, how many the player owns, and a button to buy another.</summary>
    public class ShopItemUI : MonoBehaviour
    {
        [SerializeField] Image icon;
        [SerializeField] TMP_Text nameText;
        [SerializeField] TMP_Text statusText;
        [SerializeField] Button buyButton;
        [SerializeField] TMP_Text priceText;
        [SerializeField] CanvasGroup buyGroup;

        [Header("Look")]
        [SerializeField] Color lockedIconTint = new Color(0.32f, 0.3f, 0.42f);
        [SerializeField, Range(0f, 1f)] float unaffordableAlpha = 0.45f;

        PowerUpDefinitionSO powerUp;

        public void Bind(PowerUpDefinitionSO definition, Sprite sprite, Action<PowerUpDefinitionSO> onBuy)
        {
            powerUp = definition;
            icon.sprite = sprite;
            nameText.text = definition.displayName;
            priceText.text = PowerUpInventory.ChargePrice.ToString();

            buyButton.onClick.RemoveAllListeners();
            buyButton.onClick.AddListener(() => onBuy(definition));
            UiClickSound.Attach(buyButton);

            Refresh();
        }

        public void Refresh()
        {
            bool unlocked = PowerUpInventory.IsUnlocked(powerUp);
            bool affordable = PowerUpInventory.CanAffordCharge();

            icon.color = unlocked ? Color.white : lockedIconTint;
            statusText.text = unlocked
                ? $"Owned: {PowerUpInventory.GetCharges(powerUp)}"
                : $"Reach level {powerUp.unlockLevelId}";

            buyButton.gameObject.SetActive(unlocked);
            buyButton.interactable = affordable;
            buyGroup.alpha = affordable ? 1f : unaffordableAlpha;
        }
    }
}
