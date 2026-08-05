using UnityEngine;
using Game.Core;

namespace Game.UI
{
    // Temporary placeholder for testing - full main menu design belongs to a later phase.
    public class MainMenuController : MonoBehaviour
    {
        public void OnPlayPressed()
        {
            GameManager.Instance.GoToLevelSelect();
        }
    }
}
