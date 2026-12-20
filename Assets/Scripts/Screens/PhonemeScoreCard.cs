using System;
using SaySuomi.Navigation;
using SaySuomi.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SaySuomi.Screens
{
    /// <summary>The learner's average score for one sound, as a card in ProgressScreen.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class PhonemeScoreCard : MonoBehaviour
    {
        [SerializeField]
        private TextMeshProUGUI phonemeText;

        [SerializeField]
        private TextMeshProUGUI triesText;

        [SerializeField]
        private TextMeshProUGUI scoreText;

        public void Show(PhonemeScore score, Action<string> onTapped)
        {
            string phoneme = score.phoneme == " " ? "Spacing" : score.phoneme;

            phonemeText.text = phoneme;
            triesText.text = "Time practice: " + score.no_tries;
            scoreText.text = TextUtils.WrapTextColor(
                (int)(score.average_score * 100) + "%",
                TextUtils.ScoreColor(score.average_score),
                isBold: false
            );

            ButtonWiring.Replace(GetComponent<Button>(), () => onTapped(phoneme));
        }
    }
}
