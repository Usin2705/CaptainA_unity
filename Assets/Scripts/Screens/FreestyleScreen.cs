using SaySuomi.Managers;
using SaySuomi.Modals;
using SaySuomi.Navigation;
using SaySuomi.Utils;
using SaySuomi.Visuals;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SaySuomi.Screens
{
    /// <summary>
    /// The learner writes any Finnish sentence, reads it aloud and gets a score. This class moves
    /// between the two panels and runs the recording.
    /// </summary>
    public class FreestyleScreen : AppScreen
    {
        private const string StartPrompt = "Did you find a new Finnish word or sentence?";
        private const string WritePrompt = "Type in Finnish, and \nlet's practice!";
        private const string ReadPrompt = "Tap the record \nbutton and speak.";
        private const string ResultPrompt = "Here are your results. \n Great effort!";

        [SerializeField]
        private Button backButton;

        [Tooltip("Large until the learner first selects the text input.")]
        [SerializeField]
        private CollapsibleTopPanel topPanel;

        [Header("Content")]
        [Tooltip("The prompt or the result message. Always visible.")]
        [SerializeField]
        private TextMeshProUGUI promptText;

        [Tooltip("Shown while the learner writes the sentence.")]
        [SerializeField]
        private FreestyleInputPanel inputPanel;

        [Tooltip("Shown while the learner reads the sentence aloud and sees the result.")]
        [SerializeField]
        private FreestyleResultPanel resultPanel;

        [Header("Recorder")]
        [Tooltip("Holds the recorder and the wait icon. Shown along with the result panel.")]
        [SerializeField]
        private GameObject recorderArea;

        [SerializeField]
        private Recorder recorder;

        [Tooltip("Shown while waiting for the server.")]
        [SerializeField]
        private GameObject waitIcon;

        private RecordingControl recording;

        protected override void Bind()
        {
            recording = new RecordingControl(
                recorder,
                onRecorded: OnRecorded,
                onFailed: resultPanel.DropReplay
            );

            topPanel.Bind();
            inputPanel.Bind(onFocused: OnInputFocused, onFinished: ShowSentence);
            resultPanel.Bind(onAgain: WriteAgain);

            ButtonWiring.Replace(backButton, () => Navigator.GetManager().Back());
            ButtonWiring.Replace(recorder.StopButton, recording.Stop);
            ButtonWiring.Replace(
                recorder.RecordButton,
                () => recording.Begin(RecordingControl.SecondsToRead(resultPanel.Sentence))
            );

            // Here rather than in OnEnable, so that a sentence is still there on the next visit.
            promptText.text = StartPrompt;
            resultPanel.Hide();
            recorderArea.SetActive(false);
        }

        private void OnEnable()
        {
            if (!PlayerPrefs.HasKey(Const.PREF_INS_MAIN))
            {
                InstructionModal.Show(Const.PREF_INS_MAIN, Const.INSTRUCTION_MAIN);
            }
        }

        private void Update()
        {
            recording.Tick();
        }

        private void OnDisable()
        {
            recording.Cancel();
        }

        private void OnInputFocused()
        {
            topPanel.Collapse();
            promptText.text = WritePrompt;
        }

        private void ShowSentence(string sentence)
        {
            promptText.text = ReadPrompt;

            inputPanel.Hide();
            resultPanel.Show(sentence);
            recorderArea.SetActive(true);
        }

        private void WriteAgain()
        {
            // Again can be tapped during a recording.
            recording.Cancel();

            resultPanel.Hide();
            recorderArea.SetActive(false);

            promptText.text = WritePrompt;
            inputPanel.Show();
        }

        private void OnRecorded()
        {
            waitIcon.SetActive(true);
            resultPanel.ShowWaiting();

            AudioManager audioManager = AudioManager.GetManager();
            audioManager.GetAudioAndPost(resultPanel.Sentence, OnServerDone);
            StartCoroutine(audioManager.LoadReplay(Const.REPLAY_FILENAME, resultPanel.ShowReplay));
        }

        // Nothing can replace the sentence before this, because the again and record buttons are
        // hidden until then.
        private void OnServerDone(bool serverOk)
        {
            NetworkManager network = NetworkManager.GetManager();

            if (serverOk)
            {
                promptText.text = ResultPrompt;
                resultPanel.ShowScore(network.Pronunciation);
            }
            else
            {
                promptText.text = ReadPrompt;
                resultPanel.ShowError(network.LastError.Message);
            }

            waitIcon.SetActive(false);
            resultPanel.EndWaiting();
            recording.ShowRecordButton();
        }
    }
}
