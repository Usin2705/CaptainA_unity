using System;
using SaySuomi.Managers;
using SaySuomi.Modals;
using SaySuomi.Navigation;
using SaySuomi.Networking;
using SaySuomi.Storage;
using UnityEngine;

namespace SaySuomi.Screens
{
    /// <summary>
    /// Leads a learner through <see cref="ASAConsentModal"/> and <see cref="ASABackgroundModal"/>,
    /// which they complete before using the assessment. ASATaskListScreen opens whichever is still
    /// owed each time it opens. Going back from the form returns to the consent sheet, and going
    /// back from the sheet leaves the tab.
    /// </summary>
    public class ASAOnboarding : MonoBehaviour
    {
        // Consent not followed by the background form within this time is asked for again.
        private static readonly TimeSpan ConsentLifetime = TimeSpan.FromHours(72);

        private ASAConsentModal consentModal;
        private ASABackgroundModal formModal;

        // When the learner accepted the consent sheet. Stored with the form when it is sent, so an
        // unfinished sign-up leaves nothing on the device.
        private DateTime? consentGivenAt;

        private Action onCompleted;

        /// <summary>True once both forms are done, so the learner has an account on the server.</summary>
        public static bool IsComplete => ASAUser.IsOnboarded;

        /// <summary>
        /// The task list while either form is missing, otherwise null. Screens past the forms
        /// return this as their RedirectTarget, and the task list then opens the missing form.
        /// </summary>
        public static AppScreen TaskListUntilComplete =>
            IsComplete ? null : Navigator.GetManager().Get<ASATaskListScreen>();

        // Duration ignores the sign, so a clock that was set wrong cannot keep the consent valid
        // for years.
        private bool HasPendingConsent =>
            consentGivenAt is DateTime givenAt
            && (DateTime.UtcNow - givenAt).Duration() < ConsentLifetime;

        /// <summary>
        /// Connects the forms. ASATaskListScreen calls this from its own Bind, because Navigator
        /// only sets up screens.
        /// </summary>
        /// <param name="completed">Called once the server confirms the background form.</param>
        public void Bind(Action completed)
        {
            Navigator navigator = Navigator.GetManager();
            onCompleted = completed;

            consentModal = navigator.Get<ASAConsentModal>();
            consentModal.OnBack = LeaveConsentSheet;
            consentModal.Accepted += AcceptConsent;

            formModal = navigator.Get<ASABackgroundModal>();
            formModal.OnBack = LeaveForm;
            formModal.Submitted += SendForm;
        }

        /// <summary>Opens the form the learner still owes. Returns false once both are done.</summary>
        public bool ShowIfNeeded()
        {
            if (IsComplete)
            {
                return false;
            }

            Navigator.GetManager().Open(HasPendingConsent ? formModal : consentModal);
            return true;
        }

        private void AcceptConsent()
        {
            // Before closing the sheet, because LeaveConsentSheet checks it.
            consentGivenAt = DateTime.UtcNow;

            Navigator navigator = Navigator.GetManager();
            navigator.Back();
            navigator.Open(formModal);
        }

        // Runs on every way of closing the sheet: accepting, refusing, back and a tap on the dim.
        // Without consent it goes home, because closing the sheet would reveal the task list.
        private bool LeaveConsentSheet()
        {
            if (HasPendingConsent)
            {
                return false;
            }

            Navigator.GetManager().GoHome();
            return true;
        }

        // Runs on every way of closing the form. Unfinished, it goes back to the consent sheet.
        private bool LeaveForm()
        {
            if (IsComplete)
            {
                return false;
            }

            ReopenConsentSheet();
            return true;
        }

        // Takes the consent back, because refusing on the sheet would otherwise close it as if it
        // had been accepted.
        private void ReopenConsentSheet()
        {
            consentGivenAt = null;
            Navigator.GetManager().PopToRoot();
            ShowIfNeeded();
        }

        private void SendForm(BackgroundFormData form)
        {
            // The form can stay open in the background past the limit.
            if (!HasPendingConsent)
            {
                ReopenConsentSheet();
                return;
            }

            // The request reads the guid, consent and timestamps from here.
            ASAUser.Create(consentGivenAt.Value, DateTime.UtcNow);
            formModal.ShowSending();

            // Runs on this object, which sits on the task list. That stays active under the
            // form, and the form cannot be left while this waits.
            StartCoroutine(NetworkManager.GetManager().CreateUser(form, FinishSending));
        }

        // Only a user the server has confirmed may count as onboarded. With an unknown guid, every
        // assessment would fail, and the forms would never open again to fix it.
        private void FinishSending(bool isCreated)
        {
            if (!isCreated)
            {
                ASAUser.Clear();
                formModal.ShowFailed(NetworkManager.GetManager().LastError);
                return;
            }

            ASAUser.MarkOnboarded();

            // A new sign-up after deleting the account needs its own consent.
            consentGivenAt = null;
            onCompleted?.Invoke();

            // The task list is already open underneath.
            formModal.Close();
        }
    }
}
