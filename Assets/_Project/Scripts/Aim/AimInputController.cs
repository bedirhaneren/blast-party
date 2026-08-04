using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Gameplay
{
    public class AimInputController : MonoBehaviour
    {
        [SerializeField] LaunchController launchController;
        [SerializeField] Camera aimCamera;

        void Update()
        {
            var pointer = Pointer.current;
            if (pointer == null) return;

            if (!pointer.press.wasPressedThisFrame) return;

            var cam = aimCamera != null ? aimCamera : Camera.main;
            var screenPos = pointer.position.ReadValue();
            var ray = cam.ScreenPointToRay(screenPos);
            launchController.Launch(ray.direction);
        }
    }
}
