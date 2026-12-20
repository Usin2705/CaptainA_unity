using System;
using SaySuomi.CoreTypes;
using SaySuomi.Navigation;
using SaySuomi.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SaySuomi.Modals
{
    /// <summary>One sound that the learner can improve, as a card in ScoreDetailModal.</summary>
    public sealed class PhonemeCard : MonoBehaviour
    {
        [SerializeField]
        private TextMeshProUGUI correctText;

        [SerializeField]
        private TextMeshProUGUI attemptText;

        [SerializeField]
        private TextMeshProUGUI explanationText;

        [Tooltip("Opens the mouth pictures. Hidden for a letter that the app does not explain.")]
        [SerializeField]
        private Button explainButton;

        /// <param name="letter">The letter in the text that the learner read.</param>
        /// <param name="attempt">What the learner said instead, with its colour.</param>
        public void Show(string letter, string attempt, Action onExplain)
        {
            SOPhonemeHelper helper = SOPhonemeHelper.Find(letter);

            correctText.text = TextUtils.FormatPhoneme(letter, Const.GOOD_COLOR);
            attemptText.text = attempt;
            explanationText.text = helper != null ? helper.instruction : "";

            explainButton.gameObject.SetActive(helper != null);
            ButtonWiring.Replace(explainButton, () => onExplain());
        }
    }
}
