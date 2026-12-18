using UnityEngine;

namespace SaySuomi.Performance
{
    /// <summary>Sets the frame rate, because Unity limits mobile apps to 30 fps by default.</summary>
    internal static class FrameRate
    {
        // An upper limit, not a guarantee. The phone runs the app no faster than its display
        // refreshes, and battery saver, Low Power Mode, a 60 Hz display setting or heat can
        // lower the rate further.
        private const int TargetFps = 120;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Apply()
        {
            Application.targetFrameRate = TargetFps;
        }
    }
}
