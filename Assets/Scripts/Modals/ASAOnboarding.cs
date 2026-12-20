using System;
using System.Collections.Generic;
using System.Linq;
using SaySuomi.Managers;
using SaySuomi.Navigation;
using SaySuomi.Networking;
using SaySuomi.Screens;
using SaySuomi.Storage;
using SaySuomi.Transitions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SaySuomi.Modals
{
    /// <summary>
    /// The consent sheet and background form, which a learner completes before using the
    /// assessment. ASATaskListScreen opens whichever is still owed each time it opens. Going back
    /// from the form returns to the consent sheet, and going back from the sheet leaves the tab.
    /// </summary>
    public class ASAOnboarding : MonoBehaviour
    {
        private const float ErrorSeconds = 0.2f;

        // Consent not followed by the background form within this time is asked for again.
        private static readonly TimeSpan ConsentLifetime = TimeSpan.FromHours(72);

        [Header("Consent Modal")]
        [SerializeField]
        private GameObject consentPopUpGO;

        [SerializeField]
        private Button acceptButton;

        [SerializeField]
        private Button refuseButton;

        [Tooltip("Opens the privacy notice.")]
        [SerializeField]
        private Button linkButton;

        // "I have read and understood the Privacy Notice." on the consent sheet.
        // Continue stays disabled until this is ticked, so consent cannot be given by
        // reflex-tapping the primary button.
        [Tooltip("The accept button stays disabled until this is ticked.")]
        [SerializeField]
        private Toggle consentReadToggle;

        [Header("Background Form Modal")]
        [SerializeField]
        private GameObject backgroundPopUpGO;

        [Tooltip("Returns to the consent sheet.")]
        [SerializeField]
        private Button backgroundBackButton;

        [Tooltip("Each toggle needs an OptionValue holding the value sent to the server.")]
        [SerializeField]
        private ToggleGroup genderOptions;

        [Tooltip("Each toggle needs an OptionValue holding the value sent to the server.")]
        [SerializeField]
        private ToggleGroup ageOptions;

        [Tooltip("Each toggle needs an OptionValue holding the value sent to the server.")]
        [SerializeField]
        private ToggleGroup selfAssessmentOptions;

        [SerializeField]
        private TMP_InputField motherTongueOptions;

        // Other languages is now one open-ended field, and unlike the rest of the form it is
        // optional - leaving it blank is a valid answer.
        [Tooltip("Optional: the learner may leave this blank.")]
        [SerializeField]
        private TMP_InputField languageOtherField;

        [SerializeField]
        private TextMeshProUGUI errorMessage;

        [SerializeField]
        private Button sendButton;

        private ModalScreen consentModal;
        private ModalScreen backgroundModal;

        // When Continue was pressed on the consent sheet. Stored with the form when it is sent, so
        // an unfinished sign-up leaves nothing on the device.
        private DateTime? consentGivenAt;

        private ToggleGroup[] requiredOptions;
        private bool isSending;

        // Sets how much room the error takes from the questions above it.
        private LayoutElement errorSpace;
        private TransitionRunner errorTransition;

        private Action onCompleted;

        /// <summary>True once both forms are done, so the learner has an account on the server.</summary>
        public static bool IsComplete =>
            PlayerPrefs.GetInt("ConsentGiven", 0) == 1
            && PlayerPrefs.GetInt("BackgroundFormCompleted", 0) == 1;

        /// <summary>
        /// The task list while either form is missing, otherwise null. Screens past the forms
        /// return this as their RedirectTarget, and the task list then opens the missing form.
        /// </summary>
        public static AppScreen TaskListUntilComplete =>
            IsComplete ? null : Navigator.GetManager().Get<ASATaskListScreen>();

        // Duration ignores the sign, so a clock that was set wrong cannot keep the consent valid
        // for years.
        private bool HasPendingConsent =>
            consentGivenAt is DateTime givenAt
            && (DateTime.UtcNow - givenAt).Duration() < ConsentLifetime;

        /// <summary>
        /// Wires the forms. ASATaskListScreen calls this from its own Bind, because Navigator
        /// only sets up screens.
        /// </summary>
        /// <param name="completed">Called once the server confirms the background form.</param>
        public void Bind(Action completed)
        {
            MissingReferences.Report(this);
            onCompleted = completed;

            ButtonWiring.Replace(acceptButton, AcceptConsent);
            ButtonWiring.Replace(refuseButton, () => Navigator.GetManager().Back());
            ButtonWiring.Replace(linkButton, LinkButtonPressed);
            ButtonWiring.Replace(backgroundBackButton, () => Navigator.GetManager().Back());
            ButtonWiring.Replace(sendButton, GetUserInput);

            // Continue follows the checkbox rather than being live from the start. Consent
            // that was given without the notice being acknowledged is not worth much, and
            // the disabled button is what tells the user why nothing happened.
            consentReadToggle.onValueChanged.AddListener(isOn => acceptButton.interactable = isOn);

            requiredOptions = new[] { genderOptions, ageOptions, selfAssessmentOptions };
            foreach (ToggleGroup options in requiredOptions)
            {
                foreach (Toggle toggle in options.GetComponentsInChildren<Toggle>(true))
                {
                    toggle.onValueChanged.AddListener(_ => UpdateSendButton());
                }
            }

            motherTongueOptions.onValueChanged.AddListener(_ => UpdateSendButton());

            errorSpace = errorMessage.GetComponent<LayoutElement>();
            errorTransition = new TransitionRunner(this);

            consentModal = ModalScreen.Attach(consentPopUpGO);
            backgroundModal = ModalScreen.Attach(backgroundPopUpGO);

            // Accept and Send record their step before closing their form, so only an unfinished
            // form goes back a step. Refuse, back and a tap on the dim all come through here.
            consentModal.OnBack = () => LeaveUnless(HasPendingConsent);
            backgroundModal.OnBack = () => ReturnToConsentUnless(IsComplete);
        }

        /// <summary>Opens the form the learner still owes. Returns false once both are done.</summary>
        public bool ShowIfNeeded()
        {
            if (IsComplete)
            {
                return false;
            }

            if (HasPendingConsent)
            {
                OpenBackgroundForm();
            }
            else
            {
                ResetConsentSheet();
                Navigator.GetManager().Open(consentModal);
            }

            return true;
        }

        // The task list is only for learners who have done both forms, so closing one
        // unfinished goes home rather than revealing it. Selecting a tab closes the form too.
        private static bool LeaveUnless(bool isDone)
        {
            if (isDone)
            {
                return false;
            }

            Navigator navigator = Navigator.GetManager();
            navigator.SelectTab(navigator.Get<HomeScreen>());
            return true;
        }

        // Takes the consent back, because refusing on the sheet would otherwise close it as if it
        // had been accepted.
        private bool ReturnToConsentUnless(bool isDone)
        {
            if (isDone)
            {
                return false;
            }

            ReopenConsent();
            return true;
        }

        // The answers on the form are kept, so the learner only has to accept again and send.
        private void ReopenConsent()
        {
            consentGivenAt = null;
            Navigator.GetManager().PopToRoot();
            ShowIfNeeded();
        }

        // The sheet is a single reused object, so clear it every time it opens. Without this
        // a user who ticked the box, backed out, and came back would find Continue already
        // enabled and could consent without seeing the notice again.
        private void ResetConsentSheet()
        {
            consentReadToggle.isOn = false;
            acceptButton.interactable = false;
        }

        private void OpenBackgroundForm()
        {
            HideError();
            UpdateSendButton();
            Navigator.GetManager().Open(backgroundModal);
        }

        private void LinkButtonPressed()
        {
            Application.OpenURL(
                "https://www.helsinki.fi/en/projects/digitala-action/about/privacy-notice"
            );
        }

        private void AcceptConsent()
        {
            consentGivenAt = DateTime.UtcNow;

            Navigator.GetManager().Back();
            OpenBackgroundForm();
        }

        private void GetUserInput()
        {
            // The form can stay open in the background past the limit.
            if (!HasPendingConsent)
            {
                ReopenConsent();
                return;
            }

            // Send is only enabled once every required question has an answer.
            var gender = genderOptions
                .ActiveToggles()
                .FirstOrDefault()
                .gameObject.GetComponent<OptionValue>()
                .value;

            var age = ageOptions
                .ActiveToggles()
                .FirstOrDefault()
                .gameObject.GetComponent<OptionValue>()
                .value;

            var motherTongue = new List<string> { motherTongueOptions.text };

            // Open-ended and optional: whatever the user typed, or an empty string. The
            // server accepts other_languages as free text and allows it to be empty.
            var otherLanguages = languageOtherField.text.Trim();

            var selfAssessment = selfAssessmentOptions
                .ActiveToggles()
                .FirstOrDefault()
                .gameObject.GetComponent<OptionValue>()
                .value;

            // The request reads the guid, consent and timestamps from here.
            ASAUser.Create(consentGivenAt.Value, DateTime.UtcNow);

            string motherWrapped = string.Join("\n", motherTongue);

            BackgroundFormData backgroundFormData = new()
            {
                Gender = gender,
                AgeGroup = age,
                NativeLanguages = motherWrapped,
                OtherLanguages = otherLanguages,
                FinnishSelfAssessment = selfAssessment,
            };

            // Send consent and background form to server.
            //
            // Nothing below this point may run until the server confirms the user exists.
            // This used to mark BackgroundFormCompleted and open the task panel immediately,
            // before the request had even been sent - so a failed onboarding still let the
            // user into the assessment with a guid the server had never heard of. Every
            // assessment then answered 404, and because the form was already flagged complete
            // the app never asked again: a permanent dead end that only a reinstall cleared.
            isSending = true;
            UpdateSendButton();
            FadeOutError();

            // Back waits too, because leaving now would reveal the task list behind the
            // learner when the server answers.
            backgroundModal.Dismissible = false;

            // Runs on this object, which sits on the task list. That stays active under the
            // form, and the form cannot be left while this waits.
            StartCoroutine(
                NetworkManager
                    .GetManager()
                    .CreateUser(
                        backgroundFormData,
                        serverOk =>
                        {
                            isSending = false;
                            UpdateSendButton();
                            backgroundModal.Dismissible = true;

                            if (!serverOk)
                            {
                                ASAUser.Clear();
                                ShowOnboardingError();
                                return;
                            }

                            // Only now is the user real on the server.
                            PlayerPrefs.SetInt("BackgroundFormCompleted", 1);
                            PlayerPrefs.Save();

                            // A new sign-up after deleting the account needs its own consent.
                            consentGivenAt = null;
                            onCompleted?.Invoke();

                            // The task list is already open underneath.
                            Navigator.GetManager().Back();
                        }
                    )
            );
        }

        // Keeps the user on the background form and tells them why they are still there.
        // The type is included because "something went wrong" is useless in a bug report,
        // and for a 422 the user genuinely cannot fix it by trying again.
        private void ShowOnboardingError()
        {
            ServerError error = NetworkManager.GetManager().LastError;
            string reason = error.Message;

            if (!string.IsNullOrEmpty(error.Type))
            {
                reason += $"\n({error.Type})";
            }

            RevealError(reason);
        }

        // The space opens before the text appears, so the questions above it do not jump.
        private void RevealError(string message)
        {
            errorTransition.Snap();
            errorMessage.text = message;

            float width = errorMessage.rectTransform.rect.width;
            float startHeight = errorSpace.preferredHeight;
            float endHeight = errorMessage.GetPreferredValues(width, Mathf.Infinity).y;

            void Apply(float t)
            {
                errorSpace.preferredHeight = Mathf.Lerp(startHeight, endHeight, t);
                errorMessage.alpha = Mathf.InverseLerp(0.5f, 1f, t);
            }

            errorTransition.Play(ErrorSeconds, Apply, () => Apply(1f));
        }

        // Keeps the space, so the form does not close up and open again if the retry fails too.
        private void FadeOutError()
        {
            errorTransition.Snap();
            float startAlpha = errorMessage.alpha;

            void Apply(float t)
            {
                errorMessage.alpha = startAlpha * (1f - t);
            }

            errorTransition.Play(ErrorSeconds, Apply, () => Apply(1f));
        }

        private void HideError()
        {
            errorTransition.Snap();
            errorSpace.preferredHeight = 0f;
            errorMessage.alpha = 0f;
        }

        // The answers can change while the form is sending, which must not enable Send again.
        private void UpdateSendButton()
        {
            sendButton.interactable = !isSending && HasRequiredAnswers();
        }

        // Every question is mandatory except other languages, which is an open-ended field the
        // user is allowed to leave blank.
        private bool HasRequiredAnswers()
        {
            return Array.TrueForAll(requiredOptions, HasAnswer)
                && !string.IsNullOrWhiteSpace(motherTongueOptions.text);
        }

        // Asks the toggles, because a ToggleGroup does not know them while the form is hidden.
        private static bool HasAnswer(ToggleGroup options)
        {
            return Array.Exists(
                options.GetComponentsInChildren<Toggle>(true),
                toggle => toggle.isOn
            );
        }
    }
}
