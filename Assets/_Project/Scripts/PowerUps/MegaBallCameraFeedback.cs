using System.Collections;
using UnityEngine;

namespace Game.Gameplay
{
    public class MegaBallCameraFeedback : MonoBehaviour
    {
        [SerializeField] Camera gameplayCamera;
        [SerializeField] PowerUpManager powerUpManager;
        [SerializeField] PowerUpDefinitionSO megaBall;
        [SerializeField] LaunchController launchController;

        [Header("Selection focus")]
        [SerializeField] float focusFovOffset = 4f;
        [SerializeField] float focusSpeed = 8f;

        [Header("Launch shake")]
        [SerializeField] float shakeDuration = 0.28f;
        [SerializeField] float shakeStrength = 0.13f;
        [SerializeField] float shakeFrequency = 34f;

        float defaultFov;
        Vector3 defaultLocalPosition;
        Coroutine shakeRoutine;

        void Awake()
        {
            if (gameplayCamera == null) gameplayCamera = Camera.main;
            if (gameplayCamera == null || powerUpManager == null || megaBall == null || launchController == null)
            {
                Debug.LogError("[MegaBallCameraFeedback] Required reference is missing.", this);
                enabled = false;
                return;
            }

            defaultFov = gameplayCamera.fieldOfView;
            defaultLocalPosition = gameplayCamera.transform.localPosition;
        }

        void OnEnable()
        {
            if (launchController != null) launchController.OnLaunched += HandleLaunched;
        }

        void OnDisable()
        {
            if (launchController != null) launchController.OnLaunched -= HandleLaunched;
            if (gameplayCamera != null)
            {
                gameplayCamera.fieldOfView = defaultFov;
                gameplayCamera.transform.localPosition = defaultLocalPosition;
            }
        }

        void Update()
        {
            bool selected = powerUpManager.SelectedPowerUp == megaBall;
            float targetFov = defaultFov - (selected ? focusFovOffset : 0f);
            gameplayCamera.fieldOfView = Mathf.Lerp(
                gameplayCamera.fieldOfView, targetFov,
                1f - Mathf.Exp(-focusSpeed * Time.unscaledDeltaTime));
        }

        void HandleLaunched()
        {
            if (launchController.LastLaunchedPowerUp != megaBall) return;
            if (shakeRoutine != null) StopCoroutine(shakeRoutine);
            shakeRoutine = StartCoroutine(ShakeRoutine());
        }

        IEnumerator ShakeRoutine()
        {
            float elapsed = 0f;
            while (elapsed < shakeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float normalized = Mathf.Clamp01(elapsed / shakeDuration);
                float strength = shakeStrength * (1f - normalized);
                float phase = elapsed * shakeFrequency;
                Vector3 offset = new Vector3(Mathf.Sin(phase * 1.17f), Mathf.Cos(phase), 0f) * strength;
                gameplayCamera.transform.localPosition = defaultLocalPosition + offset;
                yield return null;
            }

            gameplayCamera.transform.localPosition = defaultLocalPosition;
            shakeRoutine = null;
        }
    }
}
