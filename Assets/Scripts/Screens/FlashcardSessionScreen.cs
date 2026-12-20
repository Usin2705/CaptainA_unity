using System.Collections;
using SaySuomi.Diagnostics;
using SaySuomi.Managers;
using SaySuomi.Modals;
using SaySuomi.Navigation;
using SaySuomi.Storage;
using SaySuomi.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SaySuomi.Screens
{
    /// <summary>
    /// Goes through the queued cards of one deck. For each, the learner sees the front, can record
    /// the Finnish side for a score, and then grades how well they remembered it.
    /// <see cref="CardManagerSM2"/> turns the grade into the next review date.
    /// </summary>
    public class FlashcardSessionScreen : AppScreen
    {
        [SerializeField]
        private Button backButton;

        [Tooltip("Shows which card this is, and how many there are in the session.")]
        [SerializeField]
        private TextMeshProUGUI counterText;

        [Header("Card")]
        [SerializeField]
        private FlashcardView cardView;

        [Header("Answer")]
        [SerializeField]
        private GameObject showAnswerGO;

        [Tooltip("Holds the grade buttons. Replaces the show answer button.")]
        [SerializeField]
        private GameObject qualityBarGO;

        [SerializeField]
        private GradeButton[] gradeButtons;

        [Header("Recording")]
        [SerializeField]
        private Recorder recorder;

        [Tooltip("Only shown when a recording could not be scored.")]
        [SerializeField]
        private TextMeshProUGUI errorText;

        [Tooltip("Plays the sample audio.")]
        [SerializeField]
        private GameObject sampleButtonGO;

        [Tooltip("Plays back the learner's recording.")]
        [SerializeField]
        private GameObject replayButtonGO;

        [Header("Options")]
        [Tooltip("Hides the Finnish text on the card. Only shown when the front is in Finnish.")]
        [SerializeField]
        private Toggle hideFinnishToggle;

        private CardManagerSM2 cardManager;
        private Card currentCard;
        private int sessionCards;
        private RecordingControl recording;
        private AudioClip sampleClip;
        private AudioClip replayClip;

        // Null until the latest recording has a score.
        private ASRResult result;

        // Goes up when a recording is replaced or no longer needed, so that its score and replay are
        // dropped if they arrive later.
        private int attempt;

        private string Transcript => TextUtils.SantinizeText(currentCard.FinnishText);

        protected override void Bind()
        {
            recording = new RecordingControl(
                recorder,
                onRecorded: OnRecorded,
                onFailed: DropReplay
            );

            cardView.Bind(onDetailsTapped: OpenScoreDetails);
            foreach (GradeButton gradeButton in gradeButtons)
            {
                gradeButton.Bind(OnGraded);
            }

            ButtonWiring.Replace(backButton, () => Navigator.GetManager().Back());
            ButtonWiring.Replace(showAnswerGO.GetComponent<Button>(), ShowAnswer);
            ButtonWiring.Replace(recorder.RecordButton, OnRecordButtonClick);
            ButtonWiring.Replace(recorder.StopButton, recording.Stop);
            ButtonWiring.Replace(
                sampleButtonGO.GetComponent<Button>(),
                () => AudioManager.GetManager().PlayAudioClip(sampleClip)
            );
            ButtonWiring.Replace(
                replayButtonGO.GetComponent<Button>(),
                () => AudioManager.GetManager().PlayAudioClip(replayClip)
            );

            ButtonWiring.SwitchOffInspectorEntries(hideFinnishToggle.onValueChanged);
            hideFinnishToggle.onValueChanged.AddListener(OnHideFinnishToggle);
        }

        private void OnEnable()
        {
            // Still hidden if the learner left while the replay was loading.
            recording.ShowRecordButton();

            cardManager = new CardManagerSM2(CardQueueManager.GetQueueManager.GetFlashCardFile());

            // Without notifying, because the listener would save the deck again.
            hideFinnishToggle.SetIsOnWithoutNotify(cardManager.GetFlashCardHideText());

            sessionCards = CardQueueManager.GetQueueManager.GetCount();
            ShowNextCard();
        }

        private void Update()
        {
            recording.Tick();
        }

        // Leaves the rest to OnEnable, because the objects may already be destroyed when this runs
        // because the app is quitting.
        private void OnDisable()
        {
            recording.Cancel();

            attempt++;
            Destroy(replayClip);
            replayClip = null;
        }

        private void ShowNextCard()
        {
            CardQueueManager queue = CardQueueManager.GetQueueManager;
            if (queue.GetCount() == 0)
            {
                // FlashcardsScreen refreshes its counts in OnEnable.
                Navigator.GetManager().PopTo<FlashcardsScreen>();
                return;
            }

            currentCard = queue.Peek();
            counterText.text = $"{sessionCards - queue.GetCount() + 1} / {sessionCards}";

            DropAttempt();
            cardView.ShowFront(currentCard, cardManager.GetFlashCardHideText());
            showAnswerGO.SetActive(true);
            qualityBarGO.SetActive(false);
            hideFinnishToggle.gameObject.SetActive(currentCard.IsFrontFinnish);

            // On the back, the sample would give the answer away.
            sampleClip = null;
            sampleButtonGO.SetActive(false);
            if (currentCard.IsFrontFinnish)
            {
                OfferSample();
            }
        }

        // Also runs after each recording, which clears the score of the one before.
        private void ShowAnswer()
        {
            cardView.ShowAnswer();

            showAnswerGO.SetActive(false);
            foreach (GradeButton gradeButton in gradeButtons)
            {
                gradeButton.ShowInterval(cardManager, currentCard);
            }
            qualityBarGO.SetActive(true);

            if (!currentCard.IsFrontFinnish)
            {
                OfferSample();
            }
        }

        private void OfferSample()
        {
            sampleClip = WordMedia.FindSample(currentCard.FinnishText);
            sampleButtonGO.SetActive(sampleClip != null);
        }

        private void OnGraded(GradeButton gradeButton)
        {
            gradeButton.Grade(cardManager, currentCard);

            // A running recording is of the card that was just graded.
            recording.Cancel();

            CardQueueManager queue = CardQueueManager.GetQueueManager;
            queue.Dequeue();
            if (queue.GetCount() > 0)
            {
                ShowNextCard();
            }
            else
            {
                DropAttempt();
                Navigator.GetManager().Open<FlashcardsDoneModal>().Show(sessionCards);
            }

            // Last, so that the survey opens above whatever shows next.
            SurveyTrigger.CountFlashcard();
        }

        private void OnRecordButtonClick()
        {
            string transcript = Transcript;
            if (transcript == "")
            {
                Log.Error(nameof(FlashcardSessionScreen), $"Card {currentCard.id} has no letters.");
                return;
            }

            recording.Begin(RecordingControl.SecondsToRead(transcript));
        }

        private void OnRecorded()
        {
            DropAttempt();
            ShowAnswer();
            cardView.ShowWaiting();

            int postedAttempt = attempt;
            string transcript = Transcript;

            AudioManager
                .GetManager()
                .GetAudioAndPost(
                    transcript,
                    OnServerDone: serverOk =>
                    {
                        if (postedAttempt == attempt)
                        {
                            ShowReply(transcript, serverOk);
                        }
                    }
                );

            StartCoroutine(LoadReplay(postedAttempt));
        }

        private void ShowReply(string transcript, bool serverOk)
        {
            cardView.HideWaiting();

            NetworkManager network = NetworkManager.GetManager();
            if (!serverOk)
            {
                errorText.text = network.LastError.Message;
                errorText.gameObject.SetActive(true);
                return;
            }

            string scoredText = TextUtils.FormatTextResult(transcript, network.Pronunciation.score);

            // Empty when the server scored a text of another length, which is already logged. The
            // card then keeps its text, because the scores cannot be matched to the letters.
            if (scoredText == "")
            {
                return;
            }

            result = network.Pronunciation;
            cardView.ShowScore(scoredText, result.warning.Count != 0);
        }

        private IEnumerator LoadReplay(int postedAttempt)
        {
            AudioClip loadedClip = null;
            yield return AudioManager
                .GetManager()
                .LoadReplay(Const.REPLAY_FILENAME, clip => loadedClip = clip);

            recording.ShowRecordButton();

            // The replay is of the previous card.
            if (postedAttempt != attempt)
            {
                Destroy(loadedClip);
                yield break;
            }

            replayClip = loadedClip;
            replayButtonGO.SetActive(replayClip != null);
        }

        private void OpenScoreDetails()
        {
            if (result != null)
            {
                Navigator
                    .GetManager()
                    .Open<ScoreDetailModal>()
                    .Show(Transcript, result, sampleClip, replayClip);
            }
        }

        // Forgets the latest recording, along with anything still on its way.
        private void DropAttempt()
        {
            attempt++;
            result = null;
            errorText.gameObject.SetActive(false);
            DropReplay();
        }

        // Dropped as well as hidden, because the score details offer it too.
        private void DropReplay()
        {
            Destroy(replayClip);
            replayClip = null;
            replayButtonGO.SetActive(false);
        }

        private void OnHideFinnishToggle(bool isHideText)
        {
            cardManager.SetFlashCardHideText(isHideText);
            cardView.HideFinnish(isHideText);
        }
    }
}
