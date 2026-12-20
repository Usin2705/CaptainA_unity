using SaySuomi.Managers;
using SaySuomi.Navigation;
using UnityEngine;
using UnityEngine.UI;

namespace SaySuomi.Modals
{
    /// <summary>
    /// Asks one <see cref="FeedbackQuestion"/>, and sends the answer.
    ///
    /// Several screens have their own, so refer to it with a field. Navigator.Get cannot tell them
    /// apart.
    /// </summary>
    public sealed class FeedbackModal : ModalScreen
    {
        [SerializeField]
        private FeedbackQuestion question;

        [SerializeField]
        private Button backButton;

        [Tooltip("Stays disabled until there is a rating.")]
        [SerializeField]
        private Button sendButton;

        private string feedbackType;

        protected override void Bind()
        {
            // Added rather than set, because the owning screen may have added its own already.
            OnDiscard += question.Clear;

            ButtonWiring.Replace(backButton, () => Navigator.GetManager().Back());
            ButtonWiring.Replace(sendButton, Send);

            question.Changed += UpdateSendButton;
            UpdateSendButton();
        }

        /// <summary>Opens the modal.</summary>
        /// <param name="type">The server's name for what the question is about.</param>
        public void Show(string type)
        {
            feedbackType = type;
            Navigator.GetManager().Open(this);
        }

        private void UpdateSendButton()
        {
            sendButton.interactable = question.HasRating;
        }

        private void Send()
        {
            // Runs on NetworkManager, because closing this modal would stop it. Send is only enabled
            // once there is a rating.
            NetworkManager network = NetworkManager.GetManager();
            network.StartCoroutine(
                network.SendFeedback(
                    feedbackType,
                    question.SelectedRating.Value,
                    question.Comment.text
                )
            );

            // OnDiscard clears the question.
            Navigator.GetManager().Back();
        }
    }
}
