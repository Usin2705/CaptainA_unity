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

        [Tooltip("Its right anchor and colour are set from code. Hidden for an untried sound.")]
        [SerializeField]
        private Image scoreFill;

        public void Show(PhonemeScore score, Action<string> onTapped)
        {
            string phoneme = score.phoneme == " " ? "Spacing" : score.phoneme;

            phonemeText.text = phoneme;
            ShowScore(score.no_tries, score.average_score);

            ButtonWiring.Replace(GetComponent<Button>(), () => onTapped(phoneme));
        }

        private void ShowScore(int tries, float average)
        {
            // Saved with a perfect average, which the learner has not earned yet.
            bool isTried = tries > 0;
            scoreFill.gameObject.SetActive(isTried);
            if (!isTried)
            {
                triesText.text = "Not tried yet";
                scoreText.text = "";
                return;
            }

            triesText.text = tries == 1 ? "1 try" : $"{tries} tries";
            scoreText.text = (int)(average * 100) + "%";

            scoreFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(average), 1);
            if (ColorUtility.TryParseHtmlString(TextUtils.ScoreColor(average), out Color color))
            {
                scoreFill.color = color;
            }
        }
    }
}
