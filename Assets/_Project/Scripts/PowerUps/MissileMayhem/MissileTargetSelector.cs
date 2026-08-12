using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Game.Gameplay
{
    /// <summary>
    /// Turns a tap into a chosen target while Missile Mayhem is picking one. Off unless the
    /// controller has switched it on, so it never competes with <see cref="AimInputController"/>
    /// for the same tap.
    /// </summary>
    public class MissileTargetSelector : MonoBehaviour
    {
        [SerializeField] Camera targetCamera;
        [Tooltip("Only these layers can be picked. Targetable, in this project.")]
        [SerializeField] LayerMask destructibleMask = 1 << 3;
        [SerializeField] float maxRayDistance = 100f;

        Action<TargetBase, Vector3> onPicked;
        int armedFrame = -1;

        public bool IsSelecting { get; private set; }

        void Awake()
        {
            if (targetCamera == null) targetCamera = Camera.main;
        }

        public void BeginSelection(Action<TargetBase, Vector3> pickedCallback)
        {
            onPicked = pickedCallback;
            IsSelecting = true;
            armedFrame = Time.frameCount;
        }

        public void CancelSelection()
        {
            IsSelecting = false;
            onPicked = null;
        }

        void Update()
        {
            if (!IsSelecting) return;

            // The tap that armed the power-up is still down on the frame selection opens. The UI
            // check below usually catches it, but skipping the arming frame outright means one
            // tap can never both arm the strike and choose its target.
            if (Time.frameCount == armedFrame) return;

            if (targetCamera == null) targetCamera = Camera.main;
            if (targetCamera == null) return;

            if (!TryGetPrimaryPress(out var screenPosition, out int pointerId)) return;

            // A tap that lands on the power-up slot or any other UI must not also pick a block.
            var eventSystem = EventSystem.current;
            if (eventSystem != null && eventSystem.IsPointerOverGameObject(pointerId)) return;

            var ray = targetCamera.ScreenPointToRay(screenPosition);
            if (!Physics.Raycast(ray, out var hit, maxRayDistance, destructibleMask, QueryTriggerInteraction.Ignore))
                return;

            // The collider may sit on a child of the target root, so search upwards.
            var target = hit.collider.GetComponentInParent<TargetBase>();
            if (target == null || target.IsCleared) return;

            var picked = onPicked;
            CancelSelection();
            picked?.Invoke(target, hit.point);
        }

        /// <summary>
        /// Same shape as <see cref="AimInputController"/>: touch first, mouse as the editor
        /// fallback. The pointer id matters because the UI check is per finger.
        /// </summary>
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
