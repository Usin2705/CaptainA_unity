using SaySuomi.CoreTypes;
using SaySuomi.Modals;
using SaySuomi.Navigation;
using SaySuomi.Utils;
using UnityEngine;
using UnityEngine.UI;

namespace SaySuomi.Screens
{
    public class HomeScreen : AppScreen
    {
        [Header("Buttons")]
        [SerializeField]
        private Button profileButton;

        [Tooltip("Opens the Advanced tab.")]
        [SerializeField]
        private Button assessmentButton;

        [SerializeField]
        private Button freestyleButton;

        [SerializeField]
        private Button flashcardsButton;

        [SerializeField]
        private Button numberGameButton;

        [Tooltip(
            "Opens the About screen. Keep this last on the screen, below any feature added later."
        )]
        [SerializeField]
        private Button aboutButton;

        public override bool IsTabRoot => true;

        protected override void Bind()
        {
            ButtonWiring.Replace(profileButton, OpenTab<ASAProfileScreen>);
            ButtonWiring.Replace(assessmentButton, OpenTab<ASATaskListScreen>);
            ButtonWiring.Replace(freestyleButton, () => OpenInPractice<FreestyleScreen>());
            ButtonWiring.Replace(flashcardsButton, () => OpenInPractice<FlashcardsScreen>());
            ButtonWiring.Replace(
                numberGameButton,
                () => OpenInPractice<NumberGameScreen>().SetTaskType(NGTaskType.EASY)
            );
            ButtonWiring.Replace(aboutButton, () => Navigator.GetManager().Push<AboutScreen>());
        }

        private void OnEnable()
        {
            if (PlayerPrefs.GetInt(Const.PREF_SEEN_VERSION, 0) < Const.APP_VERSION)
            {
                InstructionModal.Show(
                    Const.PREF_SEEN_VERSION,
                    Const.NEW_VERSION_TEXT,
                    Const.APP_VERSION
                );
            }
        }

        // These screens are tabs, so this selects them as the tab bar does and the bar follows.
        // Navigator is looked up on click because Bind runs in Awake, before Navigator exists.
        private static void OpenTab<T>()
            where T : AppScreen
        {
            Navigator navigator = Navigator.GetManager();
            navigator.SelectTab(navigator.Get<T>());
        }

        // Opens the screen above the Practice tab, as its button there does, so the tab bar
        // moves to Practice and back returns there rather than to Home.
        private static T OpenInPractice<T>()
            where T : AppScreen
        {
            Navigator navigator = Navigator.GetManager();
            return navigator.PushOnTab<T>(navigator.Get<PracticeScreen>());
        }
    }
}
