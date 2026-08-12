using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Game.Gameplay
{
    public class AimInputController : MonoBehaviour
    {
        public event Action OnAimInteractionStarted;

        /// <summary>
        /// While set, taps are ignored so no shot can be fired. The Mega Ball tutorial holds this
        /// until the player has armed the power-up, which is the whole point of that level.
        /// Whoever sets it is responsible for clearing it.
        /// </summary>
        public bool AimingSuspended { get; set; }

        [SerializeField] LaunchController launchController;
        [SerializeField] ShotCounter shotCounter;
        [SerializeField] Camera aimCamera;
        [SerializeField] LayerMask tapTargetMask;
        [SerializeField] float maxRayDistance = 100f;
        [SerializeField, Min(1f)] private float missTargetDistance = 75f;

        [Header("Fallback (off by default)")]
        [SerializeField] bool allowPlaneFallback = false;
        [SerializeField] float planeHeight = 1f;

        [Header("Play area")]
        [Tooltip("A tap that hits nothing is pulled back into this box, so a shot at the empty " +
                 "sky still travels to the table instead of sailing off past the painted floor.")]
        [SerializeField] bool clampMissesToPlayArea = true;
        [SerializeField] Vector3 playAreaMin = new Vector3(-2.5f, 1.05f, 2.5f);
        [SerializeField] Vector3 playAreaMax = new Vector3(2.5f, 2.6f, 6.0f);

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
            if (resolvedCamera == null || AimingSuspended) return;

            if (!TryGetPrimaryPress(out var screenPos, out int pointerId)) return;

            var eventSystem = EventSystem.current;
            if (eventSystem != null && eventSystem.IsPointerOverGameObject(pointerId)) return;

            if (shotCounter.RemainingShots <= 0 && !launchController.CanLaunchWithoutShots) return;

            OnAimInteractionStarted?.Invoke();

            var ray = resolvedCamera.ScreenPointToRay(screenPos);
            Vector3 targetPoint;

            if (Physics.Raycast(ray, out var hit, maxRayDistance, tapTargetMask, QueryTriggerInteraction.Ignore))
            {
                targetPoint = hit.point;
            }
            else
            {
                if (allowPlaneFallback)
                {
                    var plane = new Plane(Vector3.up, new Vector3(0f, planeHeight, 0f));
                    targetPoint = plane.Raycast(ray, out float enter)
                        ? ray.GetPoint(enter)
                        : ray.GetPoint(missTargetDistance);
                }
                else
                {
                    targetPoint = ray.GetPoint(missTargetDistance);
                }

                // Only misses get pulled back - a real hit is already inside the play area.
                if (clampMissesToPlayArea)
                {
                    targetPoint = new Vector3(
                        Mathf.Clamp(targetPoint.x, playAreaMin.x, playAreaMax.x),
                        Mathf.Clamp(targetPoint.y, playAreaMin.y, playAreaMax.y),
                        Mathf.Clamp(targetPoint.z, playAreaMin.z, playAreaMax.z));
                }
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
