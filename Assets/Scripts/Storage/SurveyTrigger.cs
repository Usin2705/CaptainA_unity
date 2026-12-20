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
            int recordings = PlayerPrefs.GetInt(Const.PREF_RECORD_NUMBER, 0) + 1;
            PlayerPrefs.SetInt(Const.PREF_RECORD_NUMBER, recordings);
            PlayerPrefs.Save();

            bool isDone = PlayerPrefs.HasKey(Const.PREF_SURVEY_V1_DONE);
            if (!isDone && recordings % Const.SURVEY_TRIGGER == 0)
            {
                Due?.Invoke();
            }
        }
    }
}
