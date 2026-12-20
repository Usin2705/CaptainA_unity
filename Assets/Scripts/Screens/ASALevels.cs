using System;
using SaySuomi.Utils;

namespace SaySuomi.Screens
{
    /// <summary>
    /// How a learner moves along <see cref="Const.ASA_LEVELS"/>, and how a level is shown.
    /// </summary>
    internal static class ASALevels
    {
        /// <summary>The level as a learner sees it, such as "C1+", or "" without one.</summary>
        public static string DisplayName(string cefrLevel)
        {
            return cefrLevel?.Replace("_plus", "+") ?? "";
        }

        /// <summary>
        /// The level above or below, or null when it cannot be chosen. Going up stops at a
        /// ceiling. Going down never has to be earned, so nobody is stuck at a level that is too
        /// hard.
        /// </summary>
        /// <param name="step">1 to go up, or -1 to go down.</param>
        public static string Step(string cefrLevel, int step)
        {
            int level = IndexOf(cefrLevel);
            int target = level + step;
            bool isAboveCeiling = step > 0 && target > IndexOf(Const.ASA_ADVANCE_CEILING);

            return level >= 0 && target >= 0 && !isAboveCeiling ? Const.ASA_LEVELS[target] : null;
        }

        private static int IndexOf(string cefrLevel)
        {
            return Array.IndexOf(Const.ASA_LEVELS, cefrLevel);
        }
    }
}
