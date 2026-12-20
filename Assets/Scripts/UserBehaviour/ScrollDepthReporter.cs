#nullable enable

using System;
using SaySuomi.Diagnostics;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SaySuomi.UserBehaviour
{
    /// <summary>
    /// Reports the depth of a ScrollRect once a user scroll comes to rest.
    ///
    /// Only drags and wheel scrolls count, not programmatic resets (e.g. FeedbackPanel.ScrollToTop).
    /// Nothing is reported while the content fits, because it can only bounce.
    /// Lives on the GameObject of the ScrollRect so it receives the same drag events.
    /// </summary>
    /// <example>
    /// <code>
    /// void Awake()
    /// {
    ///     ScrollDepthReporter.Attach(
    ///         GetComponentInChildren&lt;ScrollRect&gt;(true),
    ///         depth => UserEvents.Track(new FeedbackPanelScrolled(depth, taskId))
    ///     );
    /// }
    /// </code>
    /// </example>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ScrollRect))]
    public sealed class ScrollDepthReporter
        : MonoBehaviour,
            IBeginDragHandler,
            IEndDragHandler,
            IScrollHandler
    {
        // Inertia left that would move the depth by less than this counts as at rest, well under MinDepthChange.
        const float SettleDepth = 0.1f;

        // Hold time before a scroll counts as at rest, so each wheel notch is not its own report.
        const float SettleSeconds = 0.05f;

        // Smaller changes are not reported.
        const float MinDepthChange = 0.1f;

        ScrollRect? scrollRect;
        Action<float>? report;
        bool isDragging;
        bool isArmed;
        float lastMovedAt;
        float lastReportedDepth = -1f;

        /// <summary>
        /// Reports depth (0 = top, 1 = bottom) to <paramref name="report"/>. Safe to call repeatedly.
        /// </summary>
        public static void Attach(ScrollRect? scrollRect, Action<float> report)
        {
            if (scrollRect == null)
            {
                Log.Warning(nameof(UserEvents), "No ScrollRect to report scroll depth for.");
                return;
            }

            if (!scrollRect.TryGetComponent(out ScrollDepthReporter reporter))
            {
                reporter = scrollRect.gameObject.AddComponent<ScrollDepthReporter>();
            }

            reporter.scrollRect = scrollRect;
            reporter.report = report;
        }

        // Each opening starts fresh, so revisiting a depth is reported again.
        void OnEnable()
        {
            isDragging = false;
            isArmed = false;
            lastReportedDepth = -1f;
        }

        /// <summary>A user drag starts: arms the reporter.</summary>
        public void OnBeginDrag(PointerEventData eventData)
        {
            isDragging = true;
            Arm();
        }

        /// <summary>The drag ends. Inertia may still be moving the content.</summary>
        public void OnEndDrag(PointerEventData eventData)
        {
            isDragging = false;
            lastMovedAt = Time.unscaledTime;
        }

        /// <summary>A mouse wheel or trackpad scroll: arms the reporter.</summary>
        public void OnScroll(PointerEventData eventData) => Arm();

        void Arm()
        {
            isArmed = true;
            lastMovedAt = Time.unscaledTime;
        }

        void LateUpdate()
        {
            if (!isArmed || isDragging || scrollRect == null)
            {
                return;
            }

            // Unity gives 0 or 1 here, depending on the direction of the bounce.
            float scrollable = ScrollableHeight(scrollRect);
            if (scrollable <= 0f)
            {
                isArmed = false;
                return;
            }

            if (!IsSettled(scrollRect, scrollable))
            {
                lastMovedAt = Time.unscaledTime;
                return;
            }

            if (Time.unscaledTime - lastMovedAt < SettleSeconds)
            {
                return;
            }

            isArmed = false;

            // Unity runs from bottom (0) to top (1), and the server expects the reverse.
            // Clamped for elastic overscroll.
            float depth = Mathf.Clamp01(1f - scrollRect.verticalNormalizedPosition);

            if (Mathf.Abs(depth - lastReportedDepth) < MinDepthChange)
            {
                return;
            }

            lastReportedDepth = depth;
            report?.Invoke(depth);
        }

        static float ScrollableHeight(ScrollRect scrollRect)
        {
            RectTransform viewport =
                scrollRect.viewport != null
                    ? scrollRect.viewport
                    : (RectTransform)scrollRect.transform;
            return scrollRect.content.rect.height - viewport.rect.height;
        }

        // Waiting for the speed to reach zero takes seconds of invisible creep after a flick.
        static bool IsSettled(ScrollRect scrollRect, float scrollable)
        {
            // Inertia decays exponentially, so the travel left is speed / -ln(decelerationRate).
            float remainingTravel =
                Mathf.Abs(scrollRect.velocity.y) / -Mathf.Log(scrollRect.decelerationRate);
            return remainingTravel / scrollable < SettleDepth;
        }
    }
}
