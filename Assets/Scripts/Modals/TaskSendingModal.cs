using System.Linq;
using SaySuomi.Managers;
using SaySuomi.Navigation;
using SaySuomi.Networking;
using SaySuomi.Screens;
using SaySuomi.UserBehaviour;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SaySuomi.Modals
{
    /// <summary>
    /// Shown while a recorded task is sent and scored. It asks the learner to rate themselves, and
    /// then leads to the results.
    ///
    /// Call <see cref="ShowSending"/> when the request starts, then <see cref="ShowScored"/> or
    /// <see cref="ShowFailed"/> once the server has answered.
    /// </summary>
    public sealed class TaskSendingModal : LoadingModal
    {
        [SerializeField]
        private TextMeshProUGUI titleText;

        [Tooltip("Shown only after a failed send.")]
        [SerializeField]
        private TextMeshProUGUI errorText;

        [SerializeField]
        private FeedbackQuestion selfRatingQuestion;

        [Tooltip("Shown once the server has scored the recording.")]
        [SerializeField]
        private Button resultsButton;

        private LocalizedTextHelper titleHelper;

        private LocalizedTextHelper errorHelper;

        // Kept for every recording, because it remembers what the server already has.
        private FeedbackAutoSend selfRatingSender;

        private int taskId;

        protected override void Bind()
        {
            titleHelper = new LocalizedTextHelper(titleText);
            errorHelper = new LocalizedTextHelper(errorText);

            ButtonWiring.Replace(resultsButton, OpenResults);

            OnDiscard = selfRatingQuestion.Clear;
            selfRatingQuestion.Changed += UpdateResultsButton;
            UpdateResultsButton();

            PanelEventWatcher.Attach(gameObject, () => new LoadingModalToggled(taskId));

            // Sends each rating when it is tapped, so it counts even if the learner never opens
            // the results. Runs on NetworkManager, because closing this modal would stop it.
            selfRatingSender = new FeedbackAutoSend(NetworkManager.GetManager(), "self_assessment");
            selfRatingSender.Attach(
                selfRatingQuestion.Ratings,
                () => selfRatingQuestion.Comment.text
            );
            selfRatingSender.AttachComment(selfRatingQuestion.Comment, selfRatingQuestion.Ratings);
        }

        private void OnDestroy()
        {
            titleHelper?.ClearText();
            errorHelper?.ClearText();
        }

        /// <summary>
        /// Opens the modal, which then stays open until the server answers.
        /// </summary>
        /// <param name="serverTaskId">The server's task ID, which starts at 1.</param>
        public void ShowSending(int serverTaskId)
        {
            // Before opening, because that is when the event reads it.
            taskId = serverTaskId;

            Dismissible = false;
            Navigator.GetManager().Open(this);

            titleHelper.SetText(ServerNotices.Loading());
            ShowIcon(true);
            errorText.gameObject.SetActive(false);
            resultsButton.gameObject.SetActive(false);
            selfRatingQuestion.Clear();
        }

        /// <summary>
        /// Offers the results. They are the only way on, because closing the modal here would lose
        /// a score that the learner could only get back by recording the task again.
        /// </summary>
        public void ShowScored()
        {
            titleHelper.SetText(ServerNotices.LoadingCompleted());
            ShowIcon(false);
            resultsButton.gameObject.SetActive(true);
        }

        /// <summary>
        /// Shows what went wrong, and lets the learner go back to the task by tapping outside the
        /// modal or with the phone's back.
        /// </summary>
        public void ShowFailed(ServerError error)
        {
            Dismissible = true;

            titleHelper.SetText(ServerNotices.LoadingFailed());
            ShowIcon(false);
            errorText.gameObject.SetActive(true);
            ServerNotices.Show(errorHelper, error);
        }

        // The rating is optional here, so only a comment without one holds the learner back.
        private void UpdateResultsButton()
        {
            resultsButton.interactable = !selfRatingQuestion.HasUnratedComment;
        }

        private void OpenResults()
        {
            // Read first, because going back clears the question.
            Toggle rating = selfRatingQuestion.Ratings.ActiveToggles().FirstOrDefault();
            string comment = selfRatingQuestion.Comment.text;

            Navigator navigator = Navigator.GetManager();
            Dismissible = true;
            navigator.Back();
            navigator.Push<ASAResultsScreen>();

            // Skipped by the sender if the server already has exactly this answer.
            if (rating != null)
            {
                selfRatingSender.Send(rating.GetComponent<OptionValue>().value, comment);
            }
        }
    }
}
