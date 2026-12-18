using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using SaySuomi.Managers;
using SaySuomi.Navigation;
using SaySuomi.Screens;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SaySuomi.Modals
{
    /// <summary>
    /// The consent sheet and background form, which a learner completes before using the
    /// assessment. ASATaskListScreen opens whichever is still owed each time it opens, and
    /// closing either one unfinished leaves the tab.
    /// </summary>
    public class ASAOnboarding : MonoBehaviour
    {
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

        private Action onCompleted;

        private static bool HasConsent => PlayerPrefs.GetInt("ConsentGiven", 0) == 1;

        private static bool HasSentForm => PlayerPrefs.GetInt("BackgroundFormCompleted", 0) == 1;

        /// <summary>True once both forms are done, so the learner has an account on the server.</summary>
        public static bool IsComplete => HasConsent && HasSentForm;

        /// <summary>
        /// The task list while either form is missing, otherwise null. Screens past the forms
        /// return this as their RedirectTarget, and the task list then opens the missing form.
        /// </summary>
        public static AppScreen TaskListUntilComplete =>
            IsComplete ? null : Navigator.GetManager().Get<ASATaskListScreen>();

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
            ButtonWiring.Replace(sendButton, GetUserInput);

            // Continue follows the checkbox rather than being live from the start. Consent
            // that was given without the notice being acknowledged is not worth much, and
            // the disabled button is what tells the user why nothing happened.
            consentReadToggle.onValueChanged.AddListener(isOn => acceptButton.interactable = isOn);

            consentModal = ModalScreen.Attach(consentPopUpGO);
            backgroundModal = ModalScreen.Attach(backgroundPopUpGO);

            // Accept and Send record their step before closing their form, so only an
            // unfinished form leaves. Refuse, back and a tap on the dim all come through here.
            consentModal.OnBack = () => LeaveUnless(HasConsent);
            backgroundModal.OnBack = () => LeaveUnless(HasSentForm);
        }

        /// <summary>Opens the form the learner still owes. Returns false once both are done.</summary>
        public bool ShowIfNeeded()
        {
            ResetExpiredConsent();

            if (!HasConsent)
            {
                ResetConsentSheet();
                Navigator.GetManager().Open(consentModal);
                return true;
            }

            if (!HasSentForm)
            {
                OpenBackgroundForm();
                return true;
            }

            return false;
        }

        /// <summary>
        /// Forgets a consent given 72 hours ago or more if the background form was never sent.
        /// The guid made with it goes too, as the server has not seen it yet. Returns true if
        /// the consent was reset.
        /// </summary>
        private static bool ResetExpiredConsent()
        {
            if (!HasConsent || HasSentForm || !IsConsentExpired())
            {
                return false;
            }

            Debug.Log("Onboarding: consent expired before the background form was sent.");
            NetworkManager.ClearLocalASAData();
            return true;
        }

        private static bool IsConsentExpired()
        {
            bool hasTime = DateTime.TryParse(
                PlayerPrefs.GetString("ConsentTimestamp", ""),
                CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind,
                out DateTime givenAt
            );

            // Without a readable time there is no telling how old the consent is. Duration
            // ignores the sign, so a clock that was set wrong cannot keep it valid for years.
            return !hasTime
                || (DateTime.UtcNow - givenAt.ToUniversalTime()).Duration() >= ConsentLifetime;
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
            errorMessage.enabled = false;
            Navigator.GetManager().Open(backgroundModal);
        }

        private void LinkButtonPressed()
        {
            Application.OpenURL(
                "https://aalto-speech.github.io/privacy-notices/saysuomi-privacy.html"
            );
        }

        private void AcceptConsent()
        {
            // Create new user after consent has been given
            string guid = Guid.NewGuid().ToString();
            PlayerPrefs.SetString("UserGuid", guid);

            PlayerPrefs.SetInt("ConsentGiven", 1);

            // The server has not heard of the new guid until the form is sent, so the form is
            // owed again even if partly cleared PlayerPrefs still mark it as sent.
            PlayerPrefs.SetInt("BackgroundFormCompleted", 0);

            PlayerPrefs.SetString("AppVersion", Application.version);

            string timestamp = System.DateTime.UtcNow.ToString("o");
            PlayerPrefs.SetString("ConsentTimestamp", timestamp);
            PlayerPrefs.Save();

            Navigator.GetManager().Back();
            OpenBackgroundForm();
        }

        private void GetUserInput()
        {
            // The form can stay open in the background past the limit. The answers are kept, so
            // the learner only has to accept again and send.
            if (ResetExpiredConsent())
            {
                Navigator.GetManager().PopToRoot();
                ShowIfNeeded();
                return;
            }

            // Set all relevant values for the user based on filled background form
            bool isValid = ValidateInformation();
            if (!isValid)
            {
                return;
            }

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

            string timestamp = System.DateTime.UtcNow.ToString("o");
            PlayerPrefs.SetString("BackgroundTimestamp", timestamp);
            PlayerPrefs.Save();

            string motherWrapped = string.Join("\n", motherTongue);

            // Prepare the form to be sent to the server.
            // moved_to_finland and finnish_learning_duration are no longer collected. The
            // server made both nullable in v1.2.0, so omitting them is accepted - see
            // docs/TO_FRONTEND.md item 10.
            BackgroundFormData backgroundFormData = new()
            {
                gender = ("gender", gender),
                age = ("age_group", age),
                motherTongue = ("native_languages", motherWrapped),
                otherLanguages = ("other_languages", otherLanguages),
                selfAssessment = ("finnish_self_assessment", selfAssessment),
            };

            // Send consent and background form to server.
            //
            // Nothing below this point may run until the server confirms the user exists.
            // This used to mark BackgroundFormCompleted and open the task panel immediately,
            // before the request had even been sent - so a failed onboarding still let the
            // user into the assessment with a guid the server had never heard of. Every
            // assessment then answered 404, and because the form was already flagged complete
            // the app never asked again: a permanent dead end that only a reinstall cleared.
            sendButton.interactable = false;
            errorMessage.enabled = false;

            // Back waits too, because leaving now would reveal the task list behind the
            // learner when the server answers.
            backgroundModal.Dismissible = false;

            // Runs on this object, which sits on the task list. That stays active under the
            // form, and the form cannot be left while this waits.
            StartCoroutine(
                NetworkManager
                    .GetManager()
                    .ServerPost_guid(
                        POSTType.ASA_CONSENT,
                        backgroundFormData,
                        serverOk =>
                        {
                            sendButton.interactable = true;
                            backgroundModal.Dismissible = true;

                            if (!serverOk)
                            {
                                ShowOnboardingError();
                                return;
                            }

                            // Only now is the user real on the server.
                            PlayerPrefs.SetInt("BackgroundFormCompleted", 1);
                            PlayerPrefs.Save();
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
            NetworkManager network = NetworkManager.GetManager();
            string reason = string.IsNullOrEmpty(network.lastError)
                ? "Could not create your account."
                : network.lastError;

            if (!string.IsNullOrEmpty(network.lastErrorType))
            {
                reason += $"\n({network.lastErrorType})";
            }

            errorMessage.text = reason;
            errorMessage.enabled = true;
        }

        private bool ValidateInformation()
        {
            // Every remaining question is mandatory except other languages, which is an
            // open-ended field the user is allowed to leave blank.
            if (
                genderOptions.AnyTogglesOn()
                && ageOptions.AnyTogglesOn()
                && selfAssessmentOptions.AnyTogglesOn()
                && !string.IsNullOrWhiteSpace(motherTongueOptions.text)
            )
            {
                return true;
            }
            errorMessage.enabled = true;
            return false;
        }
    }
}
