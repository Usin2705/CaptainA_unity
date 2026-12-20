using SaySuomi.Modals;
using SaySuomi.Navigation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SaySuomi.Screens
{
    public class AboutScreen : AppScreen
    {
        [Tooltip("Shows the app name and version.")]
        [SerializeField]
        private TextMeshProUGUI titleText;

        [SerializeField]
        private Button closeButton;

        [Tooltip("Opens the secret code modal.")]
        [SerializeField]
        private Button secretButton;

        public override ScreenLayer Layer => ScreenLayer.Overlay;

        protected override void Bind()
        {
            titleText.text = $"SaySuomi v{Application.version}";

            ButtonWiring.Replace(closeButton, () => Navigator.GetManager().Back());
            ButtonWiring.Replace(secretButton, () => Navigator.GetManager().Open<SecretModal>());
        }
    }
}
