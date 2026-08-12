using System;
using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>
    /// One of the three Missile Mayhem rockets. Rides a cubic Bezier from the cannon to the
    /// selected target and reports back on arrival - it does not damage anything itself, because
    /// a single combined blast is fired once all three have landed.
    /// </summary>
    public class MissileProjectile : MonoBehaviour
    {
        [Header("Visual")]
        [Tooltip("Body of the missile. Rotated to face the direction of travel.")]
        [SerializeField] Transform visual;
        [Tooltip("Correction for the model's authored orientation, applied on top of the travel " +
                 "direction. The default turns rocket.glb's nose onto the missile's +Z.")]
        [SerializeField] Vector3 visualRotationOffset = new Vector3(43.67f, 124.66f, 74.77f);

        [Header("Flame")]
        [SerializeField] Transform flame;
        [Tooltip("The flame is two crossed quads, so it still reads when the missile flies " +
                 "straight at or away from the camera. Both are brightened together.")]
        [SerializeField] SpriteRenderer[] flameRenderers;
        [Tooltip("Scale cycle the flame runs while cruising: min -> max -> min.")]
        [SerializeField] float flamePulseMin = 0.85f;
        [SerializeField] float flamePulseMax = 1.1f;
        [SerializeField] float flamePulseSpeed = 14f;
        [Tooltip("Extra length and brightness over the last stretch of the flight.")]
        [SerializeField, Range(0f, 1f)] float finalApproachStart = 0.7f;
        [SerializeField] float finalApproachFlameScale = 1.45f;

        [Header("Trail")]
        [SerializeField] ParticleSystem smokeTrail;
        [SerializeField] TrailRenderer trail;

        [Header("Flight")]
        [Tooltip("Eases the missile off the launch rail and into the curve. 0 = constant speed.")]
        [SerializeField, Range(0f, 1f)] float launchEase = 0.35f;

        Vector3 p0, p1, p2, p3;
        float duration = 1f;
        float delay;
        float elapsed;
        bool launched;
        bool arrived;
        Action<MissileProjectile> onArrived;
        Vector3 lastPosition;
        Vector3 flameRestScale = Vector3.one;
        Color[] flameRestColors;

        /// <summary>
        /// Starts the run. <paramref name="startDelay"/> staggers the three launches without
        /// changing when they land - the controller shortens the flight to match.
        /// </summary>
        public void Launch(Vector3 start, Vector3 control1, Vector3 control2, Vector3 target,
                           float flightDuration, float startDelay, Action<MissileProjectile> arrivedCallback)
        {
            p0 = start;
            p1 = control1;
            p2 = control2;
            p3 = target;
            duration = Mathf.Max(0.05f, flightDuration);
            delay = Mathf.Max(0f, startDelay);
            onArrived = arrivedCallback;
            elapsed = 0f;
            arrived = false;
            launched = true;

            transform.position = p0;
            lastPosition = p0;

            // Point down the opening tangent straight away, so the first visible frame is not a
            // missile sitting sideways in the barrel.
            var opening = (p1 - p0).sqrMagnitude > 0.0001f ? (p1 - p0).normalized : Vector3.forward;
            ApplyRotation(opening);

            SetTrailEmission(delay <= 0f);
        }

        void Awake()
        {
            if (flame != null) flameRestScale = flame.localScale;

            if (flameRenderers != null)
            {
                flameRestColors = new Color[flameRenderers.Length];
                for (int i = 0; i < flameRenderers.Length; i++)
                    if (flameRenderers[i] != null) flameRestColors[i] = flameRenderers[i].color;
            }

            SetTrailEmission(false);
        }

        void Update()
        {
            if (!launched || arrived) return;

            if (delay > 0f)
            {
                delay -= Time.deltaTime;
                if (delay > 0f) return;
                SetTrailEmission(true);
            }

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = Ease(t);

            var position = Bezier(p0, p1, p2, p3, eased);
            var direction = position - lastPosition;
            transform.position = position;

            if (direction.sqrMagnitude > 0.000001f)
            {
                ApplyRotation(direction.normalized);
                lastPosition = position;
            }

            AnimateFlame(t);

            if (t >= 1f)
                Arrive();
        }

        /// <summary>Slight ease-in only: the tail of the flight stays fast so the three converge hard.</summary>
        float Ease(float t)
        {
            if (launchEase <= 0f) return t;
            return Mathf.Lerp(t, t * t * (3f - 2f * t), launchEase);
        }

        void ApplyRotation(Vector3 direction)
        {
            transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
            if (visual != null)
                visual.localRotation = Quaternion.Euler(visualRotationOffset);
        }

        void AnimateFlame(float t)
        {
            if (flame == null) return;

            float pulse = Mathf.Lerp(flamePulseMin, flamePulseMax,
                (Mathf.Sin(Time.time * flamePulseSpeed) + 1f) * 0.5f);

            // Burn harder on the way in, so the convergence reads as an acceleration.
            float approach = finalApproachStart >= 1f
                ? 0f
                : Mathf.Clamp01((t - finalApproachStart) / (1f - finalApproachStart));
            float boost = Mathf.Lerp(1f, finalApproachFlameScale, approach);

            flame.localScale = flameRestScale * (pulse * boost);

            if (flameRenderers == null || flameRestColors == null) return;

            for (int i = 0; i < flameRenderers.Length; i++)
            {
                if (flameRenderers[i] == null) continue;
                var c = flameRestColors[i];
                c.a = flameRestColors[i].a * Mathf.Lerp(0.85f, 1f, approach);
                flameRenderers[i].color = c;
            }
        }

        void SetTrailEmission(bool on)
        {
            if (smokeTrail != null)
            {
                var emission = smokeTrail.emission;
                emission.enabled = on;
                if (on && !smokeTrail.isPlaying) smokeTrail.Play();
            }

            if (trail != null)
            {
                trail.emitting = on;
                if (on) trail.Clear();
            }
        }

        void Arrive()
        {
            if (arrived) return;
            arrived = true;

            transform.position = p3;
            SetTrailEmission(false);

            if (visual != null) visual.gameObject.SetActive(false);
            if (flame != null) flame.gameObject.SetActive(false);

            onArrived?.Invoke(this);

            // Hang around just long enough for the smoke and trail already in the air to fade out
            // on their own rather than popping.
            float linger = 0f;
            if (smokeTrail != null)
            {
                smokeTrail.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                linger = Mathf.Max(linger, smokeTrail.main.startLifetime.constantMax);
            }
            if (trail != null) linger = Mathf.Max(linger, trail.time);

            Destroy(gameObject, linger + 0.1f);
        }

        public static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
        {
            float u = 1f - t;
            return (u * u * u) * a
                 + (3f * u * u * t) * b
                 + (3f * u * t * t) * c
                 + (t * t * t) * d;
        }
    }
}
