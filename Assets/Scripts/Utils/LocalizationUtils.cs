using TMPro;
using UnityEngine;
using UnityEngine.Localization;

namespace SaySuomi.Utils
{
    /// <summary>
    /// Helper class for localizing UI text components.
    /// </summary>
    public class LocalizedTextHelper
    {
        private LocalizedString currentString;
        public TextMeshProUGUI textComponent;

        public LocalizedTextHelper(TextMeshProUGUI targetString)
        {
            textComponent = targetString;
        }

        public void SetText(LocalizedString newString)
        {
            // Remove listener from previous run
            if (currentString != null)
            {
                currentString.StringChanged -= UpdateText;
            }

            currentString = newString;

            if (currentString != null)
            {
                currentString.StringChanged += UpdateText;
                currentString.RefreshString();
            }
        }

        /// <summary>Shows text that is not in a table, and that a language change leaves as it is.</summary>
        public void SetPlainText(string text)
        {
            ClearText();
            UpdateText(text);
        }

        private void UpdateText(string localizedText)
        {
            if (textComponent != null)
            {
                textComponent.text = localizedText;
            }
        }

        /// <summary>Stops following language changes. The label keeps what it shows.</summary>
        public void ClearText()
        {
            if (currentString != null)
            {
                currentString.StringChanged -= UpdateText;
                currentString = null;
            }
        }
    }
}
