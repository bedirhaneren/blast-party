using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Game.Gameplay;

namespace Game.UI
{
    /// <summary>
    /// Power-up slot beside the cannon: the power-up's own art, a charge count and clear
    /// locked / ready / armed / spent states. Tapping it arms the power-up for the next shot.
    /// </summary>
    public class PowerUpButtonUI : MonoBehaviour
    {
        [SerializeField] PowerUpManager powerUpManager;
        [SerializeField] PowerUpDefinitionSO powerUp;
        [SerializeField] Button button;
        [SerializeField] Image icon;
        [SerializeField] Image glow;
        [SerializeField] RectTransform scaleTarget;
        [SerializeField] GameObject countBadge;
        [SerializeField] TMP_Text countText;
        [SerializeField] GameObject activeTimerRoot;
        [SerializeField] TMP_Text activeTimerText;
        [Tooltip("Radial Filled image that drains with the remaining time. Optional.")]
        [SerializeField] Image activeTimerFill;
        [Header("Locked state")]
        [SerializeField] GameObject lockedOverlay;
        [SerializeField] TMP_Text unlockLevelText;

        [Header("State tints")]
        [SerializeField] Color readyTint = Color.white;
        [SerializeField] Color lockedTint = new Color(0.30f, 0.31f, 0.38f, 0.85f);
        [SerializeField] Color spentTint = new Color(0.55f, 0.56f, 0.62f, 0.6f);

        [Header("Armed feedback")]
        [SerializeField] Color glowColor = new Color(1f, 0.82f, 0.32f);
        [SerializeField] float armedScale = 1.09f;
        [SerializeField] float glowPulseSpeed = 3.2f;
        [SerializeField] float glowMinAlpha = 0.35f;
        [SerializeField] float glowMaxAlpha = 0.75f;

        [Header("Press feedback")]
        [SerializeField] float pressScale = 0.9f;
        [SerializeField] float pressDuration = 0.18f;

        enum SlotState { Locked, Ready, Armed, Active, Spent }

        SlotState currentState = (SlotState)(-1);
        int shownCharges = -1;
        Coroutine pressRoutine;

        // Resting scale comes from the state, the press animation rides on top of it, and only
        // Update writes the transform - otherwise the two fight over it on the frame you tap.
        float stateScale = 1f;
        float pressFactor = 1f;

        void Awake()
        {
            if (powerUpManager == null || powerUp == null || button == null || icon == null ||
                glow == null || scaleTarget == null || countBadge == null || countText == null)
            {
                Debug.LogError($"[PowerUpButtonUI] Missing reference(s) on '{name}'. Disabling slot.", this);
                enabled = false;
                return;
            }

            button.onClick.AddListener(OnClick);
        }

        void OnDestroy()
        {
            if (button != null)
                button.onClick.RemoveListener(OnClick);
        }

        void Update()
        {
            var state = Evaluate(out int charges);

            if (state != currentState)
            {
                currentState = state;
                ApplyState(state);
            }

            int displayedValue = charges;

            if (displayedValue != shownCharges)
            {
                shownCharges = displayedValue;
                countText.text = displayedValue > 0 ? displayedValue.ToString() : "+";
            }

            bool showActiveTimer = state == SlotState.Active &&
                                   activeTimerRoot != null && activeTimerText != null;
            if (activeTimerRoot != null && activeTimerRoot.activeSelf != showActiveTimer)
                activeTimerRoot.SetActive(showActiveTimer);

            if (showActiveTimer)
            {
                // The panel carries the power-up's name itself, so only the countdown is driven here.
                activeTimerText.text = $"{powerUpManager.ActiveTimeRemaining:0.0}<size=54%> SEC</size>";

                if (activeTimerFill != null)
                {
                    activeTimerFill.fillAmount = powerUp.duration > 0f
                        ? Mathf.Clamp01(powerUpManager.ActiveTimeRemaining / powerUp.duration)
                        : 0f;
                }
            }

            if (state == SlotState.Armed || state == SlotState.Active)
            {
                float k = (Mathf.Sin(Time.unscaledTime * glowPulseSpeed) + 1f) * 0.5f;
                var c = glowColor;
                c.a = Mathf.Lerp(glowMinAlpha, glowMaxAlpha, k);
                glow.color = c;
            }

            scaleTarget.localScale = Vector3.one * (stateScale * pressFactor);
        }

        SlotState Evaluate(out int charges)
        {
            charges = 0;

            if (!powerUpManager.IsUnlocked(powerUp))
                return SlotState.Locked;

            charges = powerUpManager.GetRemainingCharges(powerUp);

            if (powerUpManager.IsActive(powerUp)) return SlotState.Active;
            if (powerUpManager.SelectedPowerUp == powerUp) return SlotState.Armed;
            return charges > 0 ? SlotState.Ready : SlotState.Spent;
        }

        void ApplyState(SlotState state)
        {
            bool locked = state == SlotState.Locked;
            if (lockedOverlay != null) lockedOverlay.SetActive(locked);
            if (unlockLevelText != null)
            {
                unlockLevelText.gameObject.SetActive(locked);
                if (locked) unlockLevelText.text = "LVL " + powerUp.unlockLevelId;
            }

            switch (state)
            {
                case SlotState.Locked:
                    icon.color = lockedTint;
                    countBadge.SetActive(false);
                    button.interactable = false;
                    SetGlow(false);
                    stateScale = 1f;
                    break;

                case SlotState.Ready:
                    icon.color = readyTint;
                    countBadge.SetActive(true);
                    button.interactable = true;
                    SetGlow(false);
                    stateScale = 1f;
                    break;

                case SlotState.Armed:
                    icon.color = readyTint;
                    countBadge.SetActive(true);
                    button.interactable = true;
                    SetGlow(true);
                    stateScale = armedScale;
                    break;

                case SlotState.Active:
                    icon.color = readyTint;
                    countBadge.SetActive(true);
                    button.interactable = false;
                    SetGlow(true);
                    stateScale = armedScale;
                    break;

                case SlotState.Spent:
                    icon.color = spentTint;
                    countBadge.SetActive(true);
                    button.interactable = true;
                    SetGlow(false);
                    stateScale = 1f;
                    break;
            }
        }

        void SetGlow(bool visible)
        {
            var c = glowColor;
            c.a = visible ? glowMaxAlpha : 0f;
            glow.color = c;
        }

        void OnClick()
        {
            if (powerUpManager.GetRemainingCharges(powerUp) <= 0)
            {
                PowerUpPurchasePopup.ShowFor(GetComponentInParent<Canvas>(), powerUpManager, powerUp, icon.sprite);
                return;
            }

            powerUpManager.SelectPowerUp(powerUp);

            if (pressRoutine != null) StopCoroutine(pressRoutine);
            pressRoutine = StartCoroutine(PressRoutine());
        }

        IEnumerator PressRoutine()
        {
            float t = 0f;

            while (t < pressDuration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / pressDuration);
                pressFactor = Mathf.Lerp(pressScale, 1f, k * k * (3f - 2f * k));
                yield return null;
            }

            pressFactor = 1f;
            pressRoutine = null;
        }
    }
}
