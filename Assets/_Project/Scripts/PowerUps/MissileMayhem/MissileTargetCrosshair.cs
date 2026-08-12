using UnityEngine;

namespace Game.Gameplay
{
    /// <summary>
    /// Lock-on marker that sits on the chosen block until the missiles land. Billboards so the
    /// flat sprite always reads square to the player.
    /// </summary>
    public class MissileTargetCrosshair : MonoBehaviour
    {
        [SerializeField] Transform scaleRoot;
        [SerializeField] SpriteRenderer sprite;

        [Header("Lock-on")]
        [Tooltip("Punch from small, past full size, back to rest.")]
        [SerializeField] float startScale = 0.7f;
        [SerializeField] float overshootScale = 1.15f;
        [SerializeField] float restScale = 1f;
        [SerializeField, Min(0.05f)] float lockOnDuration = 0.25f;

        [Header("Idle")]
        [SerializeField] float spinSpeed = -35f;
        [SerializeField] float breatheAmount = 0.04f;
        [SerializeField] float breatheSpeed = 2.4f;

        [Header("Billboard")]
        [SerializeField] bool faceCamera = true;

        Camera cachedCamera;
        float age;
        float spin;

        void Awake()
        {
            if (scaleRoot == null) scaleRoot = transform;
            cachedCamera = Camera.main;
            scaleRoot.localScale = Vector3.one * startScale;
        }

        void LateUpdate()
        {
            age += Time.unscaledDeltaTime;

            float scale;
            if (age < lockOnDuration)
            {
                // 0 -> overshoot over the first 60%, then settle back onto rest.
                float t = age / lockOnDuration;
                scale = t < 0.6f
                    ? Mathf.Lerp(startScale, overshootScale, Smooth(t / 0.6f))
                    : Mathf.Lerp(overshootScale, restScale, Smooth((t - 0.6f) / 0.4f));
            }
            else
            {
                scale = restScale * (1f + Mathf.Sin(age * breatheSpeed * Mathf.PI * 2f) * breatheAmount);
            }

            scaleRoot.localScale = Vector3.one * scale;

            spin += spinSpeed * Time.unscaledDeltaTime;

            if (!faceCamera) return;
            if (cachedCamera == null) cachedCamera = Camera.main;
            if (cachedCamera == null) return;

            transform.rotation = cachedCamera.transform.rotation * Quaternion.Euler(0f, 0f, spin);
        }

        public void SetColor(Color color)
        {
            if (sprite != null) sprite.color = color;
        }

        static float Smooth(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }
    }
}
