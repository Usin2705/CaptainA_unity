using System;
using SaySuomi.Navigation;
using SaySuomi.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SaySuomi.Screens
{
    /// <summary>
    /// One answer to how well the learner remembered a flashcard. It also shows when the card would
    /// come back.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class GradeButton : MonoBehaviour
    {
        private const float HoursPerDay = 24f;
        private const float MinutesPerDay = 24f * 60f;

        // About 70 minutes, in days. Shorter intervals show in minutes.
        private const float ShortestInHours = 0.05f;

        [Tooltip("0 is Again, 3 is Hard, 4 is Good and 5 is Easy. The same as CARD_ in Const.")]
        [SerializeField]
        private int quality;

        [Tooltip("Shows how long until the card comes back.")]
        [SerializeField]
        private TextMeshProUGUI intervalText;

        // Kept from showing to grading, because it is partly random and the learner must get the
        // interval that the button showed.
        private float interval;
        private float easeFactor;

        public void Bind(Action<GradeButton> onTapped)
        {
            MissingReferences.Report(this);
            ButtonWiring.Replace(GetComponent<Button>(), () => onTapped(this));
        }

        /// <summary>Calculates and shows when the card would come back.</summary>
        public void ShowInterval(CardManagerSM2 cardManager, Card card)
        {
            (interval, easeFactor) = cardManager.GetCarNewIntervalEase(card, quality);
            intervalText.text = FormatInterval(interval);
        }

        /// <summary>Saves this grade, with the interval that was shown.</summary>
        public void Grade(CardManagerSM2 cardManager, Card card)
        {
            cardManager.UpdateCardToJson(card, quality, interval, easeFactor);
        }

        private static string FormatInterval(float days)
        {
            if (days >= 1f)
            {
                return days.ToString("0") + " d";
            }

            return days >= ShortestInHours
                ? (days * HoursPerDay).ToString("0") + " h"
                : (days * MinutesPerDay).ToString("0") + " m";
        }
    }
}
