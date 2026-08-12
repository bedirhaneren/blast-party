using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Game.Gameplay;

namespace Game.UI
{
    public class NewObjectUnlockedPopup : MonoBehaviour, IPointerDownHandler
    {
        const string PrefsPrefix = "NewObjectUnlocked.";

        [Header("UI")]
        [SerializeField] CanvasGroup canvasGroup;
        [SerializeField] RectTransform contentRoot;
        [SerializeField] RectTransform glowTransform;
        [SerializeField] RectTransform objectTransform;
        [SerializeField] Image objectImage;
        [SerializeField] TMP_Text objectNameText;
        [Tooltip("One line on what the object does. Hidden when the unlock has nothing to say.")]
        [SerializeField] TMP_Text objectDescriptionText;
        [SerializeField] Button dismissButton;

        [Header("Gameplay lock")]
        [SerializeField] AimInputController aimInputController;

        [Header("Animation")]
        [SerializeField, Min(0.05f)] float fadeInDuration = 0.2f;
        [SerializeField, Min(0.05f)] float objectRevealDuration = 0.52f;
        [SerializeField, Min(0.05f)] float fadeOutDuration = 0.18f;
        [SerializeField, Min(0f)] float dismissDelay = 1f;
        [SerializeField] float glowRotationSpeed = 12f;
        [SerializeField] float glowPulseAmount = 0.06f;
        [SerializeField] float glowPulseSpeed = 1.8f;

        bool showing;
        bool canDismiss;
        bool aimWasEnabled;
        float previousTimeScale = 1f;
        Coroutine transitionRoutine;
        string pendingPrefsKey;

        void Awake()
        {
            if (dismissButton != null)
                dismissButton.onClick.RemoveListener(Dismiss);
        }

        void Update()
        {
            if (!showing || glowTransform == null) return;

            glowTransform.Rotate(0f, 0f, -glowRotationSpeed * Time.unscaledDeltaTime);
            float pulse = 1f + Mathf.Sin(Time.unscaledTime * glowPulseSpeed * Mathf.PI * 2f) * glowPulseAmount;
            glowTransform.localScale = Vector3.one * pulse;

        }

        public bool ShowUnlockedObject(Sprite objectSprite, string objectName, string description = null)
        {
            return ShowUnlockedObject(objectSprite, objectName, BuildObjectId(objectName), description);
        }

        public bool ShowUnlockedObjectEveryTime(Sprite objectSprite, string objectName, string description = null)
        {
            return Show(objectSprite, objectName, null, description);
        }

        public bool ShowUnlockedObject(Sprite objectSprite, string objectName, string objectId, string description = null)
        {
            string key = PrefsPrefix + BuildObjectId(objectId);
            if (PlayerPrefs.GetInt(key, 0) == 1)
                return false;

            return Show(objectSprite, objectName, key, description);
        }

        bool Show(Sprite objectSprite, string objectName, string prefsKey, string description)
        {
            if (objectSprite == null || string.IsNullOrWhiteSpace(objectName) || showing)
                return false;

            pendingPrefsKey = prefsKey;

            objectImage.sprite = objectSprite;
            objectImage.preserveAspect = true;
            objectNameText.text = objectName;

            if (objectDescriptionText != null)
            {
                bool described = !string.IsNullOrWhiteSpace(description);
                objectDescriptionText.gameObject.SetActive(described);
                if (described) objectDescriptionText.text = description;
            }

            gameObject.SetActive(true);
            LockGameplay();

            if (transitionRoutine != null)
                StopCoroutine(transitionRoutine);
            transitionRoutine = StartCoroutine(ShowRoutine());
            return true;
        }

        public void Dismiss()
        {
            if (!showing || !canDismiss) return;

            canDismiss = false;
            if (transitionRoutine != null)
                StopCoroutine(transitionRoutine);
            transitionRoutine = StartCoroutine(HideRoutine());
        }

        IEnumerator ShowRoutine()
        {
            showing = true;
            canDismiss = false;
            canvasGroup.alpha = 0f;
            contentRoot.localScale = Vector3.one;
            objectTransform.localScale = Vector3.zero;

            float elapsed = 0f;
            while (elapsed < fadeInDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Clamp01(elapsed / fadeInDuration);
                yield return null;
            }
            canvasGroup.alpha = 1f;

            elapsed = 0f;
            while (elapsed < objectRevealDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / objectRevealDuration);
                float scale = BackEaseOut(t);
                objectTransform.localScale = Vector3.one * scale;
                yield return null;
            }
            objectTransform.localScale = Vector3.one;

            elapsed = 0f;
            while (elapsed < dismissDelay)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            canDismiss = true;
            transitionRoutine = null;
        }

        IEnumerator HideRoutine()
        {
            float startAlpha = canvasGroup.alpha;
            float elapsed = 0f;
            while (elapsed < fadeOutDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, Mathf.Clamp01(elapsed / fadeOutDuration));
                yield return null;
            }

            showing = false;
            transitionRoutine = null;

            if (!string.IsNullOrEmpty(pendingPrefsKey))
            {
                PlayerPrefs.SetInt(pendingPrefsKey, 1);
                PlayerPrefs.Save();
                pendingPrefsKey = null;
            }

            UnlockGameplay();
            gameObject.SetActive(false);
        }

        void LockGameplay()
        {
            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;

            if (aimInputController != null)
            {
                aimWasEnabled = aimInputController.enabled;
                aimInputController.enabled = false;
            }
        }

        void UnlockGameplay()
        {
            Time.timeScale = previousTimeScale;
            if (aimInputController != null)
                aimInputController.enabled = aimWasEnabled;
        }

        void OnDisable()
        {
            if (!showing) return;
            showing = false;
            canDismiss = false;
            pendingPrefsKey = null;
            UnlockGameplay();
        }

        static float BackEaseOut(float t)
        {
            const float overshoot = 1.70158f;
            float x = t - 1f;
            return 1f + (overshoot + 1f) * x * x * x + overshoot * x * x;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (canDismiss)
                Dismiss();
        }

        static string BuildObjectId(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return "unknown";

            var builder = new StringBuilder(value.Length);
            foreach (char character in value.Trim().ToLowerInvariant())
            {
                if (char.IsLetterOrDigit(character))
                    builder.Append(character);
                else if (builder.Length > 0 && builder[builder.Length - 1] != '_')
                    builder.Append('_');
            }
            return builder.ToString().Trim('_');
        }

        [ContextMenu("Reset All Object Unlock Popups")]
        void ResetAllObjectUnlockPopups()
        {
            PlayerPrefs.DeleteKey(PrefsPrefix + "ice_cube");
            PlayerPrefs.Save();
        }
    }
}
