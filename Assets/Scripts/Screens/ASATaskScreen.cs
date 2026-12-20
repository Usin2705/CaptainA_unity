using SaySuomi.Managers;
using SaySuomi.Modals;
using SaySuomi.Navigation;
using SaySuomi.UserBehaviour;
using SaySuomi.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

namespace SaySuomi.Screens
{
    /// <summary>
    /// One ASA speaking task: its prompt, and the controls to record an answer, listen to it and
    /// send it. <see cref="ASATaskSendingModal"/> takes over once the answer is sent.
    ///
    /// The recording lasts until the learner leaves the screen, whether or not it was sent.
    /// </summary>
    public class ASATaskScreen : AppScreen
    {
        [Header("Task")]
        // In the Inspector because it holds sprites, and assets cannot be found by path.
        [Tooltip("In task order. An entry's position plus one is the task ID sent to the server.")]
        [SerializeField]
        private TaskAttributes[] tasks;

        [SerializeField]
        private TextMeshProUGUI taskText;

        [SerializeField]
        private Image taskImage;

        [Tooltip("The task text scrolls in here when it is too long to fit.")]
        [SerializeField]
        private ScrollRect taskTextScroll;

        [Tooltip("Top of the scroll view when the task has no picture.")]
        [SerializeField]
        private float taskTextTopWithoutImage = 650f;

        [Tooltip("Also the template for the back button on screens that have none of their own.")]
        [SerializeField]
        private Button taskBackButton;

        [Header("Recording")]
        [SerializeField]
        private Recorder recorder;

        [Header("Replay and Send")]
        [SerializeField]
        private Button replayButton;

        [Tooltip("Shown while the recording replays, and stops the replay.")]
        [SerializeField]
        private Button stopReplayButton;

        [SerializeField]
        private Button sendButton;

        private ASATaskSendingModal sendingModal;

        private RecordingControl recording;

        private LocalizedTextHelper taskTextHelper;

        // The scene's own top for the scroll view, which leaves room for the picture.
        private float taskTextTopWithImage;

        private int taskIndex;

        private AudioClip replayClip;

        private bool isReplaying;

        // What is left of the replay, in seconds.
        private float replayTimeLeft;

        /// <summary>
        /// The server's ID for this task. Its IDs start at 1, but the index starts at 0. Never send
        /// the index, because the server then scores the answer against the previous task, and that
        /// score looks believable.
        /// </summary>
        public int CurrentServerTaskId => taskIndex + 1;

        public override AppScreen RedirectTarget => ASAOnboarding.TaskListUntilComplete;

        /// <summary>The button ScreenBackButton copies, so all back buttons look the same.</summary>
        internal GameObject BackButtonTemplate => taskBackButton.gameObject;

        private TaskAttributes CurrentTask => tasks[taskIndex];

        private RectTransform TaskTextArea => (RectTransform)taskTextScroll.transform;

        protected override void Bind()
        {
            Navigator navigator = Navigator.GetManager();

            sendingModal = navigator.Get<ASATaskSendingModal>();
            taskTextHelper = new LocalizedTextHelper(taskText);
            taskTextTopWithImage = -TaskTextArea.offsetMax.y;

            recording = new RecordingControl(
                recorder,
                onRecorded: OnRecorded,
                onFailed: HideReplayAndSend
            );

            ButtonWiring.Replace(recorder.RecordButton, OnRecordButtonClicked);
            ButtonWiring.Replace(recorder.StopButton, OnStopButtonClicked);
            ButtonWiring.Replace(replayButton, OnReplayButtonClicked);
            ButtonWiring.Replace(stopReplayButton, StopReplay);
            ButtonWiring.Replace(sendButton, Send);
            ButtonWiring.Replace(taskBackButton, navigator.Back);

            ScrollDepthReporter.Attach(
                taskTextScroll,
                depth => UserEvents.Track(new TaskPanelScrolled(depth, CurrentServerTaskId))
            );
        }

        private void OnEnable()
        {
            recording.ShowRecordButton();
            HideReplayAndSend();
        }

        private void Update()
        {
            recording.Tick();

            if (isReplaying)
            {
                CountDownReplay();
            }
        }

        // Also runs when results cover this screen, so the task counts as closed from then.
        private void OnDisable()
        {
            UserEvents.PanelClosed<TaskPanelToggled>();
            taskTextHelper.ClearText();
            recording.Cancel();

            // Already destroyed when this runs because the app is quitting.
            AudioManager audioManager = AudioManager.GetManager();
            if (audioManager != null)
            {
                audioManager.DeleteAsaRecording();
            }

            Destroy(replayClip);
            replayClip = null;

            isReplaying = false;
        }

        /// <summary>
        /// Back stops a running recording instead of leaving, because leaving would throw it away.
        /// The next back leaves.
        /// </summary>
        public override bool HandleBack()
        {
            if (!recording.IsRecording)
            {
                return false;
            }

            recording.Stop();
            return true;
        }

        /// <summary>Shows a task. Call it right after opening the screen.</summary>
        /// <param name="index">The task's position in the task list, which starts at 0.</param>
        public void DisplayTask(int index)
        {
            taskIndex = index;

            bool hasImage = CurrentTask.taskImage != null;
            taskImage.gameObject.SetActive(hasImage);
            taskImage.sprite = CurrentTask.taskImage;

            taskTextHelper.SetText(CurrentTask.taskText);
            PlaceTaskText(hasImage);

            // Here rather than in OnEnable, which runs before the task is known.
            UserEvents.PanelOpened(new TaskPanelToggled(CurrentServerTaskId));
        }

        // The text sits below the picture. Without one it starts higher, so more of it fits before
        // it scrolls.
        private void PlaceTaskText(bool hasImage)
        {
            float top = hasImage ? taskTextTopWithImage : taskTextTopWithoutImage;
            TaskTextArea.offsetMax = new Vector2(TaskTextArea.offsetMax.x, -top);
        }

        private void OnRecordButtonClicked()
        {
            TrackMicButton(MicButton.Record);
            StartRecording();
        }

        // Only taps are tracked. The countdown and back also stop a recording.
        private void OnStopButtonClicked()
        {
            TrackMicButton(MicButton.Stop);
            recording.Stop();
        }

        private void OnReplayButtonClicked()
        {
            TrackMicButton(MicButton.Replay);
            StartReplay();
        }

        private void TrackMicButton(MicButton button)
        {
            UserEvents.Track(new MicButtonClicked(button, CurrentServerTaskId));
        }

        private void StartRecording()
        {
            isReplaying = false;
            HideReplayAndSend();
            recording.Begin(CurrentTask.recordingTime);
        }

        private void OnRecorded()
        {
            AudioManager audioManager = AudioManager.GetManager();
            audioManager.SaveAsaRecording();

            recording.ShowRecordButton();
            sendButton.gameObject.SetActive(true);

            // Shows the replay button once the audio has loaded. Any earlier, and a quick tap would
            // play the previous recording.
            StartCoroutine(audioManager.LoadReplay(Const.ASA_FILENAME, OnReplayLoaded));
        }

        private void OnReplayLoaded(AudioClip clip)
        {
            replayClip = clip;
            replayButton.gameObject.SetActive(replayClip != null);
        }

        private void StartReplay()
        {
            AudioManager.GetManager().PlayAudioClip(replayClip);

            isReplaying = true;
            replayTimeLeft = replayClip.length;
            stopReplayButton.gameObject.SetActive(true);
        }

        private void StopReplay()
        {
            AudioManager.GetManager().StopReplaying();
            EndReplay();
        }

        private void EndReplay()
        {
            isReplaying = false;
            stopReplayButton.gameObject.SetActive(false);
        }

        private void CountDownReplay()
        {
            replayTimeLeft -= Time.deltaTime;

            if (replayTimeLeft <= 0)
            {
                EndReplay();
            }
        }

        private void HideReplayAndSend()
        {
            replayButton.gameObject.SetActive(false);
            stopReplayButton.gameObject.SetActive(false);
            sendButton.gameObject.SetActive(false);
        }

        private void Send()
        {
            StopReplay();

            AudioManager.GetManager().GetAudioAndPost_ASA(CurrentServerTaskId, OnServerDone);
            sendingModal.ShowSending(CurrentServerTaskId);
        }

        private void OnServerDone(bool scored)
        {
            if (scored)
            {
                sendingModal.ShowScored();
            }
            else
            {
                sendingModal.ShowFailed(NetworkManager.GetManager().LastError);
            }
        }

        [System.Serializable]
        public class TaskAttributes
        {
            public LocalizedString taskText;
            public Sprite taskImage;

            [Tooltip("The longest the learner can record for, in seconds.")]
            public float recordingTime = 0;
        }
    }
}
