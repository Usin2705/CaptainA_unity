using SaySuomi.Navigation;
using SaySuomi.UserBehaviour;

namespace SaySuomi.Screens
{
    /// <summary>
    /// Starts the user-event session when an ASA tab opens, and ends it when the learner selects
    /// a tab outside the assessment. The task list and the profile are both ASA tabs, so moving
    /// between them keeps the session. See docs/NEW/USER_BEHAVIOUR.md.
    /// </summary>
    internal static class ASASession
    {
        private static Navigator watched;

        /// <summary>
        /// Starts a session unless one is running. Call only once onboarding is complete,
        /// because the server refuses events for a learner it does not know yet.
        /// </summary>
        public static void Start()
        {
            UserEvents.StartSession();
            Watch(Navigator.GetManager());
        }

        // Subscribed here rather than in a Bind, because Bind runs before Navigator exists on
        // screens that are active in the scene.
        private static void Watch(Navigator navigator)
        {
            if (navigator == null || navigator == watched)
            {
                return;
            }

            if (watched != null)
            {
                watched.TabChanged -= OnTabChanged;
            }

            watched = navigator;
            navigator.TabChanged += OnTabChanged;
        }

        // Back on an ASA tab selects Home, so this also ends the session on back.
        private static void OnTabChanged(AppScreen tab)
        {
            if (tab is not (ASATaskListScreen or ASAProfileScreen))
            {
                UserEvents.EndSession();
            }
        }
    }
}
