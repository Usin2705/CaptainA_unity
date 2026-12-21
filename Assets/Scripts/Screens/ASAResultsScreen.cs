using System;
using SaySuomi.Managers;
using SaySuomi.Modals;
using SaySuomi.Navigation;
using SaySuomi.Networking;
using SaySuomi.UserBehaviour;
using SaySuomi.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace SaySuomi.Screens
{
    /// <summary>
    /// The scores of the latest recording, from <see cref="NetworkManager.Assessment"/>.
    ///
    /// Everything that comes once per score, such as <see cref="ScoreInfoKeys"/>, is in the order of
    /// <see cref="ScoreDimension"/>.
    /// </summary>
    public class ASAResultsScreen : AppScreen
    {
        private const string InfoSeenKey = "InfoPopupSeen";

        // The lowest score is only pointed out when it is below this, which is B1.
        private const float HighlightBelow = 3f;

        // Keys in the table below.
        private const long OffTopicKey = 4093949075456;
        private const long PartialKey = 4361424035840;

        // The localization table with this screen's text.
        private static readonly Guid Table = new("db69d3d55aef5df5fa3b2c531d1f5502");

        private static readonly (long Title, long Text)[] ScoreInfoKeys =
        {
            (669878673408, 6343601774592),
            (2876388761600, 6757755740160),
            (2907997036544, 6846674984960),
            (2925197877248, 6874936205312),
            (2951772987392, 6939780145152),
        };

        // The states in the titles' animator controllers, one of which is misspelled.
        private static readonly string[] TitleAnimations =
        {
            "Proficiency Title Animation",
            "Pronounciation Title Animation",
            "Range Title Animation",
            "Accuracy Title Animation",
            "Fluency Title Animation",
        };

        [SerializeField]
        private Button backButton;

        [Header("Results: Scores")]
        [SerializeField]
        private FeedbackRow proficiencyScore;

        [SerializeField]
        private FeedbackRow pronunciationScore;

        [SerializeField]
        private FeedbackRow rangeScore;

        [SerializeField]
        private FeedbackRow accuracyScore;

        [SerializeField]
        private FeedbackRow fluencyScore;

        [Tooltip("In order: proficiency, pronunciation, range, accuracy, fluency.")]
        [SerializeField]
        private Button[] scoreInfoButtons;

        [Header("Results: Score Titles")]
        [SerializeField]
        private GameObject proficiencyTitleGO;

        [SerializeField]
        private GameObject pronunciationTitleGO;

        [SerializeField]
        private GameObject rangeTitleGO;

        [SerializeField]
        private GameObject accuracyTitleGO;

        [SerializeField]
        private GameObject fluencyTitleGO;

        [Header("Results: Notices")]
        [Tooltip("Shown above the scores when the answer did not fully match the task.")]
        [SerializeField]
        private GameObject relevanceWarningGO;

        [SerializeField]
        private TextMeshProUGUI relevanceWarningText;

        [Tooltip("Hidden while the relevance warning is showing.")]
        [SerializeField]
        private GameObject infoTextGO;

        // The Viewport above this has an invisible Image with Raycast Target on and Cull Transparent
        // Mesh off. Both are needed: nothing else there receives a drag, so without them the learner
        // could not scroll.
        [Header("Results: Transcript")]
        [Tooltip(
            "What the server heard, so the learner can tell a low score from a misheard word."
        )]
        [SerializeField]
        private TextMeshProUGUI transcriptText;

        [Header("Results: Buttons")]
        [SerializeField]
        private Button infoButton;

        [SerializeField]
        private Button newTaskButton;

        [SerializeField]
        private Button feedbackButton;

        [Header("Score Info Modal")]
        [FormerlySerializedAs("popupPanelGO")]
        [SerializeField]
        private GameObject scoreInfoModalGO;

        [FormerlySerializedAs("popupBackButton")]
        [SerializeField]
        private Button scoreInfoBackButton;

        [FormerlySerializedAs("titleTextGO")]
        [SerializeField]
        private TextMeshProUGUI scoreInfoTitleText;

        [FormerlySerializedAs("popupTextGO")]
        [SerializeField]
        private TextMeshProUGUI scoreInfoText;

        [Header("Info Modal")]
        [FormerlySerializedAs("infoPopupGO")]
        [SerializeField]
        private GameObject infoModalGO;

        [SerializeField]
        private Button infoBackButton;

        [Header("Feedback Modal")]
        [FormerlySerializedAs("feedbackPopUpGO")]
        [SerializeField]
        private GameObject feedbackModalGO;

        [SerializeField]
        private Button feedbackBackButton;

        [SerializeField]
        private Button feedbackSendButton;

        [SerializeField]
        private FeedbackQuestion accuracyQuestion;

        [SerializeField]
        private FeedbackQuestion understandingQuestion;

        private ModalScreen scoreInfoModal;
        private ModalScreen infoModal;
        private ModalScreen feedbackModal;

        private LocalizedTextHelper relevanceWarningLabel;
        private LocalizedTextHelper scoreInfoTitleLabel;
        private LocalizedTextHelper scoreInfoLabel;

        // Kept for every result, because they remember what the server already has.
        private FeedbackAutoSend accuracySender;
        private FeedbackAutoSend understandingSender;

        private Animator[] titleAnimators;

        // The score that the score info modal explains.
        private ScoreDimension openDimension;

        public override AppScreen RedirectTarget => ASAOnboarding.TaskListUntilComplete;

        private static NetworkManager Network => NetworkManager.GetManager();

        private static int ResultTaskId => Network.Assessment.task_id;

        protected override void Bind()
        {
            relevanceWarningLabel = new LocalizedTextHelper(relevanceWarningText);
            titleAnimators = new[]
            {
                proficiencyTitleGO.GetComponent<Animator>(),
                pronunciationTitleGO.GetComponent<Animator>(),
                rangeTitleGO.GetComponent<Animator>(),
                accuracyTitleGO.GetComponent<Animator>(),
                fluencyTitleGO.GetComponent<Animator>(),
            };

            ButtonWiring.Replace(backButton, () => Navigator.GetManager().Back());
            ButtonWiring.Replace(newTaskButton, ShowTaskList);

            BindScoreInfoModal();
            BindInfoModal();
            BindFeedbackModal();

            ScrollDepthReporter.Attach(
                GetComponentInChildren<ScrollRect>(true),
                depth => UserEvents.Track(new FeedbackPanelScrolled(depth, ResultTaskId))
            );
        }

        private void OnEnable()
        {
            AssessmentResult result = Network.Assessment;

            // First, so the results open before the info modal that can appear on top of them.
            UserEvents.PanelOpened(new FeedbackPanelToggled(result.task_id, result.assessment_id));

            // A tap on the dim can keep a comment, which belongs to the result it was typed for.
            ResetFeedbackForm();

            ShowRelevance(result);
            ShowScores(result);
            HighlightLowestScore(result.scores);
            transcriptText.text = result.transcript ?? "";

            ShowInfoOnFirstVisit();
        }

        private void OnDisable()
        {
            UserEvents.PanelClosed<FeedbackPanelToggled>();

            relevanceWarningLabel?.ClearText();
            scoreInfoTitleLabel?.ClearText();
            scoreInfoLabel?.ClearText();
        }

        /// <summary>Back leaves the results for the task list, the same as New Task.</summary>
        public override bool HandleBack()
        {
            ShowTaskList();
            return true;
        }

        private static void ShowTaskList()
        {
            Navigator.GetManager().PopTo<ASATaskListScreen>();
        }

        private static LocalizedString Entry(long key)
        {
            return new LocalizedString(Table, key);
        }

        // Sends each rating when it is tapped, so it counts even if the learner never presses Send.
        // Runs on NetworkManager, because leaving this screen would stop it.
        private static FeedbackAutoSend AutoSend(FeedbackQuestion question, string feedbackType)
        {
            var sender = new FeedbackAutoSend(Network, feedbackType);
            sender.Attach(question.Ratings, () => question.Comment.text);
            sender.AttachComment(question.Comment, question.Ratings);
            return sender;
        }

        private void BindScoreInfoModal()
        {
            scoreInfoModal = ModalScreen.Attach(scoreInfoModalGO);
            scoreInfoTitleLabel = new LocalizedTextHelper(scoreInfoTitleText);
            scoreInfoLabel = new LocalizedTextHelper(scoreInfoText);

            for (int i = 0; i < scoreInfoButtons.Length; i++)
            {
                var dimension = (ScoreDimension)i;
                ButtonWiring.Replace(scoreInfoButtons[i], () => OpenScoreInfo(dimension));
            }

            ButtonWiring.Replace(scoreInfoBackButton, () => Navigator.GetManager().Back());

            PanelEventWatcher.Attach(
                scoreInfoModalGO,
                () => new DimensionModalToggled(ResultTaskId, openDimension)
            );
        }

        private void BindInfoModal()
        {
            infoModal = ModalScreen.Attach(infoModalGO);

            ButtonWiring.Replace(infoButton, () => Navigator.GetManager().Open(infoModal));
            ButtonWiring.Replace(infoBackButton, () => Navigator.GetManager().Back());

            PanelEventWatcher.Attach(infoModalGO, () => new InfoModalToggled(ResultTaskId));
        }

        private void BindFeedbackModal()
        {
            feedbackModal = ModalScreen.Attach(feedbackModalGO);
            feedbackModal.OnDiscard = ResetFeedbackForm;

            ButtonWiring.Replace(feedbackButton, () => Navigator.GetManager().Open(feedbackModal));
            ButtonWiring.Replace(feedbackBackButton, () => Navigator.GetManager().Back());
            ButtonWiring.Replace(feedbackSendButton, SendFeedback);

            accuracyQuestion.Changed += UpdateSendButton;
            understandingQuestion.Changed += UpdateSendButton;
            UpdateSendButton();

            accuracySender = AutoSend(accuracyQuestion, "result_accuracy");
            understandingSender = AutoSend(understandingQuestion, "result_understanding");
        }

        // Off topic, the scores are all 0, so the warning stops them being read as a real A1. Partly
        // on topic, they are real, and the warning only says why they may be low.
        private void ShowRelevance(AssessmentResult result)
        {
            bool hasWarning = result.IsOffTopic || result.IsPartial;
            if (hasWarning)
            {
                relevanceWarningLabel.SetText(Entry(result.IsOffTopic ? OffTopicKey : PartialKey));
            }

            // They share one place, and what the scores mean matters more than how to read them.
            relevanceWarningGO.SetActive(hasWarning);
            infoTextGO.SetActive(!hasWarning);
        }

        // The levels come from the server, because it can change where one ends and the next begins.
        // They are missing on older servers, and the row then works the level out from the score.
        private void ShowScores(AssessmentResult result)
        {
            AssessmentScores scores = result.scores;
            DimensionLabels labels = result.dimension_labels;

            proficiencyScore.SetValue(scores.proficiency, 1, result.cefr_label_fine);
            pronunciationScore.SetValue(scores.pronunciation, 2, labels?.pronunciation?.label_fine);
            rangeScore.SetValue(scores.range, 3, labels?.range?.label_fine);
            accuracyScore.SetValue(scores.accuracy, 4, labels?.accuracy?.label_fine);
            fluencyScore.SetValue(scores.fluency, 5, labels?.fluency?.label_fine);
        }

        // Animates the title of the lowest score, unless every score is high enough.
        private void HighlightLowestScore(AssessmentScores scores)
        {
            foreach (Animator animator in titleAnimators)
            {
                // The last animation may have stopped halfway.
                animator.enabled = false;
                animator.transform.localScale = Vector3.one;
            }

            float[] values =
            {
                scores.proficiency,
                scores.pronunciation,
                scores.range,
                scores.accuracy,
                scores.fluency,
            };
            float lowest = Mathf.Min(values);

            if (lowest < HighlightBelow)
            {
                int index = Array.IndexOf(values, lowest);
                titleAnimators[index].enabled = true;
                titleAnimators[index].Play(TitleAnimations[index]);
            }
        }

        private void ShowInfoOnFirstVisit()
        {
            if (PlayerPrefs.GetInt(InfoSeenKey) == 0)
            {
                Navigator.GetManager().Open(infoModal);
                PlayerPrefs.SetInt(InfoSeenKey, 1);
                PlayerPrefs.Save();
            }
        }

        private void OpenScoreInfo(ScoreDimension dimension)
        {
            // Before opening, because that is when the event reads it.
            openDimension = dimension;

            (long title, long text) = ScoreInfoKeys[(int)dimension];
            scoreInfoTitleLabel.SetText(Entry(title));
            scoreInfoLabel.SetText(Entry(text));

            Navigator.GetManager().Open(scoreInfoModal);
        }

        // One rating is enough, but a comment needs the rating of its own question.
        private void UpdateSendButton()
        {
            feedbackSendButton.interactable =
                (accuracyQuestion.HasRating || understandingQuestion.HasRating)
                && !accuracyQuestion.HasUnratedComment
                && !understandingQuestion.HasUnratedComment;
        }

        // The senders skip a question without a rating, and an answer the server already has.
        private void SendFeedback()
        {
            accuracySender.Send(accuracyQuestion.SelectedRating, accuracyQuestion.Comment.text);
            understandingSender.Send(
                understandingQuestion.SelectedRating,
                understandingQuestion.Comment.text
            );

            // OnDiscard resets the form.
            Navigator.GetManager().Back();
        }

        private void ResetFeedbackForm()
        {
            accuracyQuestion.Clear();
            understandingQuestion.Clear();
        }
    }
}
