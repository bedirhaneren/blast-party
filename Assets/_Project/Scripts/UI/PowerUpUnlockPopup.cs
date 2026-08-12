using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class PowerUpUnlockPopup : MonoBehaviour
    {
        [SerializeField] GameObject panelRoot;
        [SerializeField] Text messageText;

        public void Show(string powerUpName)
        {
            messageText.text = powerUpName + " unlocked!";
            panelRoot.SetActive(true);
        }

        public void Hide()
        {
            panelRoot.SetActive(false);
        }
    }
}
