using System;
using System.Collections;
using System.IO;
using SaySuomi.CoreTypes;
using SaySuomi.Diagnostics;
using SaySuomi.Managers;
using SaySuomi.Navigation;
using SaySuomi.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.Diagnostics;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace SaySuomi.Screens
{
    public class NumberGameScreen : AppScreen
    {
        [Header("Number")]
        [Tooltip("Holds the text showing the number.")]
        [SerializeField]
        private GameObject numberLabelGO;

        [Tooltip("Picks a new number.")]
        [SerializeField]
        private Button newButton;

        [Header("Difficulty")]
        [SerializeField]
        private Toggle easyToggle;

        [SerializeField]
        private Toggle mediumToggle;

        [SerializeField]
        private Toggle hardToggle;

        [SerializeField]
        private Toggle rankToggle;

        [Header("Recording")]
        [SerializeField]
        private GameObject recordButtonGO;

        [SerializeField]
        private GameObject progressBarGO;

        [SerializeField]
        private GameObject replayButtonGO;

        [SerializeField]
        private GameObject errorTextGO;

        private NGTaskType taskType = NGTaskType.EASY;

        private AudioClip replayClip;

        private float recordingTime = Const.MAX_REC_NUMBERGAME_EASY;

        private RecordingControl recording;

        public override bool ShowsBackButton => true;

        private TextMeshProUGUI NumberText =>
            numberLabelGO.GetComponentInChildren<TextMeshProUGUI>();

        // Read from the label, without the colours a result gives it.
        private string ShownNumber => TextUtils.RemoveColorTag(NumberText.text);

        protected override void Bind()
        {
            recording = new RecordingControl(
                recordButtonGO,
                stopButton: null,
                countdown: progressBarGO.GetComponent<Image>(),
                shownWhileRecording: new[] { progressBarGO },
                onRecorded: OnRecorded,
                onFailed: OnRecordingFailed
            );

            ButtonWiring.Replace(
                recordButtonGO.GetComponent<Button>(),
                () => recording.Begin(recordingTime)
            );
            ButtonWiring.Replace(newButton, OnNewButtonClick);
        }

        private void OnEnable()
        {
            Log.Info(nameof(NumberGameScreen), "OnEnable()");

            // Still hidden if the learner left while the replay was loading.
            recording.ShowRecordButton();

            if (taskType == NGTaskType.EASY)
            {
                recordingTime = Const.MAX_REC_NUMBERGAME_EASY;
            }
            else if (taskType == NGTaskType.MEDIUM)
            {
                recordingTime = Const.MAX_REC_NUMBERGAME_MEDIUM;
            }
            else if (taskType == NGTaskType.HARD)
            {
                recordingTime = Const.MAX_REC_NUMBERGAME_HARD;
            }
            else if (taskType == NGTaskType.RANK)
            {
                recordingTime = Const.MAX_REC_NUMBERGAME_RANK;
            }
        }

        private void Start()
        {
            // Add listeners
            easyToggle.onValueChanged.AddListener(
                (isOn) =>
                {
                    if (isOn)
                        SetTaskType(NGTaskType.EASY);
                }
            );
            mediumToggle.onValueChanged.AddListener(
                (isOn) =>
                {
                    if (isOn)
                        SetTaskType(NGTaskType.MEDIUM);
                }
            );
            hardToggle.onValueChanged.AddListener(
                (isOn) =>
                {
                    if (isOn)
                        SetTaskType(NGTaskType.HARD);
                }
            );
            rankToggle.onValueChanged.AddListener(
                (isOn) =>
                {
                    if (isOn)
                        SetTaskType(NGTaskType.RANK);
                }
            );

            Log.Info(nameof(NumberGameScreen), "Start()");
            easyToggle.isOn = true;
        }

        private void Update()
        {
            recording.Tick();
        }

        private void OnDisable()
        {
            recording.Cancel();

            // Reset the toogles to the default state
            easyToggle.isOn = true;
        }

        public void SetTaskType(NGTaskType _taskType)
        {
            // A running recording is of the previous number.
            recording.Cancel();

            // Disable the replay button
            replayButtonGO.SetActive(false);

            taskType = _taskType;

            // Generate a new number
            int taskNumber = NumberGenerator.GenerateNumber(taskType);
            // Log.Info(nameof(NumberGameScreen), "Task Number: " + taskNumber);

            NumberText.text = taskNumber.ToString();

            // Set the countdown time based on the task type
            if (taskType == NGTaskType.EASY)
            {
                recordingTime = Const.MAX_REC_NUMBERGAME_EASY;
            }
            else if (taskType == NGTaskType.MEDIUM)
            {
                recordingTime = Const.MAX_REC_NUMBERGAME_MEDIUM;
            }
            else if (taskType == NGTaskType.HARD)
            {
                recordingTime = Const.MAX_REC_NUMBERGAME_HARD;
            }
            else if (taskType == NGTaskType.RANK)
            {
                recordingTime = Const.MAX_REC_NUMBERGAME_RANK;
            }
        }

        private void OnRecorded()
        {
            StartCoroutine(DelayPost());

            IEnumerator DelayPost()
            {
                // Kept because a new number can be drawn before the server answers.
                string postedNumber = ShownNumber;
                Log.Info(nameof(NumberGameScreen), "Number: " + postedNumber);

                AudioManager
                    .GetManager()
                    .GetAudioAndNG(
                        postedNumber,
                        serverOk =>
                        {
                            NetworkManager network = NetworkManager.GetManager();

                            errorTextGO.SetActive(!serverOk);
                            if (!serverOk)
                            {
                                errorTextGO.GetComponent<TextMeshProUGUI>().text = network
                                    .LastError
                                    .Message;
                                return;
                            }

                            // Too late: the result would replace the new number.
                            if (ShownNumber != postedNumber)
                            {
                                return;
                            }

                            NumberText.text = TextUtils.FormatTextResult(
                                postedNumber,
                                network.Pronunciation.score
                            );
                        }
                    );
                yield return new WaitForSeconds(0.2f);

                yield return StartCoroutine(LoadAudioClip(Const.NUMBERGAME_FILENAME));
                recording.ShowRecordButton();

                // The replay is of the previous number.
                if (ShownNumber != postedNumber)
                {
                    replayClip = null;
                    yield break;
                }

                Button replayButton = replayButtonGO.transform.GetComponent<Button>();
                replayButton.onClick.RemoveAllListeners();
                if (replayClip != null)
                {
                    replayButton.onClick.AddListener(() =>
                        AudioManager.GetManager().PlayAudioClip(replayClip)
                    );
                    replayButtonGO.SetActive(true);
                }
                else
                {
                    replayButtonGO.SetActive(false);
                }
            }
        }

        private void OnNewButtonClick()
        {
            // Disable the replay button
            replayButtonGO.SetActive(false);

            // Retrigger the current toggle to generate a new number
            if (easyToggle.isOn)
            {
                easyToggle.isOn = false;
                easyToggle.isOn = true;
            }
            else if (mediumToggle.isOn)
            {
                mediumToggle.isOn = false;
                mediumToggle.isOn = true;
            }
            else if (hardToggle.isOn)
            {
                hardToggle.isOn = false;
                hardToggle.isOn = true;
            }
            else if (rankToggle.isOn)
            {
                rankToggle.isOn = false;
                rankToggle.isOn = true;
            }
        }

        private void OnRecordingFailed()
        {
            // The only recording left is the previous attempt.
            replayClip = null;
            replayButtonGO.SetActive(false);
        }

        private IEnumerator LoadAudioClip(string filename)
        /*
        *   This one should be called inside the Panel (not AudioManager)
        *   as it will update the replay audio with current replay audio
        *   Calling it inside AudioManager will lead to a few seconds
        *   of empty audioclip (somehow those wasn't trimmed in AudioManager
        *   but was trimmed from the wav file.
        *   Not very efficiency to reload but at least it work for now
        */
        {
            if (!String.IsNullOrEmpty(filename))
            {
                string path = System.IO.Path.Combine(
                    Application.persistentDataPath,
                    filename.EndsWith(".wav") ? filename : filename + ".wav"
                );

                // Need the file:// for GetAudioClip
                // TODO check with iOS version does it need sth similar
                using (
                    var uwr = UnityWebRequestMultimedia.GetAudioClip(
                        "file://" + path,
                        AudioType.WAV
                    )
                )
                {
                    ((DownloadHandlerAudioClip)uwr.downloadHandler).streamAudio = true;

                    yield return uwr.SendWebRequest();

                    if (
                        uwr.result == UnityWebRequest.Result.ConnectionError
                        || uwr.result == UnityWebRequest.Result.ProtocolError
                    )
                    {
                        Log.Error(nameof(NumberGameScreen), "Failed to reload replay audio clip");
                        Log.Error(nameof(NumberGameScreen), uwr.result);
                        Log.Info(nameof(NumberGameScreen), path);
                        yield break;
                    }

                    DownloadHandlerAudioClip dlHandler = (DownloadHandlerAudioClip)
                        uwr.downloadHandler;

                    if (dlHandler.isDone)
                    {
                        Log.Info(nameof(NumberGameScreen), "Replay audio clip is loaded");
                        replayClip = dlHandler.audioClip;
                    }
                }

                yield break;
            }
        }
    }
}
