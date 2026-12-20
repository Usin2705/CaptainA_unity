using System;
using SaySuomi.Managers;
using SaySuomi.Utils;
using UnityEngine;
using UnityEngine.UI;

namespace SaySuomi.Screens
{
    /// <summary>
    /// Swaps a screen's record button for a countdown, and runs the microphone meanwhile. The
    /// screen decides what to do with the audio.
    ///
    /// The screen must call <see cref="Tick"/> from Update and <see cref="Cancel"/> from OnDisable,
    /// or the microphone keeps running behind the next screen.
    /// </summary>
    internal sealed class RecordingControl
    {
        // The microphone starts slightly before the countdown, so without spare room the clip
        // could fill up before the countdown ends. The unused part is silent and gets trimmed.
        private const int SpareSeconds = 1;

        private readonly GameObject recordButton;
        private readonly Button stopButton;
        private readonly Image countdown;
        private readonly GameObject[] shownWhileRecording;
        private readonly Action onRecorded;
        private readonly Action onFailed;

        private float length;
        private float timeLeft;

        // False until the microphone runs, so that the learner gets the whole countdown to speak.
        private bool isCountingDown;

        /// <summary>For screens that use the Recorder prefab.</summary>
        public RecordingControl(Recorder recorder, Action onRecorded, Action onFailed)
            : this(
                recorder.RecordButton.gameObject,
                recorder.StopButton,
                recorder.Ring,
                new[] { recorder.Countdown },
                onRecorded,
                onFailed
            ) { }

        /// <summary>For screens that still have their own recording objects.</summary>
        /// <param name="stopButton">Null if only the countdown ends a recording.</param>
        /// <param name="countdown">A filled image that empties as the time runs out.</param>
        /// <param name="shownWhileRecording">Replaces the record button during a recording.</param>
        /// <param name="onRecorded">
        /// Called when there is audio to use. The record button stays hidden until the screen calls
        /// <see cref="ShowRecordButton"/>.
        /// </param>
        /// <param name="onFailed">
        /// Called when there is no microphone, or it captured nothing. The record button shows
        /// again by then.
        /// </param>
        public RecordingControl(
            GameObject recordButton,
            Button stopButton,
            Image countdown,
            GameObject[] shownWhileRecording,
            Action onRecorded,
            Action onFailed
        )
        {
            this.recordButton = recordButton;
            this.stopButton = stopButton;
            this.countdown = countdown;
            this.shownWhileRecording = shownWhileRecording;
            this.onRecorded = onRecorded;
            this.onFailed = onFailed;
        }

        /// <summary>True from the tap on the record button, before the microphone runs.</summary>
        public bool IsRecording { get; private set; }

        /// <summary>How long to record for, so that there is time to read the text aloud.</summary>
        public static float SecondsToRead(string text)
        {
            return Mathf.Min(
                text.Length * Const.SEC_PER_CHAR + Const.EXTRA_TIME,
                Const.MAX_REC_TIME
            );
        }

        public void Begin(float seconds)
        {
            length = seconds;
            timeLeft = seconds;
            isCountingDown = false;
            IsRecording = true;

            countdown.fillAmount = 1f;
            recordButton.SetActive(false);
            ShowRecordingObjects(true);
            SetStoppable(false);

            // Last, because a missing microphone calls Fail straight away.
            AudioManager
                .GetManager()
                .StartRecording(
                    Mathf.CeilToInt(seconds) + SpareSeconds,
                    onFailed: Fail,
                    onStarted: () =>
                    {
                        isCountingDown = true;
                        SetStoppable(true);
                    }
                );
        }

        public void Tick()
        {
            if (!isCountingDown)
            {
                return;
            }

            timeLeft -= Time.deltaTime;
            countdown.fillAmount = timeLeft / length;

            if (timeLeft <= 0)
            {
                Stop();
            }
        }

        /// <summary>Ends the recording and keeps the audio. Does nothing if none is running.</summary>
        public void Stop()
        {
            if (!IsRecording)
            {
                return;
            }

            if (!AudioManager.GetManager().FinishRecording())
            {
                Fail();
                return;
            }

            End();
            onRecorded();
        }

        /// <summary>Ends the recording and drops the audio. Does nothing if none is running.</summary>
        public void Cancel()
        {
            if (!IsRecording)
            {
                return;
            }

            End();
            ShowRecordButton();

            // Already destroyed when this runs because the app is quitting.
            AudioManager audioManager = AudioManager.GetManager();
            if (audioManager != null)
            {
                audioManager.CancelRecording();
            }
        }

        public void ShowRecordButton()
        {
            recordButton.SetActive(true);
        }

        private void Fail()
        {
            End();
            ShowRecordButton();
            onFailed();
        }

        private void End()
        {
            IsRecording = false;
            isCountingDown = false;
            ShowRecordingObjects(false);
        }

        // Until the microphone runs there is nothing to keep.
        private void SetStoppable(bool canStop)
        {
            if (stopButton != null)
            {
                stopButton.interactable = canStop;
            }
        }

        private void ShowRecordingObjects(bool show)
        {
            foreach (GameObject item in shownWhileRecording)
            {
                item.SetActive(show);
            }
        }
    }
}
