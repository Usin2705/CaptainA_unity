using System;
using System.Linq;
using SaySuomi.Navigation;
using SaySuomi.Networking;
using SaySuomi.Screens;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SaySuomi.Modals
{
    /// <summary>
    /// The background form. It keeps its answers when it closes, so a learner who goes back does
    /// not have to fill it in again.
    ///
    /// After <see cref="Submitted"/>, <see cref="ASAOnboarding"/> calls <see cref="ShowSending"/>
    /// when the request starts, then <see cref="Close"/> or <see cref="ShowFailed"/> once the server
    /// has answered.
    /// </summary>
    public sealed class BackgroundFormModal : ModalScreen
    {
        [Tooltip("Returns to the consent sheet.")]
        [SerializeField]
        private Button backButton;

        [Tooltip("Each toggle needs an OptionRow.")]
        [SerializeField]
        private ToggleGroup genderOptions;

        [Tooltip("Each toggle needs an OptionRow.")]
        [SerializeField]
        private ToggleGroup ageOptions;

        [Tooltip("Each toggle needs an OptionRow.")]
        [SerializeField]
        private ToggleGroup selfAssessmentOptions;

        [SerializeField]
        private TMP_InputField motherTongueField;

        [Tooltip("Optional: the learner may leave this blank.")]
        [SerializeField]
        private TMP_InputField otherLanguagesField;

        [SerializeField]
        private TextMeshProUGUI errorText;

        [SerializeField]
        private Button sendButton;

        private ToggleGroup[] requiredOptions;
        private FormError error;
        private bool isSending;

        /// <summary>Raised with the answers when the learner sends the form.</summary>
        public event Action<BackgroundFormData> Submitted;

        protected override void Bind()
        {
            error = new FormError(errorText, this);

            ButtonWiring.Replace(backButton, () => Navigator.GetManager().Back());
            ButtonWiring.Replace(sendButton, () => Submitted?.Invoke(ReadAnswers()));

            requiredOptions = new[] { genderOptions, ageOptions, selfAssessmentOptions };
            foreach (ToggleGroup options in requiredOptions)
            {
                foreach (Toggle toggle in options.GetComponentsInChildren<Toggle>(true))
                {
                    toggle.onValueChanged.AddListener(_ => UpdateSendButton());
                }
            }

            motherTongueField.onValueChanged.AddListener(_ => UpdateSendButton());
        }

        private void OnEnable()
        {
            error.Hide();
            UpdateSendButton();
        }

        private void OnDisable()
        {
            error?.Hide();
        }

        /// <summary>Keeps the form open until the server answers.</summary>
        public void ShowSending()
        {
            SetSending(true);
            error.FadeOut();
        }

        /// <summary>Shows what went wrong, and lets the learner send again or go back.</summary>
        public void ShowFailed(ServerError reason)
        {
            SetSending(false);

            // The type tells a bug report what went wrong.
            bool hasType = !string.IsNullOrEmpty(reason.Type);
            error.Show(hasType ? $"{reason.Message}\n({reason.Type})" : reason.Message);
        }

        public void Close()
        {
            SetSending(false);
            Navigator.GetManager().Back();
        }

        // Asks the toggles, because a ToggleGroup does not know them while the form is hidden.
        private static bool HasAnswer(ToggleGroup options)
        {
            return Array.Exists(
                options.GetComponentsInChildren<Toggle>(true),
                toggle => toggle.isOn
            );
        }

        private static string SelectedValue(ToggleGroup options)
        {
            return options.ActiveToggles().First().GetComponent<OptionRow>().Value;
        }

        // Send is only enabled once every required question has an answer.
        private BackgroundFormData ReadAnswers()
        {
            return new BackgroundFormData
            {
                Gender = SelectedValue(genderOptions),
                AgeGroup = SelectedValue(ageOptions),
                NativeLanguages = motherTongueField.text,
                OtherLanguages = otherLanguagesField.text.Trim(),
                FinnishSelfAssessment = SelectedValue(selfAssessmentOptions),
            };
        }

        // Back waits too, because leaving now would reveal the task list behind the learner when
        // the server answers.
        private void SetSending(bool sending)
        {
            isSending = sending;
            Dismissible = !sending;
            UpdateSendButton();
        }

        // The answers can change while the form is sending, which must not enable Send again.
        private void UpdateSendButton()
        {
            sendButton.interactable = !isSending && HasRequiredAnswers();
        }

        // Every question except other languages needs an answer.
        private bool HasRequiredAnswers()
        {
            return Array.TrueForAll(requiredOptions, HasAnswer)
                && !string.IsNullOrWhiteSpace(motherTongueField.text);
        }
    }
}
