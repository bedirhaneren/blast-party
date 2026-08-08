using UnityEngine;
using Game.Core;

namespace Game.UI
{
    public class MainMenuController : MonoBehaviour
    {
        public void OnPlayPressed()
        {
            GameManager.Instance.GoToLevelSelect();
        }
    }
}
