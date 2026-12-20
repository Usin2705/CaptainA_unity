using UnityEngine;

namespace SaySuomi.Modals
{
    /// <summary>One of the five ratings in a <see cref="FeedbackQuestion"/>. Sits on its toggle.</summary>
    public sealed class RatingOption : MonoBehaviour
    {
        [Tooltip("Sent to the server.")]
        [Range(1, 5)]
        [SerializeField]
        private int value = 1;

        public int Value => value;
    }
}
