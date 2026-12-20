using UnityEngine;
using UnityEngine.UI;

namespace SaySuomi.Screens
{
    /// <summary>
    /// The objects of the Recorder prefab, which looks the same on every screen that records.
    /// <see cref="RecordingControl"/> switches between its record button and its countdown.
    /// </summary>
    public sealed class Recorder : MonoBehaviour
    {
        [SerializeField]
        private Button recordButton;

        [Tooltip("Holds the ring and the stop button. Replaces the record button while recording.")]
        [SerializeField]
        private GameObject countdown;

        [Tooltip("Empties as the recording time runs out.")]
        [SerializeField]
        private Image ring;

        [SerializeField]
        private Button stopButton;

        public Button RecordButton => recordButton;

        public GameObject Countdown => countdown;

        public Image Ring => ring;

        public Button StopButton => stopButton;
    }
}
