using UnityEngine;
using UnityEngine.UI;

namespace SaySuomi.Visuals
{
    /// <summary>
    /// Fades from transparent at the top to its colour at the bottom. Placed over the bottom edge
    /// of a scroll view, in the colour behind it, so the content does not end in a hard line.
    /// </summary>
    /// <remarks>
    /// Covers the content rather than using the softness of a RectMask2D, because an input field
    /// masks its own text and would ignore it.
    /// </remarks>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class EdgeFade : Graphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            Rect rect = GetPixelAdjustedRect();
            Color32 bottom = color;
            Color32 top = new(bottom.r, bottom.g, bottom.b, 0);

            vh.Clear();
            vh.AddVert(new Vector3(rect.xMin, rect.yMin), bottom, Vector4.zero);
            vh.AddVert(new Vector3(rect.xMin, rect.yMax), top, Vector4.zero);
            vh.AddVert(new Vector3(rect.xMax, rect.yMax), top, Vector4.zero);
            vh.AddVert(new Vector3(rect.xMax, rect.yMin), bottom, Vector4.zero);
            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(2, 3, 0);
        }
    }
}
