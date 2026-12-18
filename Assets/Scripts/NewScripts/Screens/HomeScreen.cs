using SaySuomi.Navigation;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace SaySuomi.Screens
{
    public class HomeScreen : AppScreen
    {
        private const string Content = "Viewport/Content/";
        private const string Features = Content + "Features/";

        public override bool IsTabRoot => true;

        protected override void Bind()
        {
            Wire(Content + "ProfileButton", OpenTab<ASAProfileScreen>);
            Wire(Features + "ASAFeature/Button", OpenTab<ASATaskListScreen>);
            Wire(Features + "FreestyleFeature/Button", () => OpenInPractice<FreestyleScreen>());
            Wire(Features + "FlashcardsFeature/Button", () => OpenInPractice<FlashcardsScreen>());
            Wire(
                Features + "NumberGameFeature/Button",
                () => OpenInPractice<NumberGameScreen>().SetTaskType(NGTaskType.EASY)
            );
        }

        private void Wire(string path, UnityAction handler)
        {
            Transform child = transform.Find(path);
            if (child == null || !child.TryGetComponent(out Button button))
            {
                return;
            }

            ButtonWiring.Replace(button, handler);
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
