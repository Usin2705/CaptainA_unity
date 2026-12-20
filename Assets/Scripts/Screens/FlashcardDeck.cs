using System;
using SaySuomi.Navigation;
using SaySuomi.Storage;
using SaySuomi.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SaySuomi.Screens
{
    /// <summary>One deck on FlashcardsScreen, with what is left to study today.</summary>
    public sealed class FlashcardDeck : MonoBehaviour
    {
        [Header("Deck")]
        [Tooltip("The name SaveData loads and saves this deck under.")]
        [SerializeField]
        private string deckName;

        [Tooltip("The deck unlocked by the secret code. Set this on one deck only.")]
        [SerializeField]
        private bool isSecret;

        [Header("Deck Display")]
        [SerializeField]
        private TextMeshProUGUI countsText;

        [Tooltip("Its right anchor is set from code. Hidden at 0%.")]
        [SerializeField]
        private RectTransform progressFill;

        [SerializeField]
        private TextMeshProUGUI progressText;

        [SerializeField]
        private Button studyButton;

        [Tooltip("Adds new cards. Only shown once today's new cards are done.")]
        [SerializeField]
        private Button learnMoreButton;

        [SerializeField]
        private TextMeshProUGUI learnMoreText;

        private StudyDeck deck;

        /// <summary>True for a deck only shown once the secret text has been entered.</summary>
        public bool IsSecret => isSecret;

        /// <param name="onQueued">Called once the cards to study are queued.</param>
        public void Bind(Action onQueued)
        {
            MissingReferences.Report(this);

            ButtonWiring.Replace(
                studyButton,
                () =>
                {
                    deck.Queue();
                    onQueued();
                }
            );
            ButtonWiring.Replace(
                learnMoreButton,
                () =>
                {
                    deck.QueueMore();
                    onQueued();
                }
            );
        }

        /// <summary>Loads the deck again, because a session changes its counts.</summary>
        public void Refresh()
        {
            deck = StudyDeck.Load(deckName);

            countsText.text =
                FormatCount(deck.NewCards, "new")
                + FormatCount(deck.LearningCards, "learning")
                + FormatCount(deck.DueCards, "due");

            progressFill.gameObject.SetActive(deck.Progress > 0);
            progressFill.anchorMax = new Vector2(deck.Progress, 1);
            progressText.text = (deck.Progress * 100).ToString("0.#") + "%";

            bool canLearnMore = deck.NewCards == 0 && deck.ExtraCards > 0;
            learnMoreButton.gameObject.SetActive(canLearnMore);
            learnMoreText.text = $"Learn {deck.ExtraCards} more";

            // Stays in view, but disabled, when there is nothing left to do at all.
            studyButton.gameObject.SetActive(deck.HasCards || !canLearnMore);
            studyButton.interactable = deck.HasCards;
        }

        private static string FormatCount(int count, string label)
        {
            string color = count > 0 ? Const.ANKI_NEW_COLOUR : Const.ANKI_GRAY_COLOUR;
            return TextUtils.WrapTextColor(count.ToString(), color) + $" {label}<space=1.2em>";
        }
    }
}
