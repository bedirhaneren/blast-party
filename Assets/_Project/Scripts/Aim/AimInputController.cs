using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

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

        bool isAiming;
        ButtonControl aimPress;
        Vector2 aimScreenPosition;
        int aimPointerId;
        bool aimIsOverUI;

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

        void OnDisable()
        {
            CancelAim();
        }

        void Update()
        {
            if (AimingSuspended)
            {
                CancelAim();
                return;
            }

            if (!isAiming && !TryBeginAim()) return;

            UpdateAim();
        }

        /// <summary>Starts aiming when a press lands on the play area and there is a shot to spend.</summary>
        bool TryBeginAim()
        {
            if (!TryGetPrimaryPress(out var control, out var screenPos, out int pointerId)) return false;
            if (IsOverUI(pointerId) || !HasShotAvailable()) return false;

            isAiming = true;
            aimPress = control;
            aimScreenPosition = screenPos;
            aimPointerId = pointerId;
            aimIsOverUI = false;

            OnAimInteractionStarted?.Invoke();
            return true;
        }

        /// <summary>Tracks the held pointer with the trajectory line and fires once it is let go.</summary>
        void UpdateAim()
        {
            if (aimPress.isPressed)
            {
                aimScreenPosition = ReadPointerPosition();
                aimIsOverUI = IsOverUI(aimPointerId);

                if (aimIsOverUI)
                    launchController.HideAim();
                else
                    launchController.ShowAim(ResolveTargetPoint(aimScreenPosition));

                return;
            }

            // Letting go over a button is how the player backs out of a shot.
            bool shouldFire = !aimIsOverUI && HasShotAvailable();
            CancelAim();

            if (shouldFire)
                launchController.LaunchAt(ResolveTargetPoint(aimScreenPosition));
        }

        void CancelAim()
        {
            if (!isAiming) return;

            isAiming = false;
            aimPress = null;
            launchController.HideAim();
        }

        bool HasShotAvailable()
        {
            return shotCounter.RemainingShots > 0 || launchController.CanLaunchWithoutShots;
        }

        static bool IsOverUI(int pointerId)
        {
            var eventSystem = EventSystem.current;
            return eventSystem != null && eventSystem.IsPointerOverGameObject(pointerId);
        }

        Vector3 ResolveTargetPoint(Vector2 screenPos)
        {
            var ray = resolvedCamera.ScreenPointToRay(screenPos);

            if (Physics.Raycast(ray, out var hit, maxRayDistance, tapTargetMask, QueryTriggerInteraction.Ignore))
                return hit.point;

            var targetPoint = ray.GetPoint(missTargetDistance);
            if (allowPlaneFallback)
            {
                var plane = new Plane(Vector3.up, new Vector3(0f, planeHeight, 0f));
                if (plane.Raycast(ray, out float enter))
                    targetPoint = ray.GetPoint(enter);
            }

            if (!clampMissesToPlayArea) return targetPoint;

            // Only misses get pulled back - a real hit is already inside the play area.
            return new Vector3(
                Mathf.Clamp(targetPoint.x, playAreaMin.x, playAreaMax.x),
                Mathf.Clamp(targetPoint.y, playAreaMin.y, playAreaMax.y),
                Mathf.Clamp(targetPoint.z, playAreaMin.z, playAreaMax.z));
        }

        Vector2 ReadPointerPosition()
        {
            return ((Pointer)aimPress.device).position.ReadValue();
        }

        static bool TryGetPrimaryPress(out ButtonControl press, out Vector2 screenPosition, out int pointerId)
        {
            var touchscreen = Touchscreen.current;
            if (touchscreen != null)
            {
                var primaryTouch = touchscreen.primaryTouch;
                if (primaryTouch.press.wasPressedThisFrame)
                {
                    press = primaryTouch.press;
                    screenPosition = primaryTouch.position.ReadValue();
                    pointerId = primaryTouch.touchId.ReadValue();
                    return true;
                }
            }

            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                press = mouse.leftButton;
                screenPosition = mouse.position.ReadValue();
                pointerId = -1;
                return true;
            }

            press = null;
            screenPosition = default;
            pointerId = -1;
            return false;
        }
    }
}
