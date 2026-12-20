using System;
using SaySuomi.CoreTypes;
using SaySuomi.Managers;
using SaySuomi.Navigation;
using SaySuomi.Utils;
using UnityEngine;
using UnityEngine.UI;

namespace SaySuomi.Screens
{
    /// <summary>
    /// The learner reads a random number aloud and gets a score for each digit. This class draws the
    /// numbers and runs the recording.
    /// </summary>
    public class NumberGameScreen : AppScreen
    {
        [SerializeField]
        private Button backButton;

        [SerializeField]
        private DifficultyButton[] difficultyButtons;

        [SerializeField]
        private NumberCard card;

        [SerializeField]
        private Button newNumberButton;

        [Header("Recording")]
        [SerializeField]
        private Recorder recorder;

        [Tooltip("Replaces the record button while waiting for the server.")]
        [SerializeField]
        private GameObject waitIcon;

        private NGTaskType taskType;
        private RecordingControl recording;

        // Goes up when a recording is replaced or no longer needed, so that its score and replay are
        // dropped if they arrive later.
        private int attempt;

        protected override void Bind()
        {
            recording = new RecordingControl(
                recorder,
                onRecorded: OnRecorded,
                onFailed: card.DropReplay
            );

            card.Bind();
            foreach (DifficultyButton difficultyButton in difficultyButtons)
            {
                difficultyButton.Bind(OnDifficultyTapped);
            }

            ButtonWiring.Replace(backButton, () => Navigator.GetManager().Back());
            ButtonWiring.Replace(newNumberButton, DrawNumber);
            ButtonWiring.Replace(recorder.StopButton, recording.Stop);
            ButtonWiring.Replace(
                recorder.RecordButton,
                () => recording.Begin(SecondsToRecord(taskType))
            );
        }

        private void Update()
        {
            recording.Tick();
        }

        // Leaves the rest to SetTaskType, because the objects may already be destroyed when this
        // runs because the app is quitting.
        private void OnDisable()
        {
            recording.Cancel();
            attempt++;
        }

        /// <summary>Starts the game with a new number. Call it each time the screen opens.</summary>
        public void SetTaskType(NGTaskType newTaskType)
        {
            taskType = newTaskType;
            foreach (DifficultyButton difficultyButton in difficultyButtons)
            {
                difficultyButton.ShowSelected(difficultyButton.TaskType == taskType);
            }

            DrawNumber();
        }

        private static int SecondsToRecord(NGTaskType taskType)
        {
            return taskType switch
            {
                NGTaskType.EASY => Const.MAX_REC_NUMBERGAME_EASY,
                NGTaskType.MEDIUM => Const.MAX_REC_NUMBERGAME_MEDIUM,
                NGTaskType.HARD => Const.MAX_REC_NUMBERGAME_HARD,
                NGTaskType.RANK => Const.MAX_REC_NUMBERGAME_RANK,
                _ => throw new ArgumentOutOfRangeException(nameof(taskType), taskType, null),
            };
        }

        private void OnDifficultyTapped(NGTaskType tappedTaskType)
        {
            // The selected one changes nothing, so it keeps the number and its score.
            if (tappedTaskType != taskType)
            {
                SetTaskType(tappedTaskType);
            }
        }

        private void DrawNumber()
        {
            // Whatever is running or on its way is of the previous number.
            recording.Cancel();
            attempt++;
            EndWaiting();

            // The easy numbers are few, and the same one twice looks as if the button did nothing.
            string number;
            do
            {
                number = NumberGenerator.GenerateNumber(taskType).ToString();
            } while (number == card.Number);

            card.Show(number);
        }

        private void OnRecorded()
        {
            attempt++;
            card.ClearAttempt();
            waitIcon.SetActive(true);

            int postedAttempt = attempt;
            AudioManager audioManager = AudioManager.GetManager();

            audioManager.GetAudioAndNG(
                card.Number,
                OnServerDone: serverOk =>
                {
                    if (postedAttempt == attempt)
                    {
                        ShowReply(serverOk);
                    }
                }
            );

            StartCoroutine(
                audioManager.LoadReplay(
                    Const.NUMBERGAME_FILENAME,
                    clip =>
                    {
                        if (postedAttempt == attempt)
                        {
                            card.ShowReplay(clip);
                        }
                        else
                        {
                            Destroy(clip);
                        }
                    }
                )
            );
        }

        private void ShowReply(bool serverOk)
        {
            NetworkManager network = NetworkManager.GetManager();

            if (serverOk)
            {
                card.ShowScore(network.Pronunciation.score);
            }
            else
            {
                card.ShowError(network.LastError.Message);
            }

            EndWaiting();
        }

        private void EndWaiting()
        {
            waitIcon.SetActive(false);
            recording.ShowRecordButton();
        }
    }
}
