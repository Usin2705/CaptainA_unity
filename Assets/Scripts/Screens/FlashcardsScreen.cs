using SaySuomi.Modals;
using SaySuomi.Navigation;
using SaySuomi.Utils;
using UnityEngine;
using UnityEngine.UI;

namespace SaySuomi.Screens
{
    /// <summary>
    /// Lists the flashcard decks. To add one, add a <c>FlashcardDeck</c> prefab to the list and set
    /// its deck name.
    /// </summary>
    public class FlashcardsScreen : AppScreen
    {
        [SerializeField]
        private Button backButton;

        private FlashcardDeck[] decks;

        protected override void Bind()
        {
            ButtonWiring.Replace(backButton, () => Navigator.GetManager().Back());

            decks = GetComponentsInChildren<FlashcardDeck>(true);
            foreach (FlashcardDeck deck in decks)
            {
                deck.Bind(onQueued: () => Navigator.GetManager().Push<FlashcardSessionScreen>());
            }
        }

        private void OnEnable()
        {
            bool isSecretUnlocked = IsSecretUnlocked();
            foreach (FlashcardDeck deck in decks)
            {
                bool isShown = !deck.IsSecret || isSecretUnlocked;
                deck.gameObject.SetActive(isShown);
                if (isShown)
                {
                    deck.Refresh();
                }
            }

            if (!PlayerPrefs.HasKey(Const.PREF_INS_VOCABULARY))
            {
                InstructionModal.Show(Const.PREF_INS_VOCABULARY, Const.INSTRUCTION_VOCABULARY);
            }
        }

        private static bool IsSecretUnlocked()
        {
            string typed = PlayerPrefs
                .GetString(Const.PREF_SECRET_TEXT)
                .Replace("\r", "")
                .Replace("\n", "")
                .Trim();

            // A text field can add an invisible character at the end.
            if (typed.Length == Secret.SECRET_TEXT.Length + 1)
            {
                typed = typed[..^1];
            }

            return typed == Secret.SECRET_TEXT;
        }
    }
}
