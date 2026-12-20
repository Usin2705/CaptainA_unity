using SaySuomi.Navigation;
using SaySuomi.Storage;
using SaySuomi.Transitions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SaySuomi.Modals
{
    /// <summary>
    /// The profile's settings: the learner's user ID, and the way to
    /// <see cref="ASAProfileDeleteConfirmModal"/>.
    /// </summary>
    public sealed class ASAProfileSettingsModal : ModalScreen
    {
        private const float CopyFlashSeconds = 0.6f;

        private static readonly Color CopyFlashColor = new Color32(26, 89, 242, 255);

        [SerializeField]
        private Button backButton;

        [Tooltip("Shows the learner's user ID.")]
        [SerializeField]
        private TextMeshProUGUI guidText;

        [Tooltip("On the parent of the user ID text. Copies the ID, like the Copy button.")]
        [SerializeField]
        private Button guidFieldButton;

        [SerializeField]
        private Button guidCopyButton;

        [Tooltip("Opens the delete confirmation modal.")]
        [SerializeField]
        private Button deleteDataButton;

        private TransitionRunner copyFlash;
        private Color guidColor;

        protected override void Bind()
        {
            copyFlash = new TransitionRunner(this);
            guidColor = guidText.color;

            ButtonWiring.Replace(backButton, () => Navigator.GetManager().Back());
            ButtonWiring.Replace(guidFieldButton, CopyGuid);
            ButtonWiring.Replace(guidCopyButton, CopyGuid);
            ButtonWiring.Replace(
                deleteDataButton,
                () => Navigator.GetManager().Open<ASAProfileDeleteConfirmModal>()
            );
        }

        private void OnEnable()
        {
            guidText.text = ASAUser.Guid;
        }

        private void OnDisable()
        {
            // Closing the modal stops the flash, which may be half done.
            copyFlash?.Snap();
        }

        private void CopyGuid()
        {
            GUIUtility.systemCopyBuffer = ASAUser.Guid;

            copyFlash.Play(
                CopyFlashSeconds,
                t => guidText.color = Color.Lerp(CopyFlashColor, guidColor, t * t),
                () => guidText.color = guidColor
            );
        }
    }
}
