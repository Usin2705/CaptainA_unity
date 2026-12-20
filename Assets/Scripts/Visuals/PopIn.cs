using System.Collections;
using UnityEngine;

namespace SaySuomi.Visuals
{
    /// <summary>
    /// Makes an object grow into view each time it is shown, so that it does not appear out of
    /// nowhere. It ends at its normal size, and a layout group keeps its full space from the start.
    /// </summary>
    public sealed class PopIn : MonoBehaviour
    {
        private const float Seconds = 0.3f;

        // Keeps a slow frame, such as when a score arrives, from skipping the animation.
        private const float MaxStepSeconds = 0.05f;

        // Grows to about 10% over the normal size before it settles.
        private const float Overshoot = 1.7f;

        private void OnEnable()
        {
            StartCoroutine(Grow());
        }

        // Unity stops the coroutine when the object is hidden, perhaps halfway.
        private void OnDisable()
        {
            transform.localScale = Vector3.one;
        }

        private IEnumerator Grow()
        {
            for (
                float elapsed = 0f;
                elapsed < Seconds;
                elapsed += Mathf.Min(Time.unscaledDeltaTime, MaxStepSeconds)
            )
            {
                transform.localScale = Vector3.one * ScaleAt(elapsed / Seconds);
                yield return null;
            }

            transform.localScale = Vector3.one;
        }

        // The "ease out back" curve: 0 at the start, 1 at the end.
        private static float ScaleAt(float t)
        {
            float left = t - 1f;
            return 1f + left * left * ((Overshoot + 1f) * left + Overshoot);
        }
    }
}
