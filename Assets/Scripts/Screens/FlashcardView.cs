using System;
using SaySuomi.Navigation;
using SaySuomi.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SaySuomi.Screens
{
    /// <summary>Shows one flashcard: its two sides, etymology and illustration.</summary>
    public sealed class FlashcardView : MonoBehaviour
    {
        [SerializeField]
        private FlashcardSide front;

        [SerializeField]
        private FlashcardSide back;

        [SerializeField]
        private TextMeshProUGUI etymologyText;

        [SerializeField]
        private Image illustration;

        private Card card;
        private bool isAnswerShown;

        // Only this side can be recorded and scored.
        private FlashcardSide FinnishSide => card.IsFrontFinnish ? front : back;

        /// <param name="onDetailsTapped">Called when the learner asks for the score details.</param>
        public void Bind(Action onDetailsTapped)
        {
            MissingReferences.Report(this);

            front.Bind(onDetailsTapped);
            back.Bind(onDetailsTapped);
        }

        /// <summary>Starts a new card, with only its front visible.</summary>
        public void ShowFront(Card newCard, bool hideFinnish)
        {
            card = newCard;
            isAnswerShown = false;

            back.ShowText("");
            etymologyText.gameObject.SetActive(false);
            illustration.gameObject.SetActive(false);
            HideFinnish(hideFinnish);
        }

        /// <summary>
        /// Hides or shows a front in Finnish, so that the learner can practise listening. Does
        /// nothing once the answer shows.
        /// </summary>
        public void HideFinnish(bool hide)
        {
            if (!isAnswerShown)
            {
                front.ShowText(hide && card.IsFrontFinnish ? "" : card.frontText);
            }
        }

        /// <summary>Shows everything on the card, without a score.</summary>
        public void ShowAnswer()
        {
            isAnswerShown = true;

            front.ShowText(card.frontText);
            back.ShowText(card.backText);
            etymologyText.text = TextUtils.FormatEtymology(card.etymology);

            // Most cards have none, and the answer then takes its space.
            etymologyText.gameObject.SetActive(!string.IsNullOrEmpty(card.etymology));

            Sprite sprite = WordMedia.FindIllustration(card.illustration);
            illustration.sprite = sprite;
            illustration.gameObject.SetActive(sprite != null);
        }

        /// <summary>Shows that the side in Finnish is waiting for its score.</summary>
        public void ShowWaiting()
        {
            FinnishSide.ShowWaiting();
        }

        /// <summary>For when no score arrives.</summary>
        public void HideWaiting()
        {
            FinnishSide.HideWaiting();
        }

        /// <summary>Replaces the side in Finnish with its scored text, and offers the details.</summary>
        /// <param name="hasWarning">True if the server has a remark about the text.</param>
        public void ShowScore(string scoredText, bool hasWarning)
        {
            FinnishSide.ShowScore(scoredText, hasWarning);
        }
    }
}
