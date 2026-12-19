using System;
using UnityEngine;
using UnityEngine.Networking;

namespace SaySuomi.Networking
{
    /// <summary>Why a request failed.</summary>
    public sealed class ServerError
    {
        public ServerError(
            string message,
            string type = null,
            long responseCode = 0,
            string serverMessage = null
        )
        {
            Message = message;
            Type = type;
            ResponseCode = responseCode;
            ServerMessage = serverMessage;
        }

        /// <summary>
        /// English text to show the learner. Screens with localized text use ServerNotices.
        /// </summary>
        public string Message { get; }

        /// <summary>An error code such as USER_NOT_FOUND, or null if there was none.</summary>
        public string Type { get; }

        /// <summary>The HTTP status, or 0 if there was no connection.</summary>
        public long ResponseCode { get; }

        /// <summary>The server's own wording, or null if there was none.</summary>
        public string ServerMessage { get; }

        /// <summary>Reads a failed reply from the ASA server.</summary>
        public static ServerError From(UnityWebRequest request)
        {
            Detail detail = ReadDetail(request.downloadHandler.text);
            long responseCode = request.responseCode;

            return new ServerError(
                Describe(responseCode, detail?.message),
                detail?.type,
                responseCode,
                detail?.message
            );
        }

        private static Detail ReadDetail(string body)
        {
            try
            {
                return JsonUtility.FromJson<Envelope>(body)?.detail;
            }
            catch (Exception)
            {
                // Not JSON, or a 422, where detail is an array. The status is enough for those.
                return null;
            }
        }

        private static string Describe(long responseCode, string serverMessage)
        {
            return responseCode switch
            {
                0 => "No connection. Check your network and try again.",
                403 => "Consent is required to use this feature.",
                404 => "Your account was not found. You may need to set up the app again.",
                413 => "That recording is too long to send.",
                422 => "This version of the app could not be accepted by the server. "
                    + "Please update the app, or contact us if it is already up to date.",
                503 => "The server is busy. Please try again in a moment.",

                // For any other status, only the server's wording says what went wrong.
                _ when !string.IsNullOrEmpty(serverMessage) => serverMessage,
                400 => "The app sent something the server could not accept.",
                _ => "Something went wrong. Please try again.",
            };
        }

        // The ASA server's error format: {"detail": {"type": "...", "message": "..."}}
        [Serializable]
        private class Envelope
        {
            public Detail detail;
        }

        [Serializable]
        private class Detail
        {
            public string type;
            public string message;
        }
    }
}
