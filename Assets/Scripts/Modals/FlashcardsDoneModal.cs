using SaySuomi.Navigation;
using SaySuomi.Screens;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SaySuomi.Modals
{
    /// <summary>Ends a flashcard session. Every way of closing it goes back to the decks.</summary>
    public sealed class FlashcardsDoneModal : ModalScreen
    {
        [SerializeField]
        private TextMeshProUGUI messageText;

        [SerializeField]
        private Button decksButton;

        protected override void Bind()
        {
            ButtonWiring.Replace(decksButton, () => Navigator.GetManager().Back());

            // The session below has no cards left to show.
            OnBack = () =>
            {
                Navigator.GetManager().PopTo<FlashcardsScreen>();
                return true;
            };
        }

        /// <param name="studiedCards">How many cards were graded in the session.</param>
        public void Show(int studiedCards)
        {
            messageText.text =
                studiedCards == 1 ? "You studied 1 card." : $"You studied {studiedCards} cards.";
        }
    }
}
