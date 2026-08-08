using TMPro;
using UnityEngine;
using Game.Core;
using Game.Gameplay;

namespace Game.UI
{
    /// <summary>
    /// Shows the player's coin balance. Progression has no change event, so this polls on a
    /// slow interval and only touches the text when the number actually moves.
    /// </summary>
    public class CoinDisplay : MonoBehaviour
    {
        [SerializeField] TMP_Text amountText;
        [SerializeField, Min(0.05f)] float refreshInterval = 0.5f;

        int shownAmount = -1;
        float timer;

        void Awake()
        {
            if (amountText == null)
            {
                Debug.LogError($"[CoinDisplay] amountText is not assigned on '{name}'. Disabling.", this);
                enabled = false;
            }
        }

        void OnEnable()
        {
            timer = 0f;
            shownAmount = -1;
            Refresh();
        }

        void Update()
        {
            timer += Time.unscaledDeltaTime;
            if (timer < refreshInterval) return;
            timer = 0f;
            Refresh();
        }

        public void Refresh()
        {
            if (!ServiceLocator.TryGet<ProgressionManager>(out var progression)) return;
            if (progression.Data == null) return;

            int coins = progression.Data.coins;
            if (coins == shownAmount) return;

            shownAmount = coins;
            amountText.text = coins.ToString("N0");
        }
    }
}
