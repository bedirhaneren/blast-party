using UnityEngine;
using Game.Core;

namespace Game.UI
{
    public class MainMenuController : MonoBehaviour
    {
        [SerializeField] SettingsController settingsController;

        public void OnPlayPressed()
        {
            GameManager.Instance.GoToLevelSelect();
        }

        public void OnSettingsPressed()
        {
            if (settingsController != null)
                settingsController.Show();
        }
    }
}
