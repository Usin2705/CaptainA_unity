using SaySuomi.Utils;
using UnityEngine;

namespace SaySuomi.CoreTypes
{
    /// <summary>
    /// Explains how to pronounce one letter, with pictures of the mouth. Each asset is named after its
    /// letter, because <see cref="Find"/> loads it by name.
    /// </summary>
    [CreateAssetMenu(menuName = "Phoneme Helper", fileName = "Phoneme Helper", order = 1)]
    public class SOPhonemeHelper : ScriptableObject
    {
        public string phoneme;
        public string ipa;

        [TextArea]
        public string instruction;
        public string videoURL;
        public string front_credit;
        public string side_credit;

        [SerializeField]
        public Sprite front_1;

        [SerializeField]
        public Sprite front_2;

        [SerializeField]
        public Sprite side_1;

        [SerializeField]
        public Sprite side_2;

        // One of the three clips in Assets/Animations:
        // - "Fix Interval" switches between the two pictures every 0.75 seconds.
        // - "Long Second" shows the second picture after 0.4 seconds, and keeps it for 1 second.
        // - "PH_None" only shows the first picture.
        [SerializeField]
        public AnimationClip animaClip;

        /// <summary>Loads the explanation of a letter, or returns null if there is none.</summary>
        /// <param name="phoneme">The letter, in upper or lower case.</param>
        public static SOPhonemeHelper Find(string phoneme)
        {
            return Resources.Load<SOPhonemeHelper>(
                Const.PHONE_HELP_PATH + phoneme.ToLowerInvariant()
            );
        }
    }
}
