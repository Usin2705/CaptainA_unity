using System;
using SaySuomi.Navigation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SaySuomi.Screens
{
    /// <summary>
    /// One side of a flashcard. Next to its text it can show that a score is on its way, and then
    /// a button that opens the score details.
    /// </summary>
    /// <remarks>Goes on the object that holds the text, which gets narrower to make room.</remarks>
    public sealed class FlashcardSide : MonoBehaviour
    {
        // The width of the details button and the space beside it.
        private const float DetailsWidth = 116f;

        [SerializeField]
        private TextMeshProUGUI text;

        [Tooltip("Shown until the score arrives, in the place of the details button.")]
        [SerializeField]
        private GameObject waitIcon;

        [Tooltip("Opens the score details. Shown once the text has a score.")]
        [SerializeField]
        private Button detailsButton;

        [Tooltip("Shown when the server has a remark about the text.")]
        [SerializeField]
        private GameObject warning;

        private RectTransform area;

        // The right edge of the area while there is nothing next to the text.
        private float areaRight;

        private bool HasScore => detailsButton.gameObject.activeSelf;

        /// <param name="onDetailsTapped">
        /// Called when the learner taps the details button, or the text once it has a score.
        /// </param>
        public void Bind(Action onDetailsTapped)
        {
            MissingReferences.Report(this);

            area = (RectTransform)transform;
            areaRight = area.offsetMax.x;

            ButtonWiring.Replace(detailsButton, () => onDetailsTapped());
            ButtonWiring.Replace(
                text.GetComponent<Button>(),
                () =>
                {
                    if (HasScore)
                    {
                        onDetailsTapped();
                    }
                }
            );
        }

        /// <summary>Shows only a text, without a score.</summary>
        public void ShowText(string plainText)
        {
            text.text = plainText;
            ShowExtras(isWaiting: false, hasScore: false, hasWarning: false);
        }

        public void ShowWaiting()
        {
            ShowExtras(isWaiting: true, hasScore: false, hasWarning: false);
        }

        /// <summary>For when no score arrives. The text stays as it is.</summary>
        public void HideWaiting()
        {
            ShowExtras(isWaiting: false, hasScore: false, hasWarning: false);
        }

        /// <param name="hasWarning">True if the server has a remark about the text.</param>
        public void ShowScore(string scoredText, bool hasWarning)
        {
            text.text = scoredText;
            ShowExtras(isWaiting: false, hasScore: true, hasWarning);
        }

        private void ShowExtras(bool isWaiting, bool hasScore, bool hasWarning)
        {
            waitIcon.SetActive(isWaiting);
            detailsButton.gameObject.SetActive(hasScore);
            warning.SetActive(hasWarning);

            float right = isWaiting || hasScore ? areaRight - DetailsWidth : areaRight;
            area.offsetMax = new Vector2(right, area.offsetMax.y);
        }
    }
}
