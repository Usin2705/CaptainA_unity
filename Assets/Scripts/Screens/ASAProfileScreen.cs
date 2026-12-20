using System.Collections;
using SaySuomi.Diagnostics;
using SaySuomi.Managers;
using SaySuomi.Modals;
using SaySuomi.Navigation;
using SaySuomi.Networking;
using SaySuomi.Storage;
using SaySuomi.Transitions;
using SaySuomi.UserBehaviour;
using SaySuomi.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

namespace SaySuomi.Screens
{
    /// <summary>
    /// The learner's level, and how they compare with others at it.
    ///
    /// <see cref="NetworkManager.Profile"/> holds the data, and <see cref="ShowProfile"/> draws all
    /// of it every time. A level change reloads the profile without OnEnable, so a part that is
    /// only reset there would keep showing the old level.
    /// </summary>
    public class ASAProfileScreen : AppScreen
    {
        private const float RingSeconds = 0.8f;

        [Header("Level")]
        [Tooltip("Ring filled from the learner's percentile. It shows no figure.")]
        [SerializeField]
        private Image levelRing;

        [Tooltip("Hidden when there is no level.")]
        [SerializeField]
        private TextMeshProUGUI levelText;

        [Tooltip("Hidden when there is no level.")]
        [SerializeField]
        private TextMeshProUGUI levelDescriptionText;

        [Tooltip("Moves down a level. Hidden on the lowest level.")]
        [SerializeField]
        private Button revertLevelButton;

        [Tooltip("Moves up a level. Shown only when the learner's percentile is high enough.")]
        [SerializeField]
        private Button advanceLevelButton;

        [Header("Comparison")]
        [Tooltip("Holds Performance Text. Hidden when there is no comparison.")]
        [SerializeField]
        private GameObject performanceRow;

        [SerializeField]
        private TextMeshProUGUI performanceText;

        [Tooltip("Holds Rank Text and Position Text. Hidden when there is no comparison.")]
        [SerializeField]
        private GameObject rankRow;

        [SerializeField]
        private TextMeshProUGUI rankText;

        [SerializeField]
        private TextMeshProUGUI positionText;

        [Tooltip("Shown instead of the two rows above when there is no comparison.")]
        [SerializeField]
        private GameObject insufficientDataNotice;

        [SerializeField]
        private TextMeshProUGUI insufficientDataText;

        [Header("Buttons")]
        [SerializeField]
        private Button settingsButton;

        [Tooltip("Hidden when there is no comparison to ask about.")]
        [SerializeField]
        private Button feedbackButton;

        [Header("Onboarding Needed Modal")]
        [Tooltip("Says the consent and background forms come first. Shown until both are done.")]
        [SerializeField]
        private GameObject onboardingNeededModalGO;

        [Tooltip("Opens the task list, which then opens the form that is missing.")]
        [SerializeField]
        private Button onboardingContinueButton;

        [Tooltip("Hidden while the modal above is open: everything here but the top panel.")]
        [SerializeField]
        private GameObject[] hiddenUntilOnboarded;

        [Header("Feedback Modal")]
        [SerializeField]
        private FeedbackModal feedbackModal;

        private ASAProfileLoadingModal loadingModal;
        private ModalScreen onboardingNeededModal;

        private LocalizedTextHelper levelDescriptionLabel;
        private LocalizedTextHelper performanceLabel;
        private LocalizedTextHelper rankLabel;
        private LocalizedTextHelper positionLabel;
        private LocalizedTextHelper noticeLabel;

        private TransitionRunner ringTransition;
        private ContentFade contentFade;

        // Whose level currentLevel is, because another account can sign up after a deletion.
        private string levelOwner;

        // The last level the server confirmed, which Advance and Revert step from.
        private string currentLevel;

        // How many tasks had been sent when the profile was fetched.
        private int tasksSentAtLoad;

        public override bool IsTabRoot => true;

        private static NetworkManager Network => NetworkManager.GetManager();

        // Only a new task or another level moves the comparison. NetworkManager drops the profile
        // after a level change.
        private bool NeedsLoad => Network.Profile == null || tasksSentAtLoad != ASAUser.TasksSent;

        protected override void Bind()
        {
            Navigator navigator = Navigator.GetManager();
            ScrollRect scrollRect = GetComponent<ScrollRect>();

            loadingModal = navigator.Get<ASAProfileLoadingModal>();
            ringTransition = new TransitionRunner(this);
            contentFade = new ContentFade(this);

            levelDescriptionLabel = new LocalizedTextHelper(levelDescriptionText);
            performanceLabel = new LocalizedTextHelper(performanceText);
            rankLabel = new LocalizedTextHelper(rankText);
            positionLabel = new LocalizedTextHelper(positionText);
            noticeLabel = new LocalizedTextHelper(insufficientDataText);

            ButtonWiring.Replace(settingsButton, () => navigator.Open<ASAProfileSettingsModal>());
            ButtonWiring.Replace(feedbackButton, () => feedbackModal.Show("comparison_ui"));
            ButtonWiring.Replace(advanceLevelButton, () => ChangeLevel(1));
            ButtonWiring.Replace(revertLevelButton, () => ChangeLevel(-1));

            BindOnboardingNeededModal(navigator);
            AddFadingContent(scrollRect.content);

            ScrollDepthReporter.Attach(
                scrollRect,
                depth => UserEvents.Track(new ProfilePanelScrolled(depth))
            );
        }

        private void OnEnable()
        {
            // Without both forms there is no account to fetch a profile for, so only the top
            // panel shows, rather than the scene's placeholder values.
            bool isOnboarded = ASAOnboarding.IsComplete;
            foreach (GameObject item in hiddenUntilOnboarded)
            {
                item.SetActive(isOnboarded);
            }

            if (!isOnboarded)
            {
                Navigator.GetManager().Open(onboardingNeededModal);
                return;
            }

            // The profile is an ASA tab of its own, so it can start the session.
            ASASession.Start();
            UserEvents.PanelOpened(new ProfilePanelToggled());

            ForgetLevelOfOtherAccount();

            // Earlier stats stay behind the loading modal. With none, the content is hidden, as it
            // still has the scene's placeholder values.
            if (Network.Profile != null)
            {
                ShowProfile(Network.Profile, animate: false);
            }
            else
            {
                HideContent();
            }

            if (NeedsLoad)
            {
                LoadProfile();
            }
        }

        private void OnDisable()
        {
            UserEvents.PanelClosed<ProfilePanelToggled>();

            levelDescriptionLabel?.ClearText();
            performanceLabel?.ClearText();
            rankLabel?.ClearText();
            positionLabel?.ClearText();
            noticeLabel?.ClearText();

            // Hiding the screen stops its coroutines, which may be half done.
            ringTransition?.Snap();
            contentFade?.Snap();
        }

        // Selecting the Profile tab closes the modal without leaving the profile, so it opens
        // again here rather than leaving an empty profile. After a failed load, it tries again.
        public override void OnReselected()
        {
            if (!ASAOnboarding.IsComplete)
            {
                Navigator.GetManager().Open(onboardingNeededModal);
            }
            else if (NeedsLoad)
            {
                LoadProfile();
            }
        }

        private void BindOnboardingNeededModal(Navigator navigator)
        {
            onboardingNeededModal = ModalScreen.Attach(onboardingNeededModalGO);

            // There is nothing to show behind it, so closing it leaves the tab, as closing an
            // unfinished consent or background form does.
            onboardingNeededModal.OnBack = () =>
            {
                navigator.GoHome();
                return true;
            };

            ButtonWiring.Replace(
                onboardingContinueButton,
                () => navigator.SelectTab(navigator.Get<ASATaskListScreen>())
            );
        }

        // Everything fades in with the profile except the settings button, which works without one.
        private void AddFadingContent(RectTransform content)
        {
            foreach (Transform item in content)
            {
                if (item != settingsButton.transform)
                {
                    contentFade.Add(item.gameObject);
                }
            }
        }

        private void ForgetLevelOfOtherAccount()
        {
            if (levelOwner != ASAUser.Guid)
            {
                levelOwner = ASAUser.Guid;
                currentLevel = null;
            }
        }

        /// <summary>
        /// Fetches the profile behind the loading modal, then shows it.
        ///
        /// Runs on NetworkManager rather than on this screen, so the request outlives the screen
        /// being switched off. The modal stops the learner leaving while it waits.
        /// </summary>
        private void LoadProfile()
        {
            loadingModal.ShowLoading();
            Network.StartCoroutine(FetchAndShowProfile());
        }

        private IEnumerator FetchAndShowProfile()
        {
            int tasksSent = ASAUser.TasksSent;
            bool isLoaded = false;

            yield return Network.FetchProfile(succeeded => isLoaded = succeeded);
            yield return loadingModal.WaitForMinimumTime();

            if (isLoaded)
            {
                tasksSentAtLoad = tasksSent;
                loadingModal.Close();
                ShowProfile(Network.Profile, animate: true);
                yield break;
            }

            loadingModal.ShowFailed(Network.LastError);

            // An earlier profile stays, and the next visit tries again.
            if (Network.Profile == null)
            {
                ShowLoadFailure();
            }
        }

        private void ShowProfile(ProfileResult profile, bool animate)
        {
            bool hasComparison = profile.HasComparison;

            ShowLevel(profile.cefr_level);
            revertLevelButton.gameObject.SetActive(TargetLevel(-1) != null);
            advanceLevelButton.gameObject.SetActive(
                hasComparison
                    && profile.percentile >= Const.ASA_ADVANCE_MIN_PERCENTILE
                    && TargetLevel(1) != null
            );

            if (hasComparison)
            {
                ShowComparison(profile, animate);
            }
            else
            {
                ShowNoticeInsteadOfComparison();
                ProfileNotices.ShowNoComparison(noticeLabel, profile);
            }

            contentFade.Show(animate);
        }

        /// <summary>Shows why the request failed in place of a profile that never loaded.</summary>
        private void ShowLoadFailure()
        {
            // The level may have just changed, so there is none to show or to step from.
            ShowLevel(null);
            revertLevelButton.gameObject.SetActive(false);
            advanceLevelButton.gameObject.SetActive(false);

            ShowNoticeInsteadOfComparison();
            ServerNotices.Show(noticeLabel, Network.LastError);

            contentFade.Show(animate: true);
        }

        // Without a level this keeps currentLevel, so Revert is still offered to a learner the
        // server has no ranking for.
        private void ShowLevel(string cefrLevel)
        {
            bool hasLevel = !string.IsNullOrEmpty(cefrLevel);
            if (hasLevel)
            {
                currentLevel = cefrLevel;
            }

            LocalizedString description = ProfileNotices.LevelDescription(cefrLevel);

            levelText.gameObject.SetActive(hasLevel);
            levelText.text = ASALevels.DisplayName(cefrLevel);
            levelDescriptionText.gameObject.SetActive(description != null);
            levelDescriptionLabel.SetText(description);
        }

        private void ShowComparison(ProfileResult profile, bool animate)
        {
            // The ring is solid behind a notice, which is not a position to animate from.
            float ringStart = insufficientDataNotice.activeSelf ? 0f : levelRing.fillAmount;

            SetComparisonVisible(true);
            FillRing(ringStart, Mathf.Clamp01(profile.percentile), animate ? RingSeconds : 0f);

            string level = ASALevels.DisplayName(profile.cefr_level);

            // Having no position is normal, so both rows stay. Neither explains it, because only
            // the lower half of a cohort gets none.
            performanceLabel.SetText(
                profile.HasTopPercent
                    ? ProfileNotices.TopPercent(profile.display.top_percent, level)
                    : ProfileNotices.NoTopPercent()
            );
            rankLabel.SetText(
                profile.HasTopRank
                    ? ProfileNotices.PositionLabel(level)
                    : ProfileNotices.NoPosition(level)
            );
            ProfileNotices.ShowPosition(positionLabel, profile);
        }

        private void ShowNoticeInsteadOfComparison()
        {
            SetComparisonVisible(false);

            // Solid, because there is nothing to fill it to, and an empty ring looks missing.
            FillRing(1f, 1f, 0f);
        }

        private void SetComparisonVisible(bool isVisible)
        {
            performanceRow.SetActive(isVisible);
            rankRow.SetActive(isVisible);
            feedbackButton.gameObject.SetActive(isVisible);
            insufficientDataNotice.SetActive(!isVisible);
        }

        private void FillRing(float from, float to, float seconds)
        {
            ringTransition.Play(
                seconds,
                t => levelRing.fillAmount = Mathf.Lerp(from, to, t),
                () => levelRing.fillAmount = to
            );
        }

        private void HideContent()
        {
            FillRing(0f, 0f, 0f);
            contentFade.Hide();
        }

        // Null when there is no such level, or the app has no address to send a level change to.
        private string TargetLevel(int step)
        {
            return Network.CanSetLevel ? ASALevels.Step(currentLevel, step) : null;
        }

        /// <summary>
        /// Moves the learner one level, then loads the profile again, because only the server knows
        /// how they compare with others at the new level.
        ///
        /// Runs on NetworkManager for the same reason as <see cref="LoadProfile"/>. The modal also
        /// blocks the level buttons, so a second tap cannot send another change.
        /// </summary>
        /// <param name="step">1 to go up, or -1 to go down.</param>
        private void ChangeLevel(int step)
        {
            string targetLevel = TargetLevel(step);
            if (targetLevel == null)
            {
                Log.Warning(nameof(ASAProfileScreen), "Level change ignored: no such level.");
                Log.Info(nameof(ASAProfileScreen), $"Step {step} from '{currentLevel}'");
                return;
            }

            loadingModal.ShowLoading();

            Network.StartCoroutine(
                Network.SetLevel(
                    targetLevel,
                    isStored =>
                    {
                        if (!isStored)
                        {
                            loadingModal.ShowFailed(Network.LastError);
                            return;
                        }

                        // The new profile may come without a level.
                        currentLevel = targetLevel;
                        LoadProfile();
                    }
                )
            );
        }
    }
}
