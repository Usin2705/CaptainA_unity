using System;
using SaySuomi.Managers;
using SaySuomi.Utils;
using UnityEngine;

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

        private readonly Recorder recorder;
        private readonly Action onRecorded;
        private readonly Action onFailed;

        private float length;
        private float timeLeft;

        // False until the microphone runs, so that the learner gets the whole countdown to speak.
        private bool isCountingDown;

        /// <param name="onRecorded">
        /// Called when there is audio to use. The record button stays hidden until the screen calls
        /// <see cref="ShowRecordButton"/>.
        /// </param>
        /// <param name="onFailed">
        /// Called when there is no microphone, or it captured nothing. The record button shows
        /// again by then.
        /// </param>
        public RecordingControl(Recorder recorder, Action onRecorded, Action onFailed)
        {
            this.recorder = recorder;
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

            recorder.Ring.fillAmount = 1f;
            recorder.RecordButton.gameObject.SetActive(false);
            recorder.Countdown.SetActive(true);

            // Until the microphone runs there is nothing to keep.
            recorder.StopButton.interactable = false;

            // Last, because a missing microphone calls Fail straight away.
            AudioManager
                .GetManager()
                .StartRecording(
                    Mathf.CeilToInt(seconds) + SpareSeconds,
                    onFailed: Fail,
                    onStarted: () =>
                    {
                        isCountingDown = true;
                        recorder.StopButton.interactable = true;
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
            recorder.Ring.fillAmount = timeLeft / length;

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
            recorder.RecordButton.gameObject.SetActive(true);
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
            recorder.Countdown.SetActive(false);
        }
    }
}
