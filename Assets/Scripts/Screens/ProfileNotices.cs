using System;
using SaySuomi.Networking;
using SaySuomi.Utils;
using UnityEngine.Localization;

namespace SaySuomi.Screens
{
    /// <summary>
    /// Localized text for the profile and its modals, from the "ASAProfilePanel Labels" table.
    ///
    /// Each call returns a new LocalizedString, as in <see cref="ServerNotices"/>.
    /// </summary>
    internal static class ProfileNotices
    {
        // Only used if the server leaves out how many assessments it needs.
        private const int DefaultRequiredAssessments = 3;

        // The server sends ranks up to this one exactly, and rounds the rest up (_RANK_RUNGS in
        // app/utils/ranking.py). Only raise it once the server sends more of them exactly.
        private const int LastExactRank = 3;

        private static readonly Guid Table = new Guid("850ceabc4262bb1acb39b8a91b2fcf93");

        /// <summary>Describes a level in words, or returns null for an unknown level.</summary>
        /// <param name="cefrLevel">One of <see cref="Const.ASA_LEVELS"/>.</param>
        public static LocalizedString LevelDescription(string cefrLevel)
        {
            return cefrLevel switch
            {
                "A1" => Entry(531886071808),
                "A2" => Entry(8894137065472),
                "B1" => Entry(13267697229824),
                "B2" => Entry(13450052984832),
                "C1_plus" => Entry(13467077664768),
                _ => null,
            };
        }

        public static LocalizedString TopPercent(int topPercent, string level) =>
            Entry(16883006922752, topPercent, level);

        public static LocalizedString NoTopPercent() => Entry(19467973255168);

        /// <summary>The label beside the user's position.</summary>
        public static LocalizedString PositionLabel(string level) => Entry(17416568528896, level);

        public static LocalizedString NoPosition(string level) => Entry(19548101238784, level);

        public static LocalizedString DeleteWarning() => Entry(34375829905408);

        public static LocalizedString Deleting() => Entry(34784963289088);

        public static LocalizedString DeleteConfirmed() => Entry(35377484226560);

        public static LocalizedString DeleteReceived() => Entry(36367994281984);

        /// <summary>Shows the learner's position, or nothing when they have none.</summary>
        public static void ShowPosition(LocalizedTextHelper label, ProfileResult profile)
        {
            if (!profile.HasTopRank)
            {
                label.SetPlainText("");
                return;
            }

            int topRank = profile.display.top_rank;

            if (topRank == 1)
            {
                label.SetText(Entry(5902470477864960));
            }
            else if (topRank <= LastExactRank)
            {
                label.SetPlainText($"#{topRank}");
            }
            else
            {
                // Rounded up, so "#5" would claim a place the learner may not have.
                label.SetText(Entry(19380538793984, topRank));
            }
        }

        /// <summary>
        /// Shows why there is no comparison. Each reason has its own text, because only one of them
        /// is something the learner can change.
        /// </summary>
        public static void ShowNoComparison(LocalizedTextHelper label, ProfileResult profile)
        {
            switch (profile.status)
            {
                case ProfileResult.TooFewAssessments:
                    int required =
                        profile.required_assessments > 0
                            ? profile.required_assessments
                            : DefaultRequiredAssessments;
                    label.SetText(Entry(14536994283520, required, profile.current_assessments));
                    break;

                case ProfileResult.CohortTooSmall:
                    label.SetText(Entry(20111354322944));
                    break;

                case ProfileResult.RankUnavailable:
                    label.SetText(Entry(20288265871360));
                    break;

                // A status added to the server later still explains itself.
                case var _ when !string.IsNullOrEmpty(profile.message):
                    label.SetPlainText(profile.message);
                    break;

                default:
                    label.SetText(Entry(20790462472192));
                    break;
            }
        }

        private static LocalizedString Entry(long key, params object[] arguments) =>
            new LocalizedString(Table, key) { Arguments = arguments };
    }
}
