using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SaySuomi.Navigation
{
    /// <summary>
    /// Puts a scroll view back at the top each time it is shown. Screens and modals are reused,
    /// so one would otherwise open where it was last left. AppScreen adds this to every scroll
    /// view, so a new one needs no setup.
    /// </summary>
    /// <remarks>
    /// Closing an overlay or a modal keeps the place in the screen below, which stays active.
    /// </remarks>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ScrollRect))]
    internal sealed class ScrollToTopOnOpen : MonoBehaviour
    {
        private void OnEnable()
        {
            var scroll = GetComponent<ScrollRect>();
            if (scroll.content == null)
            {
                return;
            }

            scroll.StopMovement();

            // Every content is anchored to the top of its viewport, so 0 is the top. Setting
            // verticalNormalizedPosition instead would rebuild every canvas here.
            Vector2 position = scroll.content.anchoredPosition;
            scroll.content.anchoredPosition = new Vector2(position.x, 0f);
        }

        /// <summary>Adds this to every scroll view in a screen, except the lists in dropdowns.</summary>
        public static void AddTo(AppScreen screen)
        {
            foreach (ScrollRect scroll in screen.GetComponentsInChildren<ScrollRect>(true))
            {
                // A dropdown list opens at the selected option.
                if (
                    scroll.GetComponentInParent<TMP_Dropdown>(true) == null
                    && !scroll.TryGetComponent<ScrollToTopOnOpen>(out _)
                )
                {
                    scroll.gameObject.AddComponent<ScrollToTopOnOpen>();
                }
            }
        }
    }
}
