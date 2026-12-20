using System;
using SaySuomi.Navigation;
using SaySuomi.Screens;
using UnityEngine;
using UnityEngine.UI;

namespace SaySuomi.Modals
{
    /// <summary>
    /// The consent sheet. <see cref="ASAOnboarding"/> opens it, and decides where accepting or
    /// leaving it leads.
    /// </summary>
    public sealed class ASAConsentModal : ModalScreen
    {
        private const string PrivacyNoticeUrl =
            "https://www.helsinki.fi/en/projects/digitala-action/about/privacy-notice";

        [SerializeField]
        private Button acceptButton;

        [SerializeField]
        private Button refuseButton;

        [SerializeField]
        private Button privacyNoticeButton;

        [Tooltip("The accept button stays disabled until this is ticked.")]
        [SerializeField]
        private Toggle consentReadToggle;

        /// <summary>Raised when the learner accepts. The modal is still open then.</summary>
        public event Action Accepted;

        protected override void Bind()
        {
            ButtonWiring.Replace(acceptButton, () => Accepted?.Invoke());
            ButtonWiring.Replace(refuseButton, () => Navigator.GetManager().Back());
            ButtonWiring.Replace(privacyNoticeButton, () => Application.OpenURL(PrivacyNoticeUrl));

            // Consent only counts if the learner has confirmed reading the notice, so they cannot
            // give it by tapping the main button out of habit.
            consentReadToggle.onValueChanged.AddListener(isOn => acceptButton.interactable = isOn);
        }

        // The box would otherwise still be ticked from the last time, and the learner could consent
        // without seeing the notice again.
        private void OnEnable()
        {
            consentReadToggle.isOn = false;
            acceptButton.interactable = false;
        }
    }
}
