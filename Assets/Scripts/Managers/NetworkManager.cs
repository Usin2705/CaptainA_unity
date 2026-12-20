using System;
using System.Collections;
using SaySuomi.Diagnostics;
using SaySuomi.Networking;
using SaySuomi.Storage;
using UnityEngine;
using UnityEngine.Networking;

namespace SaySuomi.Managers
{
    /// <summary>
    /// Sends requests to the ASA and pronunciation servers and keeps the latest results.
    ///
    /// Each request is a coroutine that calls <c>onDone</c> when the server has answered. After a
    /// failure, read <see cref="LastError"/> inside that callback.
    /// </summary>
    public class NetworkManager : MonoBehaviour
    {
        private const long Conflict = 409;
        private const long Forbidden = 403;

        private const int MaxCreateAttempts = 3;

        private static NetworkManager instance;

        /// <summary>The latest score from a pronunciation server.</summary>
        public ASRResult Pronunciation { get; private set; }

        /// <summary>The latest speech assessment from the ASA server.</summary>
        public AssessmentResult Assessment { get; private set; }

        /// <summary>
        /// The user's level and ranking from the ASA server. Null until they are fetched, and again
        /// once a level change or a deletion makes them out of date.
        /// </summary>
        public ProfileResult Profile { get; private set; }

        /// <summary>Why the most recent failed request failed.</summary>
        public ServerError LastError { get; private set; }

        /// <summary>False when Secret.cs has no URL for changing the level.</summary>
        public bool CanSetLevel => !string.IsNullOrEmpty(Secret.ASA_SET_LEVEL_URL);

        private void Awake()
        {
            if (instance != null)
            {
                Log.Error(nameof(NetworkManager), "Multiple NetworkManagers");
                Destroy(gameObject);
                return;
            }

            instance = this;
        }

        private void Start()
        {
            RetryPendingDeletion();
        }

        public static NetworkManager GetManager()
        {
            return instance;
        }

        /// <summary>
        /// Registers the user with their consent and background form. Only treat them as onboarded
        /// if <paramref name="onDone"/> gets true, because the server rejects unknown users.
        /// </summary>
        public IEnumerator CreateUser(BackgroundFormData form, Action<bool> onDone = null)
        {
            ASAUser.EnsureGuid();

            for (int attempt = 1; attempt <= MaxCreateAttempts; attempt++)
            {
                using UnityWebRequest request = ServerRequests.CreateUser(form);
                yield return request.SendWebRequest();

                if (request.responseCode != Conflict)
                {
                    onDone?.Invoke(CheckReply(request));
                    yield break;
                }

                // Never continue with a guid that is already registered, because recordings would
                // be stored under another person. The likeliest cause is a double submit.
                Log.Error(
                    "Onboarding",
                    "The guid is already registered "
                        + $"(attempt {attempt} of {MaxCreateAttempts})."
                );
                Log.Info("Onboarding", "Already registered guid: " + ASAUser.Guid);

                if (attempt < MaxCreateAttempts)
                {
                    ASAUser.CreateGuid();
                }
            }

            LastError = new ServerError(
                "Could not create your account. Please try again.",
                "GUID_COLLISION",
                Conflict
            );
            onDone?.Invoke(false);
        }

        /// <summary>
        /// Erases the user on the server, then on this device. The device is cleared even if the
        /// server cannot be reached, and the server deletion is then retried at every launch.
        /// </summary>
        /// <param name="onDone">Gets true only if the server confirmed the deletion.</param>
        public IEnumerator DeleteUser(Action<bool> onDone = null)
        {
            string guid = ASAUser.Guid;
            bool deleted = false;

            if (string.IsNullOrEmpty(guid))
            {
                Log.Warning("Deletion", "No guid is stored, so only local data is cleared.");
            }
            else
            {
                // Saved first, because clearing the user removes the only other copy of the guid.
                PendingDeletion.Save(guid);
                yield return DeleteOnServer(guid, confirmed => deleted = confirmed);
            }

            ASAUser.Clear();
            Profile = null;
            onDone?.Invoke(deleted);
        }

        /// <summary>
        /// Fetches the user's level and ranking, and stores them in <see cref="Profile"/>. A failure
        /// keeps the earlier ones.
        /// </summary>
        public IEnumerator FetchProfile(Action<bool> onDone = null)
        {
            using UnityWebRequest request = ServerRequests.FetchProfile();
            yield return request.SendWebRequest();

            onDone?.Invoke(CheckReply(request) && ReadProfile(request));
        }

        /// <summary>
        /// Changes the level the user practises at. Their self-assessment from onboarding stays as
        /// it was. Fetch the profile again afterwards, because the ranking changes too.
        /// </summary>
        /// <param name="cefrLevel">One of <see cref="Const.ASA_LEVELS"/>.</param>
        public IEnumerator SetLevel(string cefrLevel, Action<bool> onDone = null)
        {
            if (!CanSetLevel)
            {
                Log.Warning(
                    nameof(NetworkManager),
                    "Level change not sent: Secret.ASA_SET_LEVEL_URL is empty."
                );
                LastError = new ServerError(Const.ASA_LEVEL_UNAVAILABLE, "ENDPOINT_NOT_CONFIGURED");
                onDone?.Invoke(false);
                yield break;
            }

            using UnityWebRequest request = ServerRequests.SetLevel(cefrLevel);
            yield return request.SendWebRequest();

            bool stored = CheckReply(request);
            if (stored)
            {
                // It compares the user with others at the old level.
                Profile = null;
            }

            onDone?.Invoke(stored);
        }

        /// <summary>Sends the user's opinion of a result, a screen or the app.</summary>
        /// <param name="grade">An OptionValue ending in a digit from 1 to 5.</param>
        public IEnumerator SendFeedback(
            string feedbackType,
            string grade,
            string comment,
            Action<bool> onDone = null
        )
        {
            using UnityWebRequest request = ServerRequests.SendFeedback(
                feedbackType,
                grade,
                comment
            );
            yield return request.SendWebRequest();

            onDone?.Invoke(CheckReply(request));
        }

        /// <summary>Scores a spoken answer and stores it in <see cref="Assessment"/>.</summary>
        /// <param name="taskId">The server's task ID, which starts at 1.</param>
        public IEnumerator AssessSpeech(int taskId, byte[] wav, Action<bool> onDone = null)
        {
            using UnityWebRequest request = ServerRequests.AssessSpeech(taskId, wav);
            yield return request.SendWebRequest();

            if (!CheckReply(request))
            {
                onDone?.Invoke(false);
                yield break;
            }

            ASAUser.CountTask();
            Assessment = JsonUtility.FromJson<AssessmentResult>(request.downloadHandler.text);
            ASAUser.AssessmentId = Assessment.assessment_id;
            LogUnexpectedResult(Assessment, taskId);

            onDone?.Invoke(true);
        }

        /// <summary>Scores a read-aloud text and stores it in <see cref="Pronunciation"/>.</summary>
        public IEnumerator ScorePronunciation(
            string transcript,
            byte[] wav,
            Action<bool> onDone = null
        )
        {
            using UnityWebRequest request = ServerRequests.ScorePronunciation(transcript, wav);
            yield return request.SendWebRequest();

            bool scored = ReadPronunciation(request);
            if (scored)
            {
                SaveData.UpdateUserScores(transcript, Pronunciation.score);
                SurveyTrigger.CountRecording();
            }

            onDone?.Invoke(scored);
        }

        /// <summary>Scores a spoken number and stores it in <see cref="Pronunciation"/>.</summary>
        public IEnumerator ScoreNumber(string number, byte[] wav, Action<bool> onDone = null)
        {
            using UnityWebRequest request = ServerRequests.ScoreNumber(number, wav);
            yield return request.SendWebRequest();

            bool scored = ReadPronunciation(request);
            if (scored)
            {
                SurveyTrigger.CountRecording();
            }

            onDone?.Invoke(scored);
        }

        private static void LogUnexpectedResult(AssessmentResult result, int taskId)
        {
            // Scoring against the wrong task gives a believable score, so only this log shows it.
            if (result.task_id != 0 && result.task_id != taskId)
            {
                Log.Error(
                    nameof(NetworkManager),
                    $"TASK ID MISMATCH: sent {taskId}, server scored {result.task_id}. "
                        + "Do not trust this score."
                );
            }

            if (result.IsOffTopic)
            {
                // Info only, because the reason describes what the learner said.
                Log.Info(
                    nameof(NetworkManager),
                    "Relevance check: off_topic - " + result.content.reason
                );
            }
        }

        private void RetryPendingDeletion()
        {
            string guid = PendingDeletion.Guid;
            if (string.IsNullOrEmpty(guid))
            {
                return;
            }

            Log.Warning("Deletion", "Retrying an unconfirmed data deletion.");
            Log.Info("Deletion", "Retrying for guid " + guid);
            StartCoroutine(DeleteOnServer(guid, null));
        }

        private IEnumerator DeleteOnServer(string guid, Action<bool> onDone)
        {
            using UnityWebRequest request = ServerRequests.DeleteUser(guid);
            yield return request.SendWebRequest();

            bool deleted = CheckReply(request);
            if (deleted)
            {
                PendingDeletion.Clear();
            }
            else if (request.responseCode == Forbidden)
            {
                PendingDeletion.RecordRejectedKey();
            }
            else
            {
                Log.Error("Deletion", "DELETION FAILED. It is retried at the next launch.");
                Log.Info("Deletion", "Failed for guid " + guid);
            }

            onDone?.Invoke(deleted);
        }

        // The body is Info only, because it can repeat what was sent, such as the guid.
        private static void LogReply(UnityWebRequest request)
        {
            string status = $"{request.url} -> {request.responseCode}";

            if (request.result != UnityWebRequest.Result.Success)
            {
                Log.Error(nameof(NetworkManager), $"{status} | {request.error}");
            }

            Log.Info(nameof(NetworkManager), $"{status} | {request.downloadHandler.text}");
        }

        // Logs an ASA server reply and returns whether it succeeded. Sets LastError if not.
        private bool CheckReply(UnityWebRequest request)
        {
            LogReply(request);

            if (request.result == UnityWebRequest.Result.Success)
            {
                return true;
            }

            LastError = ServerError.From(request);
            return false;
        }

        // A reply that cannot be read counts as a failure, so that the caller always gets an answer.
        private bool ReadProfile(UnityWebRequest request)
        {
            ProfileResult profile = null;

            try
            {
                profile = JsonUtility.FromJson<ProfileResult>(request.downloadHandler.text);
            }
            catch (ArgumentException)
            {
                // Not JSON. An empty reply gives null instead.
            }

            if (profile == null)
            {
                Log.Error(nameof(NetworkManager), "The profile reply could not be read.");
                LastError = new ServerError(
                    "Something went wrong. Please try again.",
                    "UNREADABLE_REPLY",
                    request.responseCode
                );
                return false;
            }

            Profile = profile;
            return true;
        }

        // Like CheckReply, but for the pronunciation servers, which have their own error format.
        private bool ReadPronunciation(UnityWebRequest request)
        {
            string body = request.downloadHandler.text;
            LogReply(request);

            if (request.result != UnityWebRequest.Result.Success)
            {
                bool isOffline = request.result == UnityWebRequest.Result.ConnectionError;
                LastError = new ServerError(
                    isOffline ? "Network error!" : "Server error!",
                    responseCode: request.responseCode
                );
                return false;
            }

            // Older servers with accounts report these as plain text with a success status.
            if (body is "invalid credentials" or "this account uses auth0")
            {
                LastError = new ServerError(body);
                return false;
            }

            Pronunciation = JsonUtility.FromJson<ASRResult>(body);
            return true;
        }
    }
}
