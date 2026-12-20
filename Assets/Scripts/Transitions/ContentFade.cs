using System.Collections.Generic;
using UnityEngine;

namespace SaySuomi.Transitions
{
    /// <summary>
    /// Hides part of a screen until it has something to show, then fades it in. Hidden content
    /// cannot be tapped.
    /// </summary>
    internal sealed class ContentFade
    {
        private const float FadeSeconds = 0.3f;

        private readonly List<CanvasGroup> groups = new();
        private readonly TransitionRunner transition;

        private float alpha = 1f;

        /// <param name="host">Runs the fade, so it must be active while one plays.</param>
        public ContentFade(MonoBehaviour host)
        {
            transition = new TransitionRunner(host);
        }

        /// <summary>Adds an object to fade, which must not have a CanvasGroup yet.</summary>
        public void Add(GameObject item)
        {
            groups.Add(item.AddComponent<CanvasGroup>());
        }

        public void Hide()
        {
            transition.Snap();
            SetAlpha(0f);
        }

        /// <summary>Shows the content, without a fade if it already shows.</summary>
        public void Show(bool animate)
        {
            float from = alpha;

            transition.Play(
                animate && from < 1f ? FadeSeconds : 0f,
                t => SetAlpha(Mathf.Lerp(from, 1f, t)),
                () => SetAlpha(1f)
            );
        }

        /// <summary>Finishes a fade at once. Call it when the host is disabled.</summary>
        public void Snap()
        {
            transition.Snap();
        }

        private void SetAlpha(float value)
        {
            alpha = value;

            foreach (CanvasGroup group in groups)
            {
                group.alpha = value;
                group.blocksRaycasts = value > 0f;
            }
        }
    }
}
