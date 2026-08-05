using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class LevelResultPopup : MonoBehaviour
    {
        [SerializeField] GameObject panelRoot;
        [SerializeField] Text titleText;
        [SerializeField] Text starsText;
        [SerializeField] Text coinsText;
        [SerializeField] Button nextButton;
        [SerializeField] Button retryButton;
        [SerializeField] Button backButton;

        public void ShowWon(int stars, int coinsEarned, bool hasNextLevel)
        {
            titleText.text = "Kazandin!";
            starsText.text = new string('*', stars) + new string('-', Mathf.Max(0, 3 - stars));
            coinsText.text = $"+{coinsEarned} coin";
            nextButton.gameObject.SetActive(hasNextLevel);
            retryButton.gameObject.SetActive(false);
            backButton.gameObject.SetActive(true);
            panelRoot.SetActive(true);
        }

        public void ShowLost()
        {
            titleText.text = "Kaybettin";
            starsText.text = string.Empty;
            coinsText.text = string.Empty;
            nextButton.gameObject.SetActive(false);
            retryButton.gameObject.SetActive(true);
            backButton.gameObject.SetActive(true);
            panelRoot.SetActive(true);
        }

        public void Hide()
        {
            panelRoot.SetActive(false);
        }
    }
}
