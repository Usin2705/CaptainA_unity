using System.Collections.Generic;
using SaySuomi.Managers;
using SaySuomi.Navigation;
using SaySuomi.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SaySuomi.Screens
{
    /// <summary>
    /// The part of <see cref="NumberGameScreen"/> that shows the number to read aloud, and then its
    /// score and the learner's recording.
    /// </summary>
    public sealed class NumberCard : MonoBehaviour
    {
        [SerializeField]
        private TextMeshProUGUI numberText;

        [Tooltip("Plays back the learner's recording.")]
        [SerializeField]
        private Button replayButton;

        [Tooltip("Only shown when a recording could not be scored.")]
        [SerializeField]
        private TextMeshProUGUI errorText;

        private AudioClip replayClip;

        /// <summary>The number to read aloud, which is also what the server scores.</summary>
        public string Number { get; private set; }

        public void Bind()
        {
            MissingReferences.Report(this);

            ButtonWiring.Replace(
                replayButton,
                () => AudioManager.GetManager().PlayAudioClip(replayClip)
            );
        }

        public void Show(string number)
        {
            Number = number;
            ClearAttempt();
        }

        /// <summary>Removes what the latest recording added, so that only the number is left.</summary>
        public void ClearAttempt()
        {
            numberText.text = Number;
            errorText.gameObject.SetActive(false);
            DropReplay();
        }

        /// <param name="scores">One for each digit.</param>
        public void ShowScore(List<float> scores)
        {
            string scoredText = TextUtils.FormatTextResult(Number, scores);

            // Empty when the server scored a number of another length, which is already logged. The
            // number then stays as it is, because the scores cannot be matched to the digits.
            if (scoredText != "")
            {
                numberText.text = scoredText;
            }
        }

        public void ShowError(string message)
        {
            errorText.text = message;
            errorText.gameObject.SetActive(true);
        }

        /// <param name="clip">Null if the recording could not be loaded.</param>
        public void ShowReplay(AudioClip clip)
        {
            replayClip = clip;
            replayButton.gameObject.SetActive(clip != null);
        }

        public void DropReplay()
        {
            Destroy(replayClip);
            ShowReplay(null);
        }
    }
}
