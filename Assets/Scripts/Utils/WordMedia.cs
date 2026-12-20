using UnityEngine;

namespace SaySuomi.Utils
{
    /// <summary>Finds the sample audio and the illustration that the app has for a word.</summary>
    public static class WordMedia
    {
        /// <summary>The audio of a Finnish text, or null if there is none.</summary>
        public static AudioClip FindSample(string text)
        {
            string fileName = TextUtils.SantinizeText(text).ToLowerInvariant();

            // A human voice is preferred over a generated one.
            AudioClip natural = Resources.Load<AudioClip>(Const.AUDIO_NATURAL_PATH + fileName);
            return natural != null
                ? natural
                : Resources.Load<AudioClip>(Const.AUDIO_AI_PATH + fileName);
        }

        /// <summary>The illustration with this file name, or null if there is none.</summary>
        public static Sprite FindIllustration(string fileName)
        {
            // Most flashcards have no illustration.
            return string.IsNullOrEmpty(fileName)
                ? null
                : Resources.Load<Sprite>(Const.ILLUSTRATIONS_PATH + fileName.ToLowerInvariant());
        }
    }
}
