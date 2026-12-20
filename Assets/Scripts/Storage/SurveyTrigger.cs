using System;
using SaySuomi.Utils;
using UnityEngine;

namespace SaySuomi.Storage
{
    /// <summary>Asks for the survey at regular intervals until the learner has done it.</summary>
    public static class SurveyTrigger
    {
        /// <summary>Raised when it is time to show the survey.</summary>
        public static event Action Due;

        /// <summary>Counts a scored pronunciation recording.</summary>
        internal static void CountRecording()
        {
            Count(Const.PREF_RECORD_NUMBER, Const.SURVEY_TRIGGER);
        }

        /// <summary>Counts a graded flashcard.</summary>
        internal static void CountFlashcard()
        {
            Count(Const.PREF_FLASHCARD_NUMBER, Const.SURVEY_TRIGGER_FLASH_CARD);
        }

        private static void Count(string counterKey, int interval)
        {
            int count = PlayerPrefs.GetInt(counterKey, 0) + 1;
            PlayerPrefs.SetInt(counterKey, count);
            PlayerPrefs.Save();

            bool isDone = PlayerPrefs.HasKey(Const.PREF_SURVEY_V1_DONE);
            if (!isDone && count % interval == 0)
            {
                Due?.Invoke();
            }
        }
    }
}
