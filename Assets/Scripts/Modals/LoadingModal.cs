using SaySuomi.Navigation;
using UnityEngine;

namespace SaySuomi.Modals
{
    /// <summary>
    /// A popup waiting on the server, with a spinning icon. The spin lives here because the
    /// screen that opened it may be hidden while it waits.
    /// </summary>
    public class LoadingModal : ModalScreen
    {
        private const float DegreesPerSecond = -180f;

        [Tooltip("Spins while the modal waits on the server.")]
        [SerializeField]
        private Transform icon;

        private void Update()
        {
            if (icon.gameObject.activeSelf)
            {
                icon.Rotate(0, 0, DegreesPerSecond * Time.unscaledDeltaTime, Space.Self);
            }
        }

        /// <summary>Shows the spinning icon while waiting, or hides it once there is a reply.</summary>
        protected void ShowIcon(bool isWaiting)
        {
            icon.gameObject.SetActive(isWaiting);
        }
    }
}
