using SaySuomi.Navigation;
using SaySuomi.Transitions;
using UnityEngine;
using UnityEngine.UI;

namespace SaySuomi.Visuals
{
    /// <summary>
    /// Lets a large TopPanel shrink to the size it has on other screens. The content below follows
    /// its bottom edge, and the logo fades out.
    /// </summary>
    /// <remarks>The scene holds the large layout, and the fields hold the small one.</remarks>
    public sealed class CollapsibleTopPanel : MonoBehaviour
    {
        private const float Seconds = 0.3f;

        [SerializeField]
        private RectTransform title;

        [Tooltip("Only visible while the panel is large.")]
        [SerializeField]
        private Graphic logo;

        [Tooltip("Moves with the bottom edge of the panel. Anchored to the top of the screen.")]
        [SerializeField]
        private RectTransform content;

        [Header("Small Layout")]
        [SerializeField]
        private float smallHeight = 250f;

        [SerializeField]
        private Vector2 smallTitlePosition = new(80f, -20f);

        private RectTransform rect;
        private TransitionRunner transition;
        private bool isCollapsed;

        private float largeHeight;
        private Vector2 largeTitlePosition;
        private Vector2 largeContentPosition;

        /// <summary>Remembers the large layout. Call it once, before anything else.</summary>
        public void Bind()
        {
            MissingReferences.Report(this);

            rect = (RectTransform)transform;
            transition = new TransitionRunner(this);

            largeHeight = rect.rect.height;
            largeTitlePosition = title.anchoredPosition;
            largeContentPosition = content.anchoredPosition;
        }

        // Unity stops the animation when the screen closes, perhaps halfway.
        private void OnDisable()
        {
            transition?.Snap();
        }

        /// <summary>Shrinks the panel. Does nothing if it is small or shrinking already.</summary>
        public void Collapse()
        {
            if (isCollapsed)
            {
                return;
            }

            isCollapsed = true;
            transition.Play(Seconds, Apply, () => Apply(1f));
        }

        /// <param name="t">0 is the large layout, and 1 the small one.</param>
        private void Apply(float t)
        {
            float height = Mathf.Lerp(largeHeight, smallHeight, t);

            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            title.anchoredPosition = Vector2.Lerp(largeTitlePosition, smallTitlePosition, t);
            content.anchoredPosition = largeContentPosition + new Vector2(0f, largeHeight - height);

            Color color = logo.color;
            color.a = 1f - t;
            logo.color = color;
        }
    }
}
