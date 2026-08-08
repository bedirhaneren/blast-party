using System.Collections;
using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>
    /// Kicks the cannon back and tips its muzzle up when a shot goes out, then eases it home.
    /// Only the visual moves - the launch origin is a separate transform, so aiming is untouched.
    /// </summary>
    public class CannonRecoil : MonoBehaviour
    {
        [SerializeField] LaunchController launchController;
        [SerializeField] Transform recoilTarget;

        [Header("Kick")]
        [SerializeField] float kickBack = 0.22f;
        [SerializeField] float kickPitch = 6f;
        [Tooltip("Snap out fast, ease back slowly - that contrast is what sells the punch.")]
        [SerializeField] float kickDuration = 0.05f;
        [SerializeField] float returnDuration = 0.26f;

        Vector3 restPosition;
        Quaternion restRotation;
        Coroutine routine;

        void Awake()
        {
            if (launchController == null || recoilTarget == null)
            {
                Debug.LogError($"[CannonRecoil] Missing reference(s) on '{name}': " +
                    $"LaunchController={launchController != null}, RecoilTarget={recoilTarget != null}. Disabling.", this);
                enabled = false;
                return;
            }

            restPosition = recoilTarget.localPosition;
            restRotation = recoilTarget.localRotation;
        }

        void OnEnable()
        {
            launchController.OnLaunched += Fire;
        }

        void OnDisable()
        {
            launchController.OnLaunched -= Fire;

            // Never leave the cannon parked mid-kick.
            if (routine != null) { StopCoroutine(routine); routine = null; }
            if (recoilTarget != null)
            {
                recoilTarget.localPosition = restPosition;
                recoilTarget.localRotation = restRotation;
            }
        }

        void Fire()
        {
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(RecoilRoutine());
        }

        IEnumerator RecoilRoutine()
        {
            // start from wherever it currently is, so rapid shots stack cleanly
            var fromPos = recoilTarget.localPosition;
            var fromRot = recoilTarget.localRotation;

            var kickedPos = restPosition - Vector3.forward * kickBack;
            var kickedRot = restRotation * Quaternion.Euler(-kickPitch, 0f, 0f);

            float t = 0f;
            while (t < kickDuration)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / kickDuration);
                recoilTarget.localPosition = Vector3.Lerp(fromPos, kickedPos, k);
                recoilTarget.localRotation = Quaternion.Slerp(fromRot, kickedRot, k);
                yield return null;
            }

            t = 0f;
            while (t < returnDuration)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / returnDuration);
                float eased = 1f - (1f - k) * (1f - k);   // ease out, settles softly
                recoilTarget.localPosition = Vector3.Lerp(kickedPos, restPosition, eased);
                recoilTarget.localRotation = Quaternion.Slerp(kickedRot, restRotation, eased);
                yield return null;
            }

            recoilTarget.localPosition = restPosition;
            recoilTarget.localRotation = restRotation;
            routine = null;
        }
    }
}
