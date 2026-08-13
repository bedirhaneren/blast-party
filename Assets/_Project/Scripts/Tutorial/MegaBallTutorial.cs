using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Game.Gameplay;

namespace Game.Tutorials
{
    /// <summary>
    /// Walks the player through the Mega Ball every time they enter the level that hands it to
    /// them: tap the slot, aim, release. The board stays live behind a dimmed overlay - the player
    /// performs each step themselves rather than watching a canned animation, so the tutorial
    /// advances off the same events the game already raises. It runs on every visit, including a
    /// retry, because the level is also the only place the power-up has just become usable.
    /// </summary>
    public class MegaBallTutorial : MonoBehaviour
    {
        public enum Step
        {
            None,
            TapPowerUp,
            Aim,
            Release,
            Completed
        }

        [Header("Gameplay references")]
        [SerializeField] LevelLoader levelLoader;
        [SerializeField] PowerUpManager powerUpManager;
        [SerializeField] PowerUpDefinitionSO megaBall;
        [Tooltip("Enable for timed power-ups that activate immediately when their slot is tapped.")]
        [SerializeField] bool activatesImmediately;
        [Tooltip("Enable for Missile Mayhem: after arming, the player taps one target instead of firing the cannon.")]
        [SerializeField] bool selectsSingleTarget;
        [SerializeField] MissileMayhemController missileMayhemController;
        [SerializeField] AimInputController aimInputController;
        [SerializeField] LaunchController launchController;
        [SerializeField] Camera gameplayCamera;
        [Tooltip("The slot the first step points at. Lives on the gameplay canvas, so it is tracked " +
                 "through screen space rather than assumed to share this canvas' scale.")]
        [SerializeField] RectTransform powerUpSlot;

        [Header("Tutorial UI")]
        [SerializeField] GameObject root;
        [SerializeField] RectTransform canvasRect;
        [SerializeField] Image darkOverlay;
        [Tooltip("Glow plus a copy of the slot art, drawn over the dimming so the slot reads as lit.")]
        [SerializeField] RectTransform spotlight;
        [Tooltip("Optional icon shown inside the shared tutorial spotlight for this power-up.")]
        [SerializeField] Sprite spotlightSprite;
        [SerializeField] RectTransform hand;
        [SerializeField] RectTransform bubble;
        [SerializeField] TMP_Text caption;
        [SerializeField] TMP_Text description;

        [Header("Copy")]
        [SerializeField] string tapMessage = "Tap the Mega Ball!";
        [SerializeField] string aimMessage = "Aim at the target!";
        [SerializeField] string releaseMessage = "Release to fire!";
        [Tooltip("What the power-up actually does. Kept on screen through all three steps.")]
        [SerializeField, TextArea] string megaBallDescription =
            "The giant ball clears a wide area around its impact point in one shot.";

        [Header("Presentation")]
        [SerializeField, Range(0f, 0.95f)] float overlayOpacity = 0.72f;
        [SerializeField] Vector2 bubbleOffset = new Vector2(0f, 210f);
        [Tooltip("Separate offset for the aiming/firing steps so the moving hand stays below the copy.")]
        [SerializeField] Vector2 firingBubbleOffset = new Vector2(0f, 430f);
        [Tooltip("The first step points at a slot near the screen edge, so the bubble slides back " +
                 "inside rather than hanging off it.")]
        [SerializeField, Min(0f)] float bubbleEdgeMargin = 28f;
        [SerializeField, Min(0.1f)] float tapPeriod = 1.1f;
        [SerializeField] float tapTravel = 26f;
        [SerializeField, Min(0.2f)] float dragDuration = 1.25f;
        [SerializeField, Min(0f)] float dragPause = 0.3f;
        [SerializeField, Min(0f)] float handStartOffset = 42f;
        [SerializeField, Min(0.1f)] float glowPulseSpeed = 2.4f;
        [SerializeField] Vector2 glowScaleRange = new Vector2(0.9f, 1.1f);

        public Step CurrentStep { get; private set; } = Step.None;

        Coroutine beginRoutine;
        GameObject aimTarget;
        Vector2 slotCanvasPosition;
        Vector2 cannonCanvasPosition;
        Vector2 targetCanvasPosition;
        float animationClock;

        void Awake()
        {
            if (root != null) root.SetActive(false);

            if (darkOverlay != null)
            {
                var color = darkOverlay.color;
                color.a = overlayOpacity;
                darkOverlay.color = color;
                // Purely a dimmer: the player still has to reach the slot and the board underneath.
                darkOverlay.raycastTarget = false;
            }
        }

        void OnEnable()
        {
            if (aimInputController != null)
                aimInputController.OnAimInteractionStarted += HandleAimStarted;
            if (launchController != null)
                launchController.OnLaunched += HandleLaunched;
            if (levelLoader != null)
                levelLoader.OnLevelLoaded += HandleLevelLoaded;
        }

        void OnDisable()
        {
            if (aimInputController != null)
                aimInputController.OnAimInteractionStarted -= HandleAimStarted;
            if (launchController != null)
                launchController.OnLaunched -= HandleLaunched;
            if (levelLoader != null)
                levelLoader.OnLevelLoaded -= HandleLevelLoaded;

            // Never leave the player unable to shoot because this component went away mid-step.
            SuspendAiming(false);
        }

        IEnumerator Start()
        {
            if (!HasRequiredReferences())
            {
                enabled = false;
                yield break;
            }

            // Retries and level changes come through OnLevelLoaded; this only covers the first
            // level, which is already loaded by the time anything subscribes.
            while (levelLoader.CurrentLevel == null)
                yield return null;

            HandleLevelLoaded(levelLoader.CurrentLevel);
        }

        void HandleLevelLoaded(LevelDataSO level)
        {
            bool wasRunning = beginRoutine != null ||
                              CurrentStep == Step.TapPowerUp ||
                              CurrentStep == Step.Aim ||
                              CurrentStep == Step.Release;

            if (beginRoutine != null)
            {
                StopCoroutine(beginRoutine);
                beginRoutine = null;
            }

            CurrentStep = Step.None;
            aimTarget = null;
            // Multiple power-up tutorials share the same presentation objects. Only the
            // tutorial that actually owned the previous step may release input or hide them.
            if (wasRunning)
            {
                SuspendAiming(false);
                if (root != null) root.SetActive(false);
            }

            if (level == null || level.levelId != megaBall.unlockLevelId) return;

            // Blocked from the moment the level is recognised, not from when the overlay appears,
            // or a fast tap during the spawn frames would slip an ordinary shot through.
            SuspendAiming(true);
            beginRoutine = StartCoroutine(BeginRoutine());
        }

        IEnumerator BeginRoutine()
        {
            while (launchController.LaunchPoint == null || levelLoader.SpawnedObjects.Count == 0)
                yield return null;

            aimTarget = PickCentreTarget();

            EnterStep(Step.TapPowerUp);
            beginRoutine = null;
        }

        /// <summary>
        /// The target nearest the middle of the stack, so the demonstration throws the Mega Ball
        /// where its blast is worth the most rather than at whatever spawned second.
        /// </summary>
        GameObject PickCentreTarget()
        {
            var spawned = levelLoader.SpawnedObjects;
            Bounds field = default;
            bool hasField = false;

            foreach (var candidate in spawned)
            {
                if (candidate == null) continue;
                var bounds = GetVisualBounds(candidate);
                if (!hasField) { field = bounds; hasField = true; }
                else field.Encapsulate(bounds);
            }

            if (!hasField) return null;

            GameObject best = null;
            float bestDistance = float.MaxValue;
            foreach (var candidate in spawned)
            {
                if (candidate == null) continue;
                // Height is ignored: the middle of the wall matters, not the middle row.
                Vector3 offset = GetVisualBounds(candidate).center - field.center;
                offset.y = 0f;
                float distance = offset.sqrMagnitude;
                if (distance >= bestDistance) continue;
                bestDistance = distance;
                best = candidate;
            }

            return best;
        }

        void LateUpdate()
        {
            if (CurrentStep != Step.TapPowerUp && CurrentStep != Step.Aim && CurrentStep != Step.Release)
                return;

            // The slot can be armed by tapping it directly, so watch for that rather than relying on
            // the button to tell us. Tapping it a second time disarms it, which puts the tutorial -
            // and the block on shooting - back to the first step.
            bool armed = activatesImmediately
                ? powerUpManager.SelectedPowerUp == megaBall || powerUpManager.IsActive(megaBall)
                : powerUpManager.SelectedPowerUp == megaBall;
            if (selectsSingleTarget && missileMayhemController != null)
                armed = powerUpManager.SelectedPowerUp == megaBall || missileMayhemController.IsRunning;

            if (CurrentStep == Step.TapPowerUp && armed)
                EnterStep(Step.Aim);
            else if (CurrentStep != Step.TapPowerUp && !armed)
                EnterStep(Step.TapPowerUp);

            if (selectsSingleTarget && CurrentStep == Step.Aim &&
                missileMayhemController != null &&
                missileMayhemController.CurrentState != MissileMayhemController.State.SelectingTarget)
            {
                CompleteTutorial(false);
                return;
            }

            RefreshTrackedPositions();
            animationClock += Time.unscaledDeltaTime;

            if (CurrentStep == Step.TapPowerUp)
                LayOutTapStep();
            else
                LayOutAimStep();
        }

        void EnterStep(Step step)
        {
            CurrentStep = step;
            animationClock = 0f;
            root.SetActive(true);
            if (description != null) description.text = megaBallDescription;

            switch (step)
            {
                case Step.TapPowerUp:
                    caption.text = tapMessage;
                    if (spotlightSprite != null)
                    {
                        var iconTransform = spotlight.Find("SlotIcon");
                        var spotlightImage = iconTransform != null
                            ? iconTransform.GetComponent<Image>()
                            : spotlight.GetComponentInChildren<Image>();
                        if (spotlightImage != null) spotlightImage.sprite = spotlightSprite;
                    }
                    spotlight.gameObject.SetActive(true);
                    hand.gameObject.SetActive(true);
                    // No ordinary shot on this level: the Mega Ball has to be armed first.
                    SuspendAiming(true);
                    break;

                case Step.Aim:
                    caption.text = aimMessage;
                    // The slot has done its job; from here the board itself is the subject.
                    spotlight.gameObject.SetActive(false);
                    hand.gameObject.SetActive(true);
                    // Missile Mayhem owns the cannon lock while its target selector listens for
                    // one tap. Releasing it here would also fire an ordinary cannon ball.
                    if (selectsSingleTarget)
                        missileMayhemController?.AdoptTutorialCannonLock();
                    else
                        SuspendAiming(false);
                    break;

                case Step.Release:
                    caption.text = releaseMessage;
                    spotlight.gameObject.SetActive(false);
                    hand.gameObject.SetActive(false);
                    SuspendAiming(false);
                    break;
            }
        }

        void SuspendAiming(bool suspended)
        {
            if (aimInputController != null)
                aimInputController.AimingSuspended = suspended;
        }

        void LayOutTapStep()
        {
            spotlight.anchoredPosition = slotCanvasPosition;
            float pulse = (Mathf.Sin(Time.unscaledTime * glowPulseSpeed) + 1f) * 0.5f;
            spotlight.localScale = Vector3.one * Mathf.Lerp(glowScaleRange.x, glowScaleRange.y, pulse);

            float phase = Mathf.Repeat(animationClock, tapPeriod) / tapPeriod;
            // Ease in towards the slot, snap back: reads as a tap rather than a hover.
            float press = phase < 0.5f ? Smooth(phase / 0.5f) : 1f - Smooth((phase - 0.5f) / 0.5f);
            hand.anchoredPosition = slotCanvasPosition + new Vector2(tapTravel, -tapTravel) * (1f - press);

            bubble.anchoredPosition = BubblePosition(slotCanvasPosition);
        }

        void LayOutAimStep()
        {
            bubble.anchoredPosition = BubblePosition(cannonCanvasPosition, firingBubbleOffset);
            if (CurrentStep != Step.Aim) return;

            if (activatesImmediately)
            {
                // Unlimited Shots is about quickly choosing different firing directions, not
                // lining up one prescribed target. Sweep the hand left and right over the board.
                float sweep = Mathf.Sin(animationClock * Mathf.PI * 1.35f);
                float halfWidth = Mathf.Min(canvasRect.rect.width * 0.3f, 300f);
                hand.anchoredPosition = cannonCanvasPosition +
                                        new Vector2(sweep * halfWidth, 185f);
                return;
            }

            if (selectsSingleTarget)
            {
                // Repeat a clear single-finger tap on the authored centre target. No swipe: this
                // power asks for exactly one point on the stack.
                float targetTapPhase = Mathf.Repeat(animationClock, tapPeriod) / tapPeriod;
                float targetTapPress = targetTapPhase < 0.5f ? Smooth(targetTapPhase / 0.5f) :
                                       1f - Smooth((targetTapPhase - 0.5f) / 0.5f);
                hand.anchoredPosition = targetCanvasPosition +
                                        new Vector2(tapTravel, -tapTravel) * (1f - targetTapPress);
                bubble.anchoredPosition = BubblePosition(targetCanvasPosition, firingBubbleOffset);
                return;
            }

            float travel = Mathf.Max(0.2f, dragDuration);
            float cycle = travel + dragPause * 2f;
            float phase = animationClock % cycle;
            float t = phase <= dragPause ? 0f :
                      phase >= dragPause + travel ? 1f :
                      (phase - dragPause) / travel;

            Vector2 direction = (targetCanvasPosition - cannonCanvasPosition).normalized;
            Vector2 start = cannonCanvasPosition + direction * handStartOffset;
            hand.anchoredPosition = Vector2.Lerp(start, targetCanvasPosition, Smooth(t));
        }

        Vector2 BubblePosition(Vector2 anchor)
        {
            return BubblePosition(anchor, bubbleOffset);
        }

        Vector2 BubblePosition(Vector2 anchor, Vector2 offset)
        {
            Vector2 position = anchor + offset;
            float limit = Mathf.Max(0f,
                canvasRect.rect.width * 0.5f - bubble.rect.width * 0.5f - bubbleEdgeMargin);
            position.x = Mathf.Clamp(position.x, -limit, limit);
            return position;
        }

        void HandleAimStarted()
        {
            if (CurrentStep == Step.Aim)
                EnterStep(Step.Release);
        }

        void HandleLaunched()
        {
            if (selectsSingleTarget) return;
            if (CurrentStep != Step.Aim && CurrentStep != Step.Release) return;

            CompleteTutorial(true);
        }

        void CompleteTutorial(bool releaseAiming)
        {
            CurrentStep = Step.Completed;
            if (releaseAiming) SuspendAiming(false);
            root.SetActive(false);
        }

        void RefreshTrackedPositions()
        {
            if (powerUpSlot != null)
            {
                Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, powerUpSlot.position);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    canvasRect, screen, null, out slotCanvasPosition);
            }

            if (launchController.LaunchPoint != null)
                TryWorldToCanvas(launchController.LaunchPoint.position, out cannonCanvasPosition);

            if (aimTarget != null)
                TryWorldToCanvas(GetVisualBounds(aimTarget).center, out targetCanvasPosition);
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

        static float Smooth(float value)
        {
            value = Mathf.Clamp01(value);
            return value * value * (3f - 2f * value);
        }

        bool HasRequiredReferences()
        {
            bool valid = levelLoader != null && powerUpManager != null && megaBall != null &&
                         aimInputController != null && launchController != null &&
                         gameplayCamera != null && root != null && canvasRect != null &&
                         darkOverlay != null && spotlight != null && hand != null &&
                         bubble != null && caption != null && description != null &&
                         (!selectsSingleTarget || missileMayhemController != null);
            if (!valid)
                Debug.LogError("[MegaBallTutorial] Required reference is missing; tutorial disabled.", this);
            return valid;
        }
    }
}
