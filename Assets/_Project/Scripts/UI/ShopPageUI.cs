using System;
using System.Collections.Generic;
using UnityEngine;
using Game.Core;
using Game.Gameplay;

namespace Game.UI
{
    /// <summary>The main menu's Shop tab: sells power-up charges for coins.</summary>
    public class ShopPageUI : MonoBehaviour
    {
        [Serializable]
        public class Entry
        {
            public PowerUpDefinitionSO powerUp;
            public Sprite icon;
        }

        [SerializeField] Entry[] entries;
        [SerializeField] ShopItemUI itemPrefab;
        [SerializeField] RectTransform itemContainer;
        [SerializeField] CoinDisplay coinDisplay;

        readonly List<ShopItemUI> items = new List<ShopItemUI>();

        void Awake()
        {
            foreach (var entry in entries)
            {
                var item = Instantiate(itemPrefab, itemContainer);
                item.Bind(entry.powerUp, entry.icon, Buy);
                items.Add(item);
            }
        }

        void OnEnable()
        {
            RefreshItems();
        }

        void Buy(PowerUpDefinitionSO powerUp)
        {
            if (!PowerUpInventory.TryPurchaseCharge(powerUp)) return;

            if (ServiceLocator.TryGet<AudioManager>(out var audio))
                audio.PlayPowerUpUse();

            coinDisplay.Refresh();
            // Every row, not just the one bought: the others may no longer be affordable.
            RefreshItems();
        }

        void RefreshItems()
        {
            foreach (var item in items)
                item.Refresh();
        }
    }
}
