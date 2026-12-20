using System;
using SaySuomi.Navigation;
using SaySuomi.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SaySuomi.Screens
{
    /// <summary>The part of <see cref="FreestyleScreen"/> where the learner writes a sentence.</summary>
    public sealed class FreestyleInputPanel : MonoBehaviour
    {
        [SerializeField]
        private TMP_InputField input;

        [SerializeField]
        private Button startButton;

        private string Sentence => TextUtils.SantinizeText(input.text).ToLowerInvariant();

        /// <param name="onFocused">Called each time the learner selects the text input.</param>
        /// <param name="onFinished">Called with the cleaned sentence, which is never empty.</param>
        public void Bind(Action onFocused, Action<string> onFinished)
        {
            MissingReferences.Report(this);

            input.characterLimit = Const.MAX_CHAR_ALLOWED;
            input.onValueChanged.AddListener(_ => UpdateStartButton());
            input.onSelect.AddListener(_ => onFocused());

            ButtonWiring.Replace(startButton, () => onFinished(Sentence));
            UpdateStartButton();
        }

        /// <summary>
        /// Returns to the text input and selects it. The last sentence is still there, to correct or
        /// to type over.
        /// </summary>
        public void Show()
        {
            gameObject.SetActive(true);
            input.Select();
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        private void UpdateStartButton()
        {
            startButton.interactable = Sentence != "";
        }
    }
}
