using System;

namespace SaySuomi.Networking
{
    /// <summary>
    /// The user's level, and how they compare with others at it. Field names match the server's
    /// JSON.
    ///
    /// Check <see cref="HasComparison"/> first: without a comparison, <see cref="status"/> says why.
    /// </summary>
    [Serializable]
    public class ProfileResult
    {
        public const string TooFewAssessments = "USER_ASSESSMENT_DATA_INSUFFICIENT";
        public const string CohortTooSmall = "COHORT_SIZE_TOO_SMALL";
        public const string RankUnavailable = "RANK_UNAVAILABLE";

        // One of Const.ASA_LEVELS. Missing when the status is RankUnavailable.
        public string cefr_level;

        // Never show these two as numbers, because they are more exact than a learner should see.
        // The percentile only fills the level ring and decides whether Advance is offered.
        public float percentile = -1f;
        public int rank;

        public int cohort_size;

        // The only position that may be shown.
        public ProfilePosition display;

        // Only sent when there is no comparison.
        public string status;

        // The server's own wording, for a status the app does not know.
        public string message;

        // Only sent with TooFewAssessments.
        public int current_assessments;
        public int required_assessments;

        /// <summary>False when the server could not compare the user with others.</summary>
        public bool HasComparison => string.IsNullOrEmpty(status) && percentile >= 0f;

        /// <summary>False for the lower half of a cohort, who are shown no position.</summary>
        public bool HasTopPercent => display != null && display.top_percent > 0;

        /// <summary>False for the lower half of a cohort, and past the 100th place.</summary>
        public bool HasTopRank => display != null && display.top_rank > 0;
    }

    /// <summary>
    /// The user's position, rounded by the server so that it never claims too much: 3.4% becomes
    /// "top 5%". Show the numbers as they are, because the server may change its steps.
    /// </summary>
    [Serializable]
    public class ProfilePosition
    {
        // 1, 5, 10, 25 or 50. JsonUtility reads a null as 0.
        public int top_percent;

        // 1, 2, 3, 5, 10, 25, 50 or 100. JsonUtility reads a null as 0.
        public int top_rank;
    }
}
