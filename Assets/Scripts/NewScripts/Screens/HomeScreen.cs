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

        protected override void Bind()
        {
            Wire(Content + "ProfileButton", OpenTab<ProfileScreen>);
            Wire(Features + "ASAFeature/Button", OpenTab<AdvancedPracticeScreen>);
            Wire(Features + "FreestyleFeature/Button", OpenTab<PracticeScreen>);
            Wire(Features + "FlashcardsFeature/Button", OpenTab<PracticeScreen>);
            Wire(Features + "NumberGameFeature/Button", OpenTab<PracticeScreen>);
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
    }
}
