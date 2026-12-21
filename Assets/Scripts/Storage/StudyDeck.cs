using System;
using System.Linq;
using SaySuomi.Managers;
using SaySuomi.Utils;

namespace SaySuomi.Storage
{
    /// <summary>A saved deck of flashcards, with what is left to study today.</summary>
    public sealed class StudyDeck
    {
        // A card goes from new to learning, relearning and review.
        private const int StepsToLearn = (int)CARD_TYPE.REVIEW;

        private readonly FlashCard flashCard;

        private StudyDeck(FlashCard flashCard)
        {
            this.flashCard = flashCard;

            int newCards = CountCards(CARD_TYPE.NEW);
            int dueCards = flashCard.cards.Count(card =>
                card.cardType == (int)CARD_TYPE.REVIEW
                && DateTime.Parse(card.nextReviewDateStr) <= DateTime.Now
            );

            NewCards = Min(newCards, flashCard.newCount, flashCard.maxNewCard);
            DueCards = Min(dueCards, flashCard.reviewCount, flashCard.maxReviewCard);

            // These have no daily limit.
            LearningCards = CountCards(CARD_TYPE.LEARNING) + CountCards(CARD_TYPE.RELEARNING);

            ExtraCards = Math.Min(newCards - NewCards, Const.ADDITIONAL_NEW_CARD);
        }

        /// <summary>New cards left of today's share.</summary>
        public int NewCards { get; }

        public int LearningCards { get; }

        /// <summary>Cards to review today.</summary>
        public int DueCards { get; }

        /// <summary>How many new cards <see cref="QueueMore"/> adds to today's share.</summary>
        public int ExtraCards { get; }

        public bool HasCards => NewCards + LearningCards + DueCards > 0;

        /// <summary>
        /// How much of the deck is learned, from 0 to 1. Every step of a card counts, because in a
        /// large deck the fully learned cards alone would stay near 0 for days.
        /// </summary>
        public float Progress =>
            (float)flashCard.cards.Sum(card => card.cardType)
            / (flashCard.cards.Count * StepsToLearn);

        /// <param name="deckName">The name SaveData loads and saves the deck under.</param>
        public static StudyDeck Load(string deckName)
        {
            SaveData.UpdateFlashCard(deckName);
            FlashCard flashCard = SaveData.LoadFlashCard(deckName);

            // Also when the date cannot be read.
            if (
                !DateTime.TryParse(flashCard.todayDateStr, out DateTime lastDay)
                || lastDay.Date < DateTime.Now.Date
            )
            {
                flashCard.newCount = flashCard.maxNewCard;
                flashCard.reviewCount = flashCard.maxReviewCard;
                flashCard.todayDateStr = DateTime.Now.ToString("O");
            }

            SaveData.SaveIntoJson(flashCard, flashCard.fileName);

            return new StudyDeck(flashCard);
        }

        /// <summary>Queues today's cards for FlashcardSessionScreen.</summary>
        public void Queue()
        {
            CardQueueManager.GetQueueManager.MakeQueue(flashCard, NewCards, DueCards);
        }

        /// <summary>Queues today's cards and <see cref="ExtraCards"/> new ones.</summary>
        public void QueueMore()
        {
            CardQueueManager.GetQueueManager.MakeQueue(flashCard, NewCards + ExtraCards, DueCards);
        }

        private int CountCards(CARD_TYPE type)
        {
            return flashCard.cards.Count(card => card.cardType == (int)type);
        }

        private static int Min(int a, int b, int c)
        {
            return Math.Min(a, Math.Min(b, c));
        }
    }
}
