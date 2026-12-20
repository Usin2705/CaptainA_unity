// Left out of release builds entirely, rather than switched off at launch.
#if UNITY_EDITOR || DEVELOPMENT_BUILD

using UnityEngine;
using UnityEngine.UI;

namespace SaySuomi.Diagnostics
{
    /// <summary>
    /// Shows the frame rate and the slowest frame in the top right corner, in the Editor and in
    /// development builds only. Release builds do not contain this class.
    /// </summary>
    public sealed class FpsCounter : MonoBehaviour
    {
        private const float RefreshSeconds = 0.5f;
        private const int FontSize = 26;
        private const float Margin = 12f;
        private const string MonospacedFont = "RobotoMono-Regular";
        private const string BuiltInFont = "LegacyRuntime.ttf";

        // The same as the main canvas, so the text is the same size relative to the app.
        private static readonly Vector2 ReferenceResolution = new Vector2(900, 1600);

        private Text label;
        private Rect fittedSafeArea;
        private int frames;
        private float elapsed;
        private float slowestFrame;

        private void Awake()
        {
            // Its own canvas, so the text changing does not rebuild the app's canvas. It has no
            // GraphicRaycaster, so taps pass through to the app.
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;

            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.matchWidthOrHeight = 1f;

            var labelObject = new GameObject("Label", typeof(RectTransform));
            labelObject.transform.SetParent(transform, false);

            label = labelObject.AddComponent<Text>();
            label.font = FindFont();
            label.fontSize = FontSize;
            label.fontStyle = FontStyle.Bold;
            label.color = Color.white;
            label.alignment = TextAnchor.UpperRight;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;

            // Readable on both the light screens and the dark modals.
            Outline outline = labelObject.AddComponent<Outline>();
            outline.effectColor = Color.black;
            outline.effectDistance = new Vector2(2f, -2f);

            FitSafeArea();
        }

        private void Update()
        {
            float delta = Time.unscaledDeltaTime;
            frames++;
            elapsed += delta;
            slowestFrame = Mathf.Max(slowestFrame, delta);

            if (elapsed < RefreshSeconds)
            {
                return;
            }

            label.text =
                $"{Mathf.RoundToInt(frames / elapsed)} fps\n"
                + $"slowest {Mathf.RoundToInt(slowestFrame * 1000f)} ms";

            frames = 0;
            elapsed = 0f;
            slowestFrame = 0f;

            // Here rather than every frame, as the safe area only changes on rotation.
            FitSafeArea();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateInDevelopment()
        {
            var host = new GameObject(nameof(FpsCounter));
            DontDestroyOnLoad(host);
            host.AddComponent<FpsCounter>();
        }

        /// <summary>
        /// The monospaced font, so the numbers keep their width, or the built-in font if it is not
        /// loaded.
        /// </summary>
        private static Font FindFont()
        {
            // Only looks at fonts the scene has already loaded. Putting the font in a Resources
            // folder would load it by name, but also add it to release builds.
            foreach (Font font in Resources.FindObjectsOfTypeAll<Font>())
            {
                if (font.name == MonospacedFont)
                {
                    return font;
                }
            }

            return Resources.GetBuiltinResource<Font>(BuiltInFont);
        }

        /// <summary>Keeps the text clear of the notch and the rounded corners.</summary>
        private void FitSafeArea()
        {
            Rect safeArea = Screen.safeArea;
            if (safeArea == fittedSafeArea || Screen.width == 0 || Screen.height == 0)
            {
                return;
            }

            fittedSafeArea = safeArea;
            var screenSize = new Vector2(Screen.width, Screen.height);

            RectTransform rect = label.rectTransform;
            rect.anchorMin = safeArea.min / screenSize;
            rect.anchorMax = safeArea.max / screenSize;
            rect.offsetMin = new Vector2(Margin, Margin);
            rect.offsetMax = new Vector2(-Margin, -Margin);
        }
    }
}
#endif
