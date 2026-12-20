using SaySuomi.Diagnostics;
using SaySuomi.Modals;
using SaySuomi.Navigation;
using SaySuomi.Storage;
using SaySuomi.UserBehaviour;
using SaySuomi.Utils;
using UnityEngine;
using UnityEngine.UI;

namespace SaySuomi.Screens
{
    /// <summary>
    /// The list of speaking tasks, which is the root of the Advanced tab.
    ///
    /// The tasks need an account on the server, so <see cref="ASAOnboarding"/> covers the list with
    /// the consent and background forms until both are done. After that, the list also asks for
    /// feedback about the app at regular intervals.
    /// </summary>
    public class ASATaskListScreen : AppScreen
    {
        [Header("Task List")]
        [Tooltip("In task order: each opens the matching entry in ASATaskScreen's Tasks.")]
        [SerializeField]
        private Button[] taskButtons;

        [Header("Feedback Modal")]
        [SerializeField]
        private FeedbackModal feedbackModal;

        [Header("Onboarding")]
        [Tooltip("The consent and background forms, owed before the tasks can be used.")]
        [SerializeField]
        private ASAOnboarding onboarding;

        public override bool IsTabRoot => true;

        protected override void Bind()
        {
            // A first-time learner has no account until the form is sent, and the task list is
            // already open under it then, so OnEnable does not run again.
            onboarding.Bind(StartTracking);

            BindTaskButtons();

            // Runs after sending and after declining, so that declining also waits a full interval
            // before the learner is asked again.
            feedbackModal.OnDiscard += ASAUser.MarkOverallFeedbackAsked;

            ScrollDepthReporter.Attach(
                GetComponent<ScrollRect>(),
                depth => UserEvents.Track(new TaskSelectionPanelScrolled(depth))
            );
        }

        private void OnEnable()
        {
            // Feedback is only asked of learners who can use the tasks.
            if (!onboarding.ShowIfNeeded())
            {
                StartTracking();
                AskForFeedbackIfDue();
            }

            // Last, so it opens above the forms and is read before them.
            if (!PlayerPrefs.HasKey(Const.PREF_INS_ADVANCE))
            {
                InstructionModal.Show(Const.PREF_INS_ADVANCE, Const.INSTRUCTION_ADVANCE);
            }
        }

        // Also runs while a task or results cover the task list, which then counts as closed.
        private void OnDisable()
        {
            UserEvents.PanelClosed<TaskSelectionPanelToggled>();
        }

        // Selecting the Advanced tab closes an open form without leaving the task list, so
        // the missing form opens again here.
        public override void OnReselected()
        {
            onboarding.ShowIfNeeded();
        }

        private static void StartTracking()
        {
            ASASession.Start();
            UserEvents.PanelOpened(new TaskSelectionPanelToggled());
        }

        private static void OpenTask(int taskIndex)
        {
            // Null when onboarding is not complete, and the task list shows the forms instead.
            ASATaskScreen taskScreen = Navigator.GetManager().Push<ASATaskScreen>();
            if (taskScreen != null)
            {
                taskScreen.DisplayTask(taskIndex);
            }
        }

        private void BindTaskButtons()
        {
            for (int i = 0; i < taskButtons.Length; i++)
            {
                // A copy, because every handler would otherwise share the final value of i.
                int taskIndex = i;
                ButtonWiring.Replace(taskButtons[i], () => OpenTask(taskIndex));
            }
        }

        private void AskForFeedbackIfDue()
        {
            Log.Info(nameof(ASATaskListScreen), "Tasks sent: " + ASAUser.TasksSent);

            if (ASAUser.IsOverallFeedbackDue)
            {
                feedbackModal.Show("overall_experience");
            }
        }
    }
}
