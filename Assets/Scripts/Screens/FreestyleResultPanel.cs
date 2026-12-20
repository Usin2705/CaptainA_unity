using System;
using SaySuomi.Managers;
using SaySuomi.Modals;
using SaySuomi.Navigation;
using SaySuomi.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SaySuomi.Screens
{
    /// <summary>
    /// The part of <see cref="FreestyleScreen"/> that shows the sentence to read aloud, and then its
    /// score and the learner's recording.
    /// </summary>
    public sealed class FreestyleResultPanel : MonoBehaviour
    {
        [SerializeField]
        private TextMeshProUGUI sentenceText;

        [Tooltip("Returns to the text input. Hidden while waiting for a score.")]
        [SerializeField]
        private Button againButton;

        [Tooltip("Plays the sample audio. Only shown for a sentence that has one.")]
        [SerializeField]
        private Button sampleButton;

        [Tooltip("Plays back the learner's recording.")]
        [SerializeField]
        private Button replayButton;

        [Tooltip("Opens the score details. Shown once the sentence has a score.")]
        [SerializeField]
        private Button detailsButton;

        [Tooltip("On the details button. Shown when the server has a remark about the sentence.")]
        [SerializeField]
        private GameObject warning;

        [Tooltip("Only shown when a recording could not be scored.")]
        [SerializeField]
        private TextMeshProUGUI errorText;

        [Tooltip("Only shown for a word that has one.")]
        [SerializeField]
        private Image illustration;

        private AudioClip sampleClip;
        private AudioClip replayClip;
        private ASRResult result;

        /// <summary>The sentence to read aloud, which is also what the server scores.</summary>
        public string Sentence { get; private set; }

        public void Bind(Action onAgain)
        {
            MissingReferences.Report(this);

            ButtonWiring.Replace(againButton, () => onAgain());
            ButtonWiring.Replace(
                sampleButton,
                () => AudioManager.GetManager().PlayAudioClip(sampleClip)
            );
            ButtonWiring.Replace(
                replayButton,
                () => AudioManager.GetManager().PlayAudioClip(replayClip)
            );
            ButtonWiring.Replace(
                detailsButton,
                () =>
                    Navigator
                        .GetManager()
                        .Open<ScoreDetailModal>()
                        .Show(Sentence, result, sampleClip, replayClip)
            );
        }

        /// <summary>Shows a new sentence, along with the sample and illustration it may have.</summary>
        public void Show(string sentence)
        {
            Sentence = sentence;
            ClearAttempt();

            sampleClip = WordMedia.FindSample(sentence);
            sampleButton.gameObject.SetActive(sampleClip != null);

            Sprite sprite = WordMedia.FindIllustration(sentence);
            illustration.sprite = sprite;
            illustration.gameObject.SetActive(sprite != null);

            gameObject.SetActive(true);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        /// <summary>For a new recording, until <see cref="EndWaiting"/>.</summary>
        public void ShowWaiting()
        {
            ClearAttempt();
            againButton.gameObject.SetActive(false);
        }

        /// <summary>For when the server has answered, with or without a score.</summary>
        public void EndWaiting()
        {
            againButton.gameObject.SetActive(true);
        }

        public void ShowScore(ASRResult newResult)
        {
            string scoredText = TextUtils.FormatTextResult(Sentence, newResult.score);

            // Empty when the server scored a text of another length, which is already logged. The
            // sentence then stays as it is, because the scores cannot be matched to the letters.
            if (scoredText == "")
            {
                return;
            }

            result = newResult;
            sentenceText.text = scoredText;
            sentenceText.fontStyle = FontStyles.Bold;
            warning.SetActive(result.warning.Count != 0);
            detailsButton.gameObject.SetActive(true);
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

        // Dropped as well as hidden, because the score details offer it too.
        public void DropReplay()
        {
            Destroy(replayClip);
            ShowReplay(null);
        }

        private void ClearAttempt()
        {
            result = null;
            sentenceText.text = Sentence;
            sentenceText.fontStyle = FontStyles.Normal;
            detailsButton.gameObject.SetActive(false);
            errorText.gameObject.SetActive(false);
            DropReplay();
        }
    }
}
