using System.Collections;
using SaySuomi.Diagnostics;
using SaySuomi.Managers;
using SaySuomi.Modals;
using SaySuomi.Navigation;
using SaySuomi.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SaySuomi.Screens
{
    public class FreestyleScreen : AppScreen
    {
        private const float WaitIconDegreesPerSecond = -22.5f;

        [SerializeField]
        private Button backButton;

        [Header("Top Panel")]
        [Tooltip("Shown until the learner focuses the text input.")]
        [SerializeField]
        private GameObject topPanelBigGO;

        [Tooltip("Shown once the learner focuses the text input.")]
        [SerializeField]
        private GameObject topPanelSmallGO;

        [Header("Card")]
        [Tooltip("The prompt, the result message or an error. Always visible.")]
        [SerializeField]
        private TextMeshProUGUI promptText;

        [Tooltip("Shown while the learner writes the sentence.")]
        [SerializeField]
        private GameObject inputStateGO;

        [Tooltip("Shown while the learner reads the sentence aloud and sees the result.")]
        [SerializeField]
        private GameObject resultStateGO;

        [Header("Input State")]
        [SerializeField]
        private TMP_InputField inputText;

        [SerializeField]
        private Button startButton;

        [Header("Result State")]
        [SerializeField]
        private TextMeshProUGUI readAloudText;

        [Tooltip("Returns to the input state.")]
        [SerializeField]
        private GameObject againButtonGO;

        [Tooltip("Plays the sample audio.")]
        [SerializeField]
        private GameObject sampleButtonGO;

        [Tooltip("Plays back the learner's recording.")]
        [SerializeField]
        private GameObject replayButtonGO;

        [Tooltip("Opens the detailed score.")]
        [SerializeField]
        private GameObject detailButtonGO;

        [SerializeField]
        private GameObject illustrationGO; // Illustration

        [Header("Recorder")]
        [Tooltip("Holds the recorder and the wait icon.")]
        [SerializeField]
        private GameObject recorderArea;

        [SerializeField]
        private Recorder recorder;

        [Tooltip("Spins while waiting for the server.")]
        [SerializeField]
        private GameObject waitIconGO;

        [Header("Debug")]
        [SerializeField]
        private GameObject debugTextGO;

        private AudioClip sampleClip;
        private AudioClip replayClip;

        private RecordingControl recording;
        private string transcript;

        protected override void Bind()
        {
            // This is for testing purposes
            // PlayerPrefs.SetInt("BackgroundFormCompleted", 0);
            // PlayerPrefs.SetInt("ConsentGiven", 0);
            // PlayerPrefs.SetInt("InfoPopupSeen", 0);
            // PlayerPrefs.Save();

            // Before SetUpStartUI, which uses it.
            recording = new RecordingControl(
                recorder,
                onRecorded: () => StartCoroutine(ProcessRecording()),
                onFailed: OnRecordingFailed
            );

            SetUpStartUI();
            inputText.onSelect.AddListener(
                delegate
                {
                    OnInputTextFocus(inputText);
                }
            );
            // inputText.onDeselect.AddListener(delegate { OnInputTextUnfocus(inputText); });
            inputText.onValueChanged.AddListener(
                delegate
                {
                    OnInputTextChange(inputText);
                }
            );

            // This is not working, as it trigger even when the text is unfocused
            // inputText.onEndEdit.AddListener(delegate { OnInputTextFinish(inputText); });
            ButtonWiring.Replace(backButton, () => Navigator.GetManager().Back());
            startButton.onClick.AddListener(OnStartButtonClick);
            ButtonWiring.Replace(recorder.StopButton, recording.Stop);
            ButtonWiring.Replace(recorder.RecordButton, OnRecordButtonClick);
            ButtonWiring.Replace(
                replayButtonGO.GetComponent<Button>(),
                () => AudioManager.GetManager().PlayAudioClip(replayClip)
            );
            againButtonGO.GetComponent<Button>().onClick.AddListener(OnAgainButtonClick);
        }

        private void OnEnable()
        {
            // This is for testing purposes
            // PlayerPrefs.SetInt("BackgroundFormCompleted", 0);
            // PlayerPrefs.SetInt("ConsentGiven", 0);
            // PlayerPrefs.Save();

            if (!PlayerPrefs.HasKey(Const.PREF_INS_MAIN))
            {
                InstructionModal.Show(Const.PREF_INS_MAIN, Const.INSTRUCTION_MAIN);
            }
        }

        // Start is called once before the first execution of Update after the MonoBehaviour is created
        private void Start()
        {
            // Set the start UI to be active
            SetUpStartUI();
        }

        // Update is called once per frame
        private void Update()
        {
            recording.Tick();

            if (waitIconGO.activeSelf == true)
            {
                waitIconGO.transform.Rotate(
                    0,
                    0,
                    WaitIconDegreesPerSecond * Time.unscaledDeltaTime
                );
            }
        }

        private void OnDisable()
        {
            recording.Cancel();
        }

        public void SetUpStartUI()
        {
            ShowInputState("Did you find a new Finnish word or sentence?", hasStarted: false);

            // Enabled while the input is empty too, because tapping it then selects the input
            startButton.interactable = true;
        }

        public void SetupFocusTextUI()
        {
            ShowInputState("Type in Finnish, and \nlet's practice!", hasStarted: true);

            // Only enable the start button if there is text in the input field
            startButton.interactable = inputText.text.Length > 0;
        }

        public void SetUpReadAloudUI()
        {
            promptText.text = "Tap the record \nbutton and speak.";

            // Santinize the text
            string finnishText = inputText.text;
            finnishText = TextUtils.SantinizeText(finnishText).ToLower();

            readAloudText.text = finnishText;

            // Set ReadAloudText to normal following design guideline
            // ReadAloudText is the text that will be read aloud
            // It will be set to bold when the result is shown
            readAloudText.fontStyle = FontStyles.Normal;

            inputStateGO.SetActive(false);
            resultStateGO.SetActive(true);
            recorderArea.SetActive(true);
            recording.ShowRecordButton();
            againButtonGO.SetActive(true);

            // These belong to a recording, and there is none of this sentence yet
            replayButtonGO.SetActive(false);
            detailButtonGO.SetActive(false);

            // Try to find the illustration and display it
            ShowSampleIllustration(finnishText);

            // Try to find if there is audio sample for the text
            ShowSampleAudio(finnishText);

            // Clean the input text
            inputText.text = "";

            ClearDebugText();
        }

        // Nothing is moved here. The layout groups place the card below the top panel shown.
        private void ShowInputState(string prompt, bool hasStarted)
        {
            topPanelBigGO.SetActive(!hasStarted);
            topPanelSmallGO.SetActive(hasStarted);

            promptText.text = prompt;

            inputStateGO.SetActive(true);
            resultStateGO.SetActive(false);
            recorderArea.SetActive(false);
            illustrationGO.SetActive(false);

            // Again can be tapped during a recording.
            recording.Cancel();
            ResetWaitIcon();
            ClearDebugText();
        }

        private void ClearDebugText()
        {
            debugTextGO.SetActive(false);
            debugTextGO.GetComponent<TextMeshProUGUI>().text = "";
        }

        public void ShowSampleIllustration(string word)
        {
            // Find the illustration and display it
            Sprite newSprite = Resources.Load<Sprite>(Const.ILLUSTRATIONS_PATH + word);
            if (newSprite)
            {
                illustrationGO.GetComponent<Image>().sprite = newSprite;
                illustrationGO.SetActive(true);
            }
            else
            {
                // If the illustration is not found, disable the illustration GO
                illustrationGO.SetActive(false);
            }
        }

        public void ShowSampleAudio(string word)
        {
            GetSampleClip(word);

            if (sampleClip != null)
            {
                //Log.Info(nameof(FreestyleScreen), "Sample audio update");
                sampleButtonGO.SetActive(true);

                Button sampleButton = sampleButtonGO.transform.GetComponent<Button>();
                // Need to remove old OnClick Listeners, otherwise it will keep adding up
                sampleButton.onClick.RemoveAllListeners();
                sampleButton.onClick.AddListener(() =>
                    AudioManager.GetManager().PlayAudioClip(sampleClip)
                );
            }
            else
            {
                sampleButtonGO.SetActive(false);
            }
        }

        public void GetSampleClip(string word)
        {
            // Audio file name is the santinized word
            // with lower case
            string audioFileName = TextUtils.SantinizeText(word).ToLower();

            // Load sample clip from the natural folder
            sampleClip = Resources.Load<AudioClip>(Const.AUDIO_NATURAL_PATH + audioFileName);

            // If the sample clip is not found in the natural folder
            // try to find it in the AI folder
            if (sampleClip == null)
            {
                sampleClip = Resources.Load<AudioClip>(Const.AUDIO_AI_PATH + audioFileName);
            }
        }

        private void OnInputTextFocus(TMP_InputField inputField)
        {
            // Log.Info(nameof(FreestyleScreen), inputField.name + " is focused.");
            SetupFocusTextUI();
        }

        /// <summary>
        /// Handles the event when the text in the input field changes.
        /// </summary>
        /// <param name="inputField">The input field whose text has changed.</param>
        /// <remarks>
        /// This method lenables or disables the Start button based on whether the input field contains any text.
        /// If the input field's text length is greater than 0, the Start button is made interactable.
        /// Otherwise, the Start button is made non-interactable.
        /// </remarks>
        private void OnInputTextChange(TMP_InputField inputField)
        {
            // If the input field contains any text, enable the Start button
            startButton.interactable = inputField.text.Length > 0;

            // If the input field is longer than max char, do not allow to enter more
            if (inputField.text.Length > Const.MAX_CHAR_ALLOWED)
            {
                inputField.text = inputField.text.Substring(0, Const.MAX_CHAR_ALLOWED);
                // Log.Info(nameof(FreestyleScreen), inputField.name + " restricted to : " + inputField.text);
            }
        }

        private void OnInputTextUnfocus(TMP_InputField inputField)
        {
            Log.Info(nameof(FreestyleScreen), inputField.name + " is unfocused.");
        }

        /// <summary>
        /// Handles two type of event depend on the scenario:
        /// 1. The user focus on the EditText when the EditText is empty -> change to EditText focus layout
        /// 2. The input field's text is finished and the SayIt button is clicked. -> change to new layout
        /// </summary>
        private void OnStartButtonClick()
        {
            Log.Info(nameof(FreestyleScreen), "Start button clicked to focus on EditText.");
            if (inputText.text.Length > 0)
            {
                // Log.Info(nameof(FreestyleScreen), inputText.name + " text finished: " + inputText.text);
                OnStartButtonClickDoneText();
            }
            else
            {
                inputText.Select();
                // Log.Info(nameof(FreestyleScreen), inputText.name + " text finished but there is nothing: " + inputText.text);
            }
        }

        private void OnStartButtonClickDoneText()
        {
            Log.Info(nameof(FreestyleScreen), "Start button clicked to finish EditText.");
            SetUpReadAloudUI();
        }

        private void OnAgainButtonClick()
        {
            Log.Info(nameof(FreestyleScreen), "Again button clicked.");
            SetupFocusTextUI();

            // Refocus on the input text
            inputText.Select();
        }

        private void OnRecordButtonClick()
        {
            Log.Info(nameof(FreestyleScreen), "Record button clicked.");

            // Get the text from the ReadAloudText and store it in the transcript variable
            // Technically, this should be done in the OnStartButtonClickDoneText method, but it is done here
            // to ensure that the text is captured before the recording starts and to be consistent with the
            // original code.
            // Use GetParsedText(): This returns the plain text content with all rich text formatting removed.
            // Since we are format result with richtext, this is the best method to use. (in case user record after the result is shown)
            transcript = readAloudText.GetParsedText();
            // Log.Info(nameof(FreestyleScreen), "Transcript: " + transcript);

            // Santinize the text
            // We already did this in the OnStartButtonClickDoneText method, but it is done here
            // to ensure that the text is properly captured before the recording starts.
            transcript = TextUtils.SantinizeText(transcript).ToLower();
            Log.Info(nameof(FreestyleScreen), "Sanitized Transcript: " + transcript);

            recording.Begin(RecordingControl.SecondsToRead(transcript));
        }

        private void OnRecordingFailed()
        {
            // Both play a recording, and the only one left is the previous attempt.
            replayButtonGO.SetActive(false);
            detailButtonGO.SetActive(false);
        }

        private void ResetWaitIcon()
        {
            // Disable the wait icon
            waitIconGO.SetActive(false);
            // Reset the wait icon rotation
            // Quaternion.identity is the default rotation (0, 0, 0)
            waitIconGO.transform.rotation = Quaternion.identity;
        }

        private IEnumerator ProcessRecording()
        {
            // PromptText doubles as this panel's status line: it is always visible and shows
            // either the prompt, the result banner, or an error.
            // Toggle the loading
            waitIconGO.SetActive(true);

            // Turn off the replay button
            // It will be a mess if the user click the replay button while the server is still processing
            againButtonGO.SetActive(false);

            // Kept so the score is applied to the sentence that was actually sent.
            string postedTranscript = transcript;

            AudioManager
                .GetManager()
                .GetAudioAndPost(
                    postedTranscript,
                    OnServerDone: serverOk =>
                    {
                        // The wording lives here rather than in NetworkManager, because
                        // PromptText is this panel's element and only this panel knows it is
                        // a status line rather than an error-only label.
                        if (serverOk)
                        {
                            readAloudText.text = TextUtils.FormatTextResult(
                                postedTranscript,
                                NetworkManager.GetManager().Pronunciation.score
                            );

                            promptText.text = "Here are your results. \n Great effort!";

                            // Set the result text to bold following design guideline
                            readAloudText.fontStyle = FontStyles.Bold;
                        }
                        else
                        {
                            promptText.text = NetworkManager.GetManager().LastError.Message;
                        }

                        OnServerDone();
                    }
                );

            yield return AudioManager
                .GetManager()
                .LoadReplay(Const.REPLAY_FILENAME, clip => replayClip = clip);

            replayButtonGO.SetActive(replayClip != null);
        }

        private void OnServerDone()
        {
            ResetWaitIcon();
            recording.ShowRecordButton();
            againButtonGO.SetActive(true);

            // Enable the detail button
            // TODO: add a check to see if the detail results are available
            if (replayClip != null)
            {
                detailButtonGO.SetActive(true);
                // To be safe, remove all old listeners were add to this component
                detailButtonGO.GetComponent<Button>().onClick.RemoveAllListeners();
                // Add onclick to text result
                detailButtonGO
                    .GetComponent<Button>()
                    .onClick.AddListener(() =>
                        Navigator
                            .GetManager()
                            .Push<ScoreDetailScreen>()
                            .Show(transcript, null, replayClip)
                    );
            }
        }
    }
}
