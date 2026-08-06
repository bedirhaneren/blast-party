using System;
using System.Collections;
using UnityEngine;
using Game.Core;

namespace Game.Gameplay
{
    public abstract class TargetBase : MonoBehaviour
    {
        public event Action<TargetBase> OnCleared;

        public bool IsCleared { get; private set; }

        [SerializeField] float clearShrinkDuration = 0.12f;

        protected virtual void Start()
        {
            TargetRegistry.Instance?.Register(this);
        }

        protected virtual void OnDestroy()
        {
            TargetRegistry.Instance?.Unregister(this);
        }

        protected void MarkCleared()
        {
            if (IsCleared) return;
            IsCleared = true;

            if (ServiceLocator.TryGet<AudioManager>(out var audio))
                audio.PlayTargetCleared();

            OnCleared?.Invoke(this);
            StartCoroutine(ShrinkAndDestroy());
        }

        IEnumerator ShrinkAndDestroy()
        {
            var startScale = transform.localScale;
            float t = 0f;

            while (t < clearShrinkDuration)
            {
                t += Time.deltaTime;
                transform.localScale = Vector3.Lerp(startScale, Vector3.zero, t / clearShrinkDuration);
                yield return null;
            }

            Destroy(gameObject);
        }
    }
}
