using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Game.Gameplay;

namespace Game.Tutorials
{
    public class TutorialManager : MonoBehaviour
    {
        public enum TutorialState
        {
            None,
            AimTutorial,
            WaitingForShot,
            Completed
        }

        public const string CompletionKey = "FirstLevelTutorialCompleted";

        [Header("Gameplay references")]
        [SerializeField] LevelLoader levelLoader;
        [SerializeField] AimInputController aimInputController;
        [SerializeField] LaunchController launchController;
        [SerializeField] Camera gameplayCamera;
        [SerializeField, Min(0)] int targetPlacementIndex = 1;

        [Header("Tutorial UI")]
        [SerializeField] GameObject tutorialRoot;
        [SerializeField] RectTransform canvasRect;
        [SerializeField] Image darkOverlay;
        [SerializeField] RectTransform tutorialHand;
        [SerializeField] RectTransform targetHighlight;
        [SerializeField] RectTransform cannonHighlight;
        [SerializeField] RectTransform tutorialArrow;

        [Header("Presentation")]
        [SerializeField, Range(0f, 0.9f)] float overlayOpacity = 0.58f;
        [SerializeField, Min(0.2f)] float handTravelDuration = 1.25f;
        [SerializeField, Min(0f)] float endpointPause = 0.3f;
        [SerializeField, Min(0f)] float handStartOffset = 42f;
        [SerializeField, Min(0f)] float targetHighlightPadding = 46f;
        [SerializeField, Min(0.1f)] float highlightPulseSpeed = 2.2f;
        [SerializeField] Vector2 highlightScaleRange = new Vector2(0.92f, 1.08f);

        [Header("Debug")]
        [Tooltip("Runs Level 1 tutorial even when FirstLevelTutorialCompleted is already 1.")]
        [SerializeField] bool forceTutorial;

        public TutorialState State { get; private set; } = TutorialState.None;

        GameObject selectedTarget;
        Vector2 cannonCanvasPosition;
        Vector2 targetCanvasPosition;
        Vector2 targetHighlightSize = new Vector2(150f, 150f);
        float animationClock;

        void Awake()
        {
            if (tutorialRoot != null)
                tutorialRoot.SetActive(false);

            if (darkOverlay != null)
            {
                var color = darkOverlay.color;
                color.a = overlayOpacity;
                darkOverlay.color = color;
                darkOverlay.raycastTarget = false;
            }
        }

        void OnEnable()
        {
            if (aimInputController != null)
                aimInputController.OnAimInteractionStarted += HandleAimInteractionStarted;
            if (launchController != null)
                launchController.OnLaunched += HandleLaunched;
        }

        void OnDisable()
        {
            if (aimInputController != null)
                aimInputController.OnAimInteractionStarted -= HandleAimInteractionStarted;
            if (launchController != null)
                launchController.OnLaunched -= HandleLaunched;
        }

        IEnumerator Start()
        {
            if (!HasRequiredReferences())
            {
                State = TutorialState.None;
                enabled = false;
                yield break;
            }

            // LevelLoader and launcher initialize in Start. Waiting also makes this safe when
            // Gameplay is loaded additively by Bootstrap.
            while (levelLoader.CurrentLevel == null || launchController.LaunchPoint == null)
                yield return null;

            if (levelLoader.CurrentLevel.levelId != 1 ||
                (!forceTutorial && PlayerPrefs.GetInt(CompletionKey, 0) == 1))
            {
                State = TutorialState.Completed;
                tutorialRoot.SetActive(false);
                yield break;
            }

            while (levelLoader.SpawnedObjects.Count == 0)
                yield return null;

            int index = Mathf.Clamp(targetPlacementIndex, 0, levelLoader.SpawnedObjects.Count - 1);
            selectedTarget = levelLoader.SpawnedObjects[index];
            if (selectedTarget == null)
            {
                Debug.LogWarning("[TutorialManager] Selected Level 1 tutorial target is missing; tutorial skipped.", this);
                State = TutorialState.None;
                yield break;
            }

            ShowAimTutorial();
        }

        void LateUpdate()
        {
            if (State != TutorialState.AimTutorial && State != TutorialState.WaitingForShot)
                return;

            if (!RefreshTrackedPositions())
                return;

            targetHighlight.anchoredPosition = targetCanvasPosition;
            targetHighlight.sizeDelta = targetHighlightSize;
            cannonHighlight.anchoredPosition = cannonCanvasPosition;

            float pulse = (Mathf.Sin(Time.unscaledTime * highlightPulseSpeed) + 1f) * 0.5f;
            float scale = Mathf.Lerp(highlightScaleRange.x, highlightScaleRange.y, pulse);
            targetHighlight.localScale = Vector3.one * scale;
            cannonHighlight.localScale = Vector3.one * scale;

            if (State == TutorialState.AimTutorial)
                AnimateAimDemonstration();
        }

        bool HasRequiredReferences()
        {
            bool valid = levelLoader != null && aimInputController != null && launchController != null &&
                         gameplayCamera != null && tutorialRoot != null && canvasRect != null &&
                         darkOverlay != null && tutorialHand != null && targetHighlight != null &&
                         cannonHighlight != null && tutorialArrow != null;
            if (!valid)
                Debug.LogError("[TutorialManager] Required gameplay or UI reference is missing; tutorial disabled.", this);
            return valid;
        }

        void ShowAimTutorial()
        {
            animationClock = 0f;
            State = TutorialState.AimTutorial;
            tutorialRoot.SetActive(true);
            tutorialHand.gameObject.SetActive(true);
            tutorialArrow.gameObject.SetActive(true);
            targetHighlight.gameObject.SetActive(true);
            cannonHighlight.gameObject.SetActive(true);
            RefreshTrackedPositions();
        }

        void HandleAimInteractionStarted()
        {
            if (State != TutorialState.AimTutorial)
                return;

            State = TutorialState.WaitingForShot;
            tutorialHand.gameObject.SetActive(false);
            tutorialArrow.gameObject.SetActive(false);
        }

        void HandleLaunched()
        {
            if (State != TutorialState.AimTutorial && State != TutorialState.WaitingForShot)
                return;

            State = TutorialState.Completed;
            tutorialRoot.SetActive(false);
            PlayerPrefs.SetInt(CompletionKey, 1);
            PlayerPrefs.Save();
        }

        void AnimateAimDemonstration()
        {
            animationClock += Time.unscaledDeltaTime;
            float travel = Mathf.Max(0.2f, handTravelDuration);
            float cycle = travel + endpointPause * 2f;
            float phase = animationClock % cycle;
            float t = phase <= endpointPause ? 0f :
                      phase >= endpointPause + travel ? 1f :
                      (phase - endpointPause) / travel;
            float eased = t * t * (3f - 2f * t);

            Vector2 direction = (targetCanvasPosition - cannonCanvasPosition).normalized;
            Vector2 start = cannonCanvasPosition + direction * handStartOffset;
            tutorialHand.anchoredPosition = Vector2.Lerp(start, targetCanvasPosition, eased);

            Vector2 delta = targetCanvasPosition - start;
            tutorialArrow.anchoredPosition = start + delta * 0.55f;
            tutorialArrow.localEulerAngles = new Vector3(0f, 0f,
                Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        }

        bool RefreshTrackedPositions()
        {
            if (selectedTarget == null || launchController.LaunchPoint == null)
                return false;

            if (!TryWorldToCanvas(launchController.LaunchPoint.position, out cannonCanvasPosition))
                return false;

            Bounds bounds = GetVisualBounds(selectedTarget);
            if (!TryWorldToCanvas(bounds.center, out targetCanvasPosition))
                return false;

            targetHighlightSize = CalculateProjectedBoundsSize(bounds) +
                                  Vector2.one * targetHighlightPadding;
            return true;
        }

        bool TryWorldToCanvas(Vector3 worldPosition, out Vector2 localPosition)
        {
            Vector3 screen = gameplayCamera.WorldToScreenPoint(worldPosition);
            if (screen.z <= 0f)
            {
                localPosition = default;
                return false;
            }

            return RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect, screen, null, out localPosition);
        }

        Vector2 CalculateProjectedBoundsSize(Bounds bounds)
        {
            Vector3 min = bounds.min;
            Vector3 max = bounds.max;
            Vector2 localMin = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 localMax = new Vector2(float.MinValue, float.MinValue);

            for (int x = 0; x <= 1; x++)
            for (int y = 0; y <= 1; y++)
            for (int z = 0; z <= 1; z++)
            {
                var corner = new Vector3(x == 0 ? min.x : max.x,
                                         y == 0 ? min.y : max.y,
                                         z == 0 ? min.z : max.z);
                if (!TryWorldToCanvas(corner, out Vector2 local)) continue;
                localMin = Vector2.Min(localMin, local);
                localMax = Vector2.Max(localMax, local);
            }

            if (localMin.x == float.MaxValue)
                return new Vector2(110f, 110f);

            float diameter = Mathf.Max(localMax.x - localMin.x, localMax.y - localMin.y);
            return Vector2.one * Mathf.Max(80f, diameter);
        }

        static Bounds GetVisualBounds(GameObject target)
        {
            var renderers = target.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
                return new Bounds(target.transform.position, Vector3.one);

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        [ContextMenu("Reset First Level Tutorial Completion")]
        public void ResetCompletionForDebug()
        {
            PlayerPrefs.DeleteKey(CompletionKey);
            PlayerPrefs.Save();
        }
    }
}
