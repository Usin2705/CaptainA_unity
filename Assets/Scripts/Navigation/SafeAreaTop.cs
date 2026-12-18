using UnityEngine;
using UnityEngine.UI;

namespace SaySuomi.Navigation
{
    /// <summary>
    /// Keeps something at the top of a screen out from under the status bar and the camera
    /// cutout. It does nothing on a phone where the space above it is already enough.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaTop : MonoBehaviour
    {
        private enum Fit
        {
            /// <summary>Moves down and keeps its size.</summary>
            Move,

            /// <summary>Moves only its bottom edge, so a header still fills the top.</summary>
            Grow,

            /// <summary>Moves only its top edge, for what fills the space below a header.</summary>
            Shrink,
        }

        [SerializeField]
        private Fit fit = Fit.Move;

        [Tooltip("Free space above it in the layout. Only a taller status bar moves it.")]
        [SerializeField]
        [Min(0f)]
        private float spareSpace = 20f;

        private RectTransform rect;
        private Canvas rootCanvas;
        private float applied;

        private void OnEnable()
        {
            Apply();
        }

        // Checked every frame, because Unity has no event for the safe area or the scale changing.
        private void LateUpdate()
        {
            Apply();
        }

        private void Apply()
        {
            float shift = GetShift();

            if (Mathf.Approximately(shift, applied))
            {
                return;
            }

            // Only the difference is applied, so a position set elsewhere is kept.
            var change = new Vector2(0f, applied - shift);
            applied = shift;

            if (fit != Fit.Shrink)
            {
                rect.offsetMin += change;
            }

            if (fit != Fit.Grow)
            {
                rect.offsetMax += change;
            }

            // A layout group above does not notice a new size on its own.
            LayoutRebuilder.MarkLayoutForRebuild(rect);
        }

        private float GetShift()
        {
            if (rect == null)
            {
                rect = (RectTransform)transform;
            }

            if (rootCanvas == null)
            {
                Canvas canvas = GetComponentInParent<Canvas>();
                if (canvas == null)
                {
                    return applied;
                }

                rootCanvas = canvas.rootCanvas;
            }

            float covered = (Screen.height - Screen.safeArea.yMax) / rootCanvas.scaleFactor;
            return Mathf.Max(0f, covered - spareSpace);
        }
    }
}
