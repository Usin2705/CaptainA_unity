using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SaySuomi.Modals
{
    /// <summary>
    /// One feedback question: a title, the five ratings and an optional comment. It sits on the
    /// FeedbackQuestion prefab, which assigns its own parts, so a screen only refers to the
    /// question as a whole.
    /// </summary>
    public sealed class FeedbackQuestion : MonoBehaviour
    {
        [Tooltip("Each toggle needs a RatingOption.")]
        [SerializeField]
        private ToggleGroup ratings;

        [SerializeField]
        private TMP_InputField comment;

        private Toggle[] toggles;

        /// <summary>Raised when the rating or the comment changes.</summary>
        public event Action Changed;

        public ToggleGroup Ratings => ratings;

        public TMP_InputField Comment => comment;

        public bool HasRating => SelectedToggle != null;

        /// <summary>The chosen rating, from 1 to 5, or null if there is none.</summary>
        public int? SelectedRating =>
            HasRating ? SelectedToggle.GetComponent<RatingOption>().Value : null;

        /// <summary>The server needs a rating with every comment, so this cannot be sent.</summary>
        public bool HasUnratedComment => !HasRating && !string.IsNullOrEmpty(comment.text);

        // Not from the ToggleGroup, because it does not know its toggles while it is hidden.
        private Toggle SelectedToggle => Array.Find(Toggles, toggle => toggle.isOn);

        private Toggle[] Toggles => toggles ??= ratings.GetComponentsInChildren<Toggle>(true);

        // Not in Awake, because FeedbackAutoSend.Attach removes every listener from the toggles.
        private void OnEnable()
        {
            foreach (Toggle toggle in Toggles)
            {
                toggle.onValueChanged.AddListener(OnRatingChanged);
            }

            comment.onValueChanged.AddListener(OnCommentChanged);
        }

        private void OnDisable()
        {
            foreach (Toggle toggle in Toggles)
            {
                toggle.onValueChanged.RemoveListener(OnRatingChanged);
            }

            comment.onValueChanged.RemoveListener(OnCommentChanged);
        }

        public void Clear()
        {
            // One by one, because a ToggleGroup does not know its toggles while it is hidden.
            foreach (Toggle toggle in Toggles)
            {
                toggle.isOn = false;
            }

            comment.text = "";
            Changed?.Invoke();
        }

        private void OnRatingChanged(bool isOn)
        {
            Changed?.Invoke();
        }

        private void OnCommentChanged(string text)
        {
            Changed?.Invoke();
        }
    }
}
