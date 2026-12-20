using SaySuomi.Transitions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SaySuomi.Modals
{
    /// <summary>
    /// An error message in a form, which makes room for itself below the questions. Its text needs a
    /// LayoutElement.
    /// </summary>
    internal sealed class FormError
    {
        private const float Seconds = 0.2f;

        private readonly TextMeshProUGUI text;

        // Sets how much room the error takes from the questions above it.
        private readonly LayoutElement space;

        private readonly TransitionRunner transition;

        /// <param name="host">Runs the animation. Call <see cref="Hide"/> when it is disabled.</param>
        public FormError(TextMeshProUGUI text, MonoBehaviour host)
        {
            this.text = text;
            space = text.GetComponent<LayoutElement>();
            transition = new TransitionRunner(host);
        }

        /// <summary>
        /// Opens the space before the text appears, so the questions above it do not jump.
        /// </summary>
        public void Show(string message)
        {
            transition.Snap();
            text.text = message;

            float width = text.rectTransform.rect.width;
            float startHeight = space.preferredHeight;
            float endHeight = text.GetPreferredValues(width, Mathf.Infinity).y;

            void Apply(float t)
            {
                space.preferredHeight = Mathf.Lerp(startHeight, endHeight, t);
                text.alpha = Mathf.InverseLerp(0.5f, 1f, t);
            }

            transition.Play(Seconds, Apply, () => Apply(1f));
        }

        /// <summary>
        /// Keeps the space, so the form does not close up and open again if the retry fails too.
        /// </summary>
        public void FadeOut()
        {
            transition.Snap();
            float startAlpha = text.alpha;

            void Apply(float t)
            {
                text.alpha = startAlpha * (1f - t);
            }

            transition.Play(Seconds, Apply, () => Apply(1f));
        }

        /// <summary>Removes the text and its space at once.</summary>
        public void Hide()
        {
            transition.Snap();
            space.preferredHeight = 0f;
            text.alpha = 0f;
        }
    }
}
