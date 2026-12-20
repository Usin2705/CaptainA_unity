using SaySuomi.Managers;
using SaySuomi.Navigation;
using SaySuomi.Screens;
using SaySuomi.Storage;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SaySuomi.Modals
{
    /// <summary>
    /// Confirms and runs the deletion of the learner's data, so nobody has to handle requests by
    /// hand. Cancelling returns to the settings. After a deletion the only way on is Home, because
    /// there is no account left to show.
    /// </summary>
    public sealed class ProfileDeleteModal : ModalScreen
    {
        [SerializeField]
        private TextMeshProUGUI statusText;

        [Tooltip("Hidden after the deletion.")]
        [SerializeField]
        private Button confirmButton;

        [Tooltip("Cancels before the deletion, and works as OK after it.")]
        [SerializeField]
        private Button cancelButton;

        [Tooltip("Shown on the cancel button before the deletion.")]
        [SerializeField]
        private TextMeshProUGUI cancelLabel;

        [Tooltip("Shown on the cancel button after the deletion.")]
        [SerializeField]
        private TextMeshProUGUI okLabel;

        private LocalizedTextHelper statusLabel;

        protected override void Bind()
        {
            statusLabel = new LocalizedTextHelper(statusText);
            ButtonWiring.Replace(confirmButton, DeleteData);
            ButtonWiring.Replace(cancelButton, () => Navigator.GetManager().Back());
        }

        // The last deletion may have left the modal in its finished state.
        private void OnEnable()
        {
            statusLabel.SetText(ProfileNotices.DeleteWarning());
            SetDeleted(false);
            SetWaiting(false);
        }

        private void OnDisable()
        {
            statusLabel?.ClearText();
        }

        public override bool HandleBack()
        {
            bool hasAccount = !string.IsNullOrEmpty(ASAUser.Guid);
            if (hasAccount)
            {
                return false;
            }

            Navigator navigator = Navigator.GetManager();
            navigator.SelectTab(navigator.Get<HomeScreen>());
            return true;
        }

        private void DeleteData()
        {
            SetWaiting(true);
            statusLabel.SetText(ProfileNotices.Deleting());
            StartCoroutine(NetworkManager.GetManager().DeleteUser(ShowDeleted));
        }

        // An unconfirmed deletion is not an error for the learner: their data is gone from the
        // device, and NetworkManager retries the server at every launch.
        private void ShowDeleted(bool isConfirmed)
        {
            SetWaiting(false);
            SetDeleted(true);
            statusLabel.SetText(
                isConfirmed ? ProfileNotices.DeleteConfirmed() : ProfileNotices.DeleteReceived()
            );
        }

        // Both buttons are off while waiting, because a second tap would send a second deletion.
        private void SetWaiting(bool isWaiting)
        {
            Dismissible = !isWaiting;
            confirmButton.interactable = !isWaiting;
            cancelButton.interactable = !isWaiting;
        }

        private void SetDeleted(bool isDeleted)
        {
            confirmButton.gameObject.SetActive(!isDeleted);
            cancelLabel.gameObject.SetActive(!isDeleted);
            okLabel.gameObject.SetActive(isDeleted);
        }
    }
}
