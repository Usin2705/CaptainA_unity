using System;
using SaySuomi.Diagnostics;
using SaySuomi.UserBehaviour;
using UnityEngine;

namespace SaySuomi.Storage
{
    /// <summary>The ASA user's identity, consent and progress, stored in PlayerPrefs.</summary>
    public static class ASAUser
    {
        /// <summary>The <see cref="AssessmentId"/> before any recording has been scored.</summary>
        public const int NoAssessment = -1;

        private const string GuidKey = "UserGuid";
        private const string AppVersionKey = "AppVersion";
        private const string ConsentGivenKey = "ConsentGiven";
        private const string ConsentTimestampKey = "ConsentTimestamp";
        private const string BackgroundCompletedKey = "BackgroundFormCompleted";
        private const string BackgroundTimestampKey = "BackgroundTimestamp";
        private const string AssessmentIdKey = "AssessmentId";
        private const string TasksSentKey = "TasksSent";

        private const string OverallFeedbackAskedAtKey = "pref_overall_feedback_asked_at";

        // Enough for a learner to have tried every task and repeated some, so they have something
        // to say. Asking less often would miss most learners, because few send many more.
        private const int TasksBetweenOverallFeedback = 10;

        // Only older versions of the app wrote these.
        private const string OldFeedbackSentKey = "OverallFeedbackSent";
        private const string OldSecretVerifiedKey = "ASASecretVerified";

        /// <summary>Identifies the user to the server. Empty before consent.</summary>
        public static string Guid => PlayerPrefs.GetString(GuidKey);

        /// <summary>The latest scored recording, which feedback about a result refers to.</summary>
        public static int AssessmentId
        {
            get => PlayerPrefs.GetInt(AssessmentIdKey, NoAssessment);
            set => PlayerPrefs.SetInt(AssessmentIdKey, value);
        }

        /// <summary>How many recordings the server has accepted.</summary>
        public static int TasksSent => PlayerPrefs.GetInt(TasksSentKey);

        /// <summary>
        /// True once the user has given consent and the server has confirmed their background form,
        /// so they have an account.
        /// </summary>
        public static bool IsOnboarded =>
            ConsentGiven == 1 && PlayerPrefs.GetInt(BackgroundCompletedKey) == 1;

        /// <summary>
        /// True once enough tasks have been sent since the user was last asked about the app. It
        /// stays true until they are asked, so it does not matter when it is checked.
        /// </summary>
        public static bool IsOverallFeedbackDue =>
            TasksSent - PlayerPrefs.GetInt(OverallFeedbackAskedAtKey)
            >= TasksBetweenOverallFeedback;

        internal static string AppVersion => PlayerPrefs.GetString(AppVersionKey);

        internal static int ConsentGiven => PlayerPrefs.GetInt(ConsentGivenKey);

        internal static string ConsentTimestamp => PlayerPrefs.GetString(ConsentTimestampKey);

        internal static string BackgroundTimestamp => PlayerPrefs.GetString(BackgroundTimestampKey);

        /// <summary>
        /// Stores a new user with a new guid, just before they are sent to the server. They only
        /// count as onboarded once the server has confirmed them.
        /// </summary>
        internal static void Create(DateTime consentGivenAt, DateTime formSentAt)
        {
            PlayerPrefs.SetString(GuidKey, System.Guid.NewGuid().ToString());
            PlayerPrefs.SetString(AppVersionKey, Application.version);
            PlayerPrefs.SetInt(ConsentGivenKey, 1);
            PlayerPrefs.SetString(ConsentTimestampKey, consentGivenAt.ToString("o"));
            PlayerPrefs.SetInt(BackgroundCompletedKey, 0);
            PlayerPrefs.SetString(BackgroundTimestampKey, formSentAt.ToString("o"));
            PlayerPrefs.Save();
        }

        /// <summary>Records that the server has confirmed the user.</summary>
        internal static void MarkOnboarded()
        {
            PlayerPrefs.SetInt(BackgroundCompletedKey, 1);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Removes the user from this device, so onboarding starts again. Data from the rest of the
        /// app, such as flashcard progress, is kept.
        /// </summary>
        public static void Clear()
        {
            // First, so that no more events are queued for this user.
            UserEvents.Forget();

            PlayerPrefs.DeleteKey(GuidKey);
            PlayerPrefs.DeleteKey(AppVersionKey);
            PlayerPrefs.DeleteKey(ConsentGivenKey);
            PlayerPrefs.DeleteKey(ConsentTimestampKey);
            PlayerPrefs.DeleteKey(BackgroundCompletedKey);
            PlayerPrefs.DeleteKey(BackgroundTimestampKey);
            PlayerPrefs.DeleteKey(AssessmentIdKey);
            PlayerPrefs.DeleteKey(TasksSentKey);
            PlayerPrefs.DeleteKey(OverallFeedbackAskedAtKey);
            PlayerPrefs.DeleteKey(OldFeedbackSentKey);
            PlayerPrefs.DeleteKey(OldSecretVerifiedKey);
            PlayerPrefs.Save();

            Log.Info(nameof(ASAUser), "Local ASA user data cleared.");
        }

        /// <summary>
        /// Creates a guid if none is stored, which can happen if PlayerPrefs were partly cleared
        /// after consent. Only for onboarding: the server rejects a new guid anywhere else.
        /// </summary>
        internal static void EnsureGuid()
        {
            if (string.IsNullOrEmpty(Guid))
            {
                CreateGuid();
            }
        }

        /// <summary>Replaces the user's guid with a new one.</summary>
        internal static void CreateGuid()
        {
            PlayerPrefs.SetString(GuidKey, System.Guid.NewGuid().ToString());
            PlayerPrefs.Save();

            Log.Info("Onboarding", "Created a new guid " + Guid);
        }

        /// <summary>Counts a recording the server has accepted.</summary>
        internal static void CountTask()
        {
            PlayerPrefs.SetInt(TasksSentKey, TasksSent + 1);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Restarts the count to the next <see cref="IsOverallFeedbackDue"/>, whether or not the
        /// user answered.
        /// </summary>
        internal static void MarkOverallFeedbackAsked()
        {
            PlayerPrefs.SetInt(OverallFeedbackAskedAtKey, TasksSent);
            PlayerPrefs.Save();
        }
    }
}
