using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using SaySuomi.Diagnostics;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.ResourceManagement.AsyncOperations;
using Debug = UnityEngine.Debug;

namespace SaySuomi.Performance
{
    /// <summary>
    /// Draws the characters the app shows into its fonts at launch, one font per frame. The
    /// fonts start empty in a build, and TextMeshPro otherwise draws each character the first
    /// time it appears, which makes a screen stutter the first time it opens.
    /// </summary>
    public sealed class FontWarmup : MonoBehaviour
    {
        // Finnish text, the flashcards included, appears whatever the language, so these are
        // drawn for every language on top of printable ASCII.
        private const string ExtraCharacters = "ÅÄÖåäöÉéÜüŠšŽž€°–—…‘’“”«»•·×";

        private List<TMP_FontAsset> fonts;

        private void Start()
        {
            fonts = FindFonts();
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
            StartCoroutine(Warm(LocalizationSettings.SelectedLocale));
        }

        private void OnDestroy()
        {
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateAtLaunch()
        {
            // The Editor saves what is drawn into the font assets, which would change them on
            // disk, and a stutter there does not matter.
            if (Application.isEditor)
            {
                return;
            }

            var host = new GameObject(nameof(FontWarmup));
            DontDestroyOnLoad(host);
            host.AddComponent<FontWarmup>();
        }

        /// <summary>
        /// Every font the scene's text uses, most used first, with the fonts its bold and italic
        /// text switches to.
        /// </summary>
        private static List<TMP_FontAsset> FindFonts()
        {
            var uses = new Dictionary<TMP_FontAsset, int>();
            foreach (TMP_Text text in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include))
            {
                if (text.font != null)
                {
                    uses[text.font] = uses.GetValueOrDefault(text.font) + 1;
                }
            }

            List<TMP_FontAsset> found = uses.OrderByDescending(use => use.Value)
                .Select(use => use.Key)
                .ToList();

            foreach (TMP_FontAsset font in found.ToArray())
            {
                foreach (
                    TMP_FontWeightPair pair in font.fontWeightTable ?? new TMP_FontWeightPair[0]
                )
                {
                    AddOnce(found, pair.regularTypeface);
                    AddOnce(found, pair.italicTypeface);
                }
            }

            AddOnce(found, TMP_Settings.defaultFontAsset);
            return found;
        }

        private static void AddOnce(List<TMP_FontAsset> fonts, TMP_FontAsset font)
        {
            if (font != null && !fonts.Contains(font))
            {
                fonts.Add(font);
            }
        }

        /// <summary>Printable ASCII, the extra characters, and every string in the locale.</summary>
        private static IEnumerator CollectCharacters(Locale locale, HashSet<char> characters)
        {
            for (char c = ' '; c <= '~'; c++)
            {
                characters.Add(c);
            }
            characters.UnionWith(ExtraCharacters);

            AsyncOperationHandle<IList<StringTable>> tables =
                LocalizationSettings.StringDatabase.GetAllTables(locale);
            yield return tables;

            if (tables.Status != AsyncOperationStatus.Succeeded)
            {
                yield break;
            }

            foreach (StringTable table in tables.Result)
            {
                foreach (StringTableEntry entry in table.Values)
                {
                    if (entry.Value != null)
                    {
                        characters.UnionWith(entry.Value);
                    }
                }
            }
        }

        /// <summary>
        /// Adds the characters to the font, and those it does not have to its fallback fonts in
        /// order, as TextMeshPro looks for them there. Returns the characters none of them has.
        /// </summary>
        private static string AddCharacters(TMP_FontAsset font, string characters, int depth = 0)
        {
            // The depth guards against fallback fonts that list each other.
            if (
                font == null
                || string.IsNullOrEmpty(characters)
                || font.atlasPopulationMode == AtlasPopulationMode.Static
                || depth > 4
            )
            {
                return characters;
            }

            font.TryAddCharacters(characters, out string missing);

            foreach (
                TMP_FontAsset fallback in font.fallbackFontAssetTable ?? new List<TMP_FontAsset>()
            )
            {
                missing = AddCharacters(fallback, missing, depth + 1);
            }

            return missing;
        }

        private void OnLocaleChanged(Locale locale)
        {
            StopAllCoroutines();
            StartCoroutine(Warm(locale));
        }

        private IEnumerator Warm(Locale locale)
        {
            var characters = new HashSet<char>();
            yield return CollectCharacters(locale, characters);
            string text = new string(characters.ToArray());

            var timer = new Stopwatch();
            foreach (TMP_FontAsset font in fonts)
            {
                timer.Start();
                AddCharacters(font, text);
                timer.Stop();

                // One font per frame, so launch does not freeze while this runs.
                yield return null;
            }

            if (Debug.isDebugBuild)
            {
                string language = locale != null ? locale.Identifier.Code : "no language";
                Log.Info(
                    nameof(FontWarmup),
                    $"{text.Length} characters in {fonts.Count} fonts "
                        + $"for {language}, {timer.ElapsedMilliseconds} ms."
                );
            }
        }
    }
}
