using System;
using System.Collections;
using UnityEngine;

namespace SaySuomi.Transitions
{
    /// <summary>
    /// Plays one transition at a time, always reaching its end state, even when interrupted.
    /// </summary>
    internal sealed class TransitionRunner
    {
        // Longest step per frame, so a heavy screen's first frame does not skip the animation.
        private const float MaxStepSeconds = 1f / 30f;

        private readonly MonoBehaviour host;
        private Coroutine running;
        private Action finish;

        public TransitionRunner(MonoBehaviour host)
        {
            this.host = host;
        }

        public bool IsRunning => running != null;

        public void Play(float seconds, Action<float> apply, Action onFinish)
        {
            Snap();

            if (seconds <= 0f)
            {
                onFinish();
                return;
            }

            finish = onFinish;
            apply(0f);
            running = host.StartCoroutine(Drive(seconds, apply));
        }

        /// <summary>Jumps a running transition to its end state.</summary>
        public void Snap()
        {
            if (running == null)
            {
                return;
            }

            host.StopCoroutine(running);
            Complete();
        }

        private IEnumerator Drive(float seconds, Action<float> apply)
        {
            // One frame first, so a screen that builds rows in OnEnable has done so.
            yield return null;

            float elapsed = 0f;
            while (elapsed < seconds)
            {
                elapsed += Mathf.Min(Time.unscaledDeltaTime, MaxStepSeconds);
                float progress = Mathf.Clamp01(elapsed / seconds);
                apply(1f - (1f - progress) * (1f - progress) * (1f - progress));
                yield return null;
            }

            Complete();
        }

        private void Complete()
        {
            running = null;
            Action onFinish = finish;
            finish = null;
            onFinish();
        }
    }
}
