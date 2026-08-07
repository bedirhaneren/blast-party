using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Game.Gameplay
{
    public class AimInputController : MonoBehaviour
    {
        [SerializeField] LaunchController launchController;
        [SerializeField] ShotCounter shotCounter;
        [SerializeField] Camera aimCamera;
        [SerializeField] LayerMask tapTargetMask;
        [SerializeField] float maxRayDistance = 100f;
        [SerializeField, Min(1f)] private float missTargetDistance = 75f;

        [Header("Fallback (off by default)")]
        [SerializeField] bool allowPlaneFallback = false;
        [SerializeField] float planeHeight = 1f;

        Camera resolvedCamera;

        void Awake()
        {
            resolvedCamera = aimCamera != null ? aimCamera : Camera.main;

            if (launchController == null || shotCounter == null || resolvedCamera == null)
            {
                Debug.LogError($"[AimInputController] Missing required reference(s) on '{name}': " +
                    $"LaunchController={launchController != null}, ShotCounter={shotCounter != null}, Camera={resolvedCamera != null}. Disabling input.", this);
                enabled = false;
            }
        }

        void Update()
        {
            if (resolvedCamera == null) return;

            if (!TryGetPrimaryPress(out var screenPos, out int pointerId)) return;

            var eventSystem = EventSystem.current;
            if (eventSystem != null && eventSystem.IsPointerOverGameObject(pointerId)) return;

            if (shotCounter.RemainingShots <= 0) return;

            var ray = resolvedCamera.ScreenPointToRay(screenPos);
            Vector3 targetPoint;

            if (Physics.Raycast(ray, out var hit, maxRayDistance, tapTargetMask, QueryTriggerInteraction.Ignore))
            {
                targetPoint = hit.point;
            }
            else if (allowPlaneFallback)
            {
                var plane = new Plane(Vector3.up, new Vector3(0f, planeHeight, 0f));
                if (plane.Raycast(ray, out float enter))
                    targetPoint = ray.GetPoint(enter);
                else
                    targetPoint = ray.GetPoint(missTargetDistance);
            }
            else
            {
                targetPoint = ray.GetPoint(missTargetDistance);
            }

            launchController.LaunchAt(targetPoint);
        }

        static bool TryGetPrimaryPress(out Vector2 screenPosition, out int pointerId)
        {
            var touchscreen = Touchscreen.current;
            if (touchscreen != null)
            {
                var primaryTouch = touchscreen.primaryTouch;
                if (primaryTouch.press.wasPressedThisFrame)
                {
                    screenPosition = primaryTouch.position.ReadValue();
                    pointerId = primaryTouch.touchId.ReadValue();
                    return true;
                }
            }

            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                screenPosition = mouse.position.ReadValue();
                pointerId = -1;
                return true;
            }

            screenPosition = default;
            pointerId = -1;
            return false;
        }
    }
}
