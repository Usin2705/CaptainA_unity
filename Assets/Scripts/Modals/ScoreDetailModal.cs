using System.Collections.Generic;
using SaySuomi.CoreTypes;
using SaySuomi.Managers;
using SaySuomi.Navigation;
using SaySuomi.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SaySuomi.Modals
{
    /// <summary>Shows the score of a recording, and how to improve each sound that went wrong.</summary>
    public sealed class ScoreDetailModal : ModalScreen
    {
        // The modal grows with its content until the list is this high, and then the list scrolls.
        private const float MaxListHeight = 1020f;

        [SerializeField]
        private Button backButton;

        [Tooltip("Holds everything below the back button.")]
        [SerializeField]
        private ScrollRect list;

        [Tooltip("On the list. Its preferred height is set from code.")]
        [SerializeField]
        private LayoutElement listLayout;

        [SerializeField]
        private TextMeshProUGUI resultText;

        [Tooltip("Plays the sample audio.")]
        [SerializeField]
        private Button sampleButton;

        [Tooltip("Plays back the learner's recording.")]
        [SerializeField]
        private Button replayButton;

        [Tooltip("Holds the warning text. Hidden when the server has no remarks.")]
        [SerializeField]
        private GameObject warning;

        [SerializeField]
        private TextMeshProUGUI warningText;

        [Header("Sounds")]
        [SerializeField]
        private PhonemeCard cardPrefab;

        [Tooltip("The cards are added to this.")]
        [SerializeField]
        private Transform cardParent;

        private readonly List<PhonemeCard> cards = new();

        private AudioClip sampleClip;
        private AudioClip replayClip;

        protected override void Bind()
        {
            MissingReferences.Report(cardPrefab);

            ButtonWiring.Replace(backButton, () => Navigator.GetManager().Back());
            ButtonWiring.Replace(
                sampleButton,
                () => AudioManager.GetManager().PlayAudioClip(sampleClip)
            );
            ButtonWiring.Replace(
                replayButton,
                () => AudioManager.GetManager().PlayAudioClip(replayClip)
            );
        }

        private void OnDisable()
        {
            foreach (PhonemeCard card in cards)
            {
                Destroy(card.gameObject);
            }

            cards.Clear();
        }

        /// <param name="result">
        /// The score of this transcript. Passed in, because NetworkManager only keeps the latest one.
        /// </param>
        /// <param name="sample">Null if there is no sample audio.</param>
        /// <param name="replay">Null if the recording could not be loaded.</param>
        public void Show(string transcript, ASRResult result, AudioClip sample, AudioClip replay)
        {
            resultText.text = TextUtils.FormatTextResult(transcript, result.score);

            sampleClip = sample;
            sampleButton.gameObject.SetActive(sample != null);
            replayClip = replay;
            replayButton.gameObject.SetActive(replay != null);

            warningText.text = TextUtils.GetWarning(result.warning);
            warning.SetActive(result.warning.Count > 0);

            AddCards(transcript, result);
            FitList();
        }

        // Only for sounds that can be better, to save space.
        private void AddCards(string transcript, ASRResult result)
        {
            // Already logged. The scores cannot be matched to the letters then.
            if (result.score.Count != transcript.Length)
            {
                return;
            }

            for (int i = 0; i < result.score.Count; i++)
            {
                if (result.score[i] >= Const.AVG_SCORE || transcript[i] == ' ')
                {
                    continue;
                }

                string letter = transcript[i].ToString();
                PhonemeCard card = Instantiate(cardPrefab, cardParent, false);
                card.Show(
                    letter,
                    DescribeAttempt(i, transcript, result),
                    onExplain: () => Navigator.GetManager().Open<PhonemeModal>().Show(letter)
                );
                cards.Add(card);
            }
        }

        private void FitList()
        {
            // The card first, because the texts in the list only wrap once they have their width.
            LayoutRebuilder.ForceRebuildLayoutImmediate(Rect);
            LayoutRebuilder.ForceRebuildLayoutImmediate(list.content);

            listLayout.preferredHeight = Mathf.Min(list.content.rect.height, MaxListHeight);
        }

        // Such as "ä /æ/ Flawed", or only "Flawed" when it is not known which sound was said.
        private static string DescribeAttempt(int index, string transcript, ASRResult result)
        {
            string color = TextUtils.ScoreColor(result.score[index]);
            string rating =
                result.score[index] < Const.BAD_SCORE ? Const.BAD_STRING : Const.AVG_STRING;
            string description = TextUtils.WrapTextColor(rating, color, isBold: false);

            // With an insertion or a deletion, the positions in the two texts no longer match.
            if (transcript.Length != result.prediction.Length)
            {
                return description;
            }

            OPS replacement = result.levenshtein.Find(ops =>
                ops.tran_index == index && ops.ops == "replace"
            );
            if (replacement == null)
            {
                return description;
            }

            string said = result.prediction[replacement.pred_index].ToString();
            return TextUtils.FormatPhoneme(said, color) + " " + description;
        }
    }
}
