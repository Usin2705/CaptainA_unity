using UnityEngine;
using UnityEngine.UI;

namespace SaySuomi.Visuals
{
    /// <summary>
    /// Fades the content of a scroll view into the colour behind it, so it does not end in a hard
    /// line. Placed over the top or bottom edge, as a child of the scroll view.
    /// </summary>
    /// <remarks>
    /// Covers the content rather than using the softness of a RectMask2D, because an input field
    /// masks its own text and would ignore it.
    /// </remarks>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class EdgeFade : Graphic
    {
        [Tooltip("The solid side. A top fade only shows once the content is scrolled.")]
        [SerializeField]
        private Edge edge;

        private ScrollRect scrollRect;

        protected override void OnEnable()
        {
            base.OnEnable();

            // The bottom always shows, because the content has padding there to clear it. At the
            // top it would cover the first line.
            scrollRect = edge == Edge.Top ? GetComponentInParent<ScrollRect>() : null;
            if (scrollRect != null)
            {
                scrollRect.onValueChanged.AddListener(FollowScroll);
                FollowScroll(default);
            }
        }

        protected override void OnDisable()
        {
            if (scrollRect != null)
            {
                scrollRect.onValueChanged.RemoveListener(FollowScroll);
            }

            base.OnDisable();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            Rect rect = GetPixelAdjustedRect();
            Color32 solid = color;
            Color32 clear = new(solid.r, solid.g, solid.b, 0);
            Color32 bottom = edge == Edge.Bottom ? solid : clear;
            Color32 top = edge == Edge.Top ? solid : clear;

            vh.Clear();
            vh.AddVert(new Vector3(rect.xMin, rect.yMin), bottom, Vector4.zero);
            vh.AddVert(new Vector3(rect.xMin, rect.yMax), top, Vector4.zero);
            vh.AddVert(new Vector3(rect.xMax, rect.yMax), top, Vector4.zero);
            vh.AddVert(new Vector3(rect.xMax, rect.yMin), bottom, Vector4.zero);
            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(2, 3, 0);
        }

        // Reaches full strength once the content has scrolled by the height of the fade. Every
        // content is anchored to the top of its viewport, so 0 is the top.
        private void FollowScroll(Vector2 _)
        {
            float scrolled = scrollRect.content.anchoredPosition.y;
            canvasRenderer.SetAlpha(Mathf.Clamp01(scrolled / rectTransform.rect.height));
        }

        private enum Edge
        {
            Bottom,
            Top,
        }
    }
}
