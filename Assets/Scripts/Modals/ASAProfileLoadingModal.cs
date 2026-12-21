using System.Collections;
using SaySuomi.Navigation;
using SaySuomi.Networking;
using SaySuomi.Screens;
using SaySuomi.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SaySuomi.Modals
{
    /// <summary>
    /// Shown while the profile loads or the level changes. It can only be left after a failure.
    ///
    /// Call <see cref="ShowLoading"/> when the request starts, then <see cref="Close"/> or
    /// <see cref="ShowFailed"/> once the server has answered.
    /// </summary>
    public sealed class ASAProfileLoadingModal : LoadingModal
    {
        // Long enough for the tab slide and the modal to finish, so a fast reply cuts neither short.
        private const float MinSeconds = 0.5f;

        [Tooltip("Shown only after a failed request.")]
        [SerializeField]
        private TextMeshProUGUI errorText;

        [Tooltip("Shown only after a failed request.")]
        [SerializeField]
        private Button backButton;

        private LocalizedTextHelper errorLabel;

        private float openedAt;

        protected override void Bind()
        {
            errorLabel = new LocalizedTextHelper(errorText);
            ButtonWiring.Replace(backButton, () => Navigator.GetManager().Back());
        }

        private void OnDisable()
        {
            errorLabel?.ClearText();
        }

        /// <summary>Opens the modal, or keeps it open when one request follows another.</summary>
        public void ShowLoading()
        {
            Navigator navigator = Navigator.GetManager();
            if (!navigator.IsOpen(this))
            {
                openedAt = Time.unscaledTime;
            }

            Dismissible = false;
            ShowIcon(true);
            errorText.gameObject.SetActive(false);
            backButton.gameObject.SetActive(false);
            navigator.Open(this);
        }

        /// <summary>Waits until the modal has been open long enough to close or change.</summary>
        public IEnumerator WaitForMinimumTime()
        {
            while (Time.unscaledTime - openedAt < MinSeconds)
            {
                yield return null;
            }
        }

        public void Close()
        {
            Dismissible = true;
            Navigator.GetManager().Back();
        }

        /// <summary>Shows what went wrong, and lets the learner close the modal.</summary>
        public void ShowFailed(ServerError error)
        {
            Dismissible = true;
            ShowIcon(false);
            errorText.gameObject.SetActive(true);
            backButton.gameObject.SetActive(true);
            ServerNotices.Show(errorLabel, error);
        }
    }
}
