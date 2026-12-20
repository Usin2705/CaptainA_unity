using System;
using SaySuomi.Navigation;
using UnityEngine;

namespace SaySuomi.Transitions
{
    /// <summary>Animation curves and durations. See docs/NEW/TRANSITIONS.md.</summary>
    internal static class ScreenTransitions
    {
        public const float ScreenSeconds = 0.25f;
        public const float ModalSeconds = 0.2f;

        private const float ModalStartScale = 0.95f;

        public static Action<float> Slide(AppScreen from, AppScreen to, bool forward)
        {
            float direction = forward ? 1f : -1f;
            float width = to.Rect.rect.width;

            return t =>
            {
                to.Rect.anchoredPosition =
                    to.HomePosition + new Vector2(direction * width * (1f - t), 0f);
                from.Rect.anchoredPosition =
                    from.HomePosition - new Vector2(direction * width * t, 0f);
            };
        }

        public static Action<float> SlideVertical(AppScreen screen, bool opening)
        {
            float height = screen.Rect.rect.height;

            return t =>
            {
                float hidden = opening ? 1f - t : t;
                screen.Rect.anchoredPosition =
                    screen.HomePosition - new Vector2(0f, height * hidden);
            };
        }

        public static Action<float> Modal(ModalScreen modal, bool opening)
        {
            return t =>
            {
                float shown = opening ? t : 1f - t;
                modal.Group.alpha = shown;
                modal.Rect.localScale = Vector3.one * Mathf.Lerp(ModalStartScale, 1f, shown);
            };
        }
    }
}
