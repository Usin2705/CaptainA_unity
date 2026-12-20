using System;
using System.Diagnostics;
using UnityEngine;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace SaySuomi.Diagnostics
{
    /// <summary>
    /// Writes to the Unity Console. Use this instead of <see cref="Debug"/>, so that messages meant
    /// for development stay out of release builds. Messages read "[system]: message", where the
    /// system is the class or feature that logs, so the Console can be searched by it.
    /// </summary>
    /// <example>
    /// <code>
    /// Log.Info(nameof(Navigator), "Back on the home tab, quitting.");
    /// </code>
    /// </example>
    public static class Log
    {
        // The methods that use this are not outdated, so do not remove them. They catch calls that
        // forget the system, and Obsolete is the only built-in attribute that gives a custom warning.
        private const string MissingSystem =
            "The system is missing (the method itself is fine). Pass it first, such as nameof(MyClass).";

        /// <summary>
        /// Logs in the Editor and in development builds only. Release builds leave out the whole
        /// call, arguments included, so an argument must not do any work the app needs.
        /// </summary>
        [Conditional("UNITY_EDITOR")]
        [Conditional("DEVELOPMENT_BUILD")]
        [HideInCallstack]
        public static void Info(string system, object message, Object context = null)
        {
            Debug.Log(Format(system, message), context);
        }

        /// <summary>Catches a forgotten system: still logs, but with a compiler warning.</summary>
        [Obsolete(MissingSystem)]
        [Conditional("UNITY_EDITOR")]
        [Conditional("DEVELOPMENT_BUILD")]
        [HideInCallstack]
        public static void Info(string message, Object context = null)
        {
            Debug.Log(message, context);
        }

        /// <summary>
        /// Logs in every build, so the message must not contain anything about the learner. Log such
        /// details with <see cref="Info(string, object, Object)"/> instead.
        /// </summary>
        [HideInCallstack]
        public static void Warning(string system, object message, Object context = null)
        {
            Debug.LogWarning(Format(system, message), context);
        }

        /// <summary>Catches a forgotten system: still logs, but with a compiler warning.</summary>
        [Obsolete(MissingSystem)]
        [HideInCallstack]
        public static void Warning(string message, Object context = null)
        {
            Debug.LogWarning(message, context);
        }

        /// <inheritdoc cref="Warning(string, object, Object)"/>
        [HideInCallstack]
        public static void Error(string system, object message, Object context = null)
        {
            Debug.LogError(Format(system, message), context);
        }

        /// <summary>Catches a forgotten system: still logs, but with a compiler warning.</summary>
        [Obsolete(MissingSystem)]
        [HideInCallstack]
        public static void Error(string message, Object context = null)
        {
            Debug.LogError(message, context);
        }

        /// <summary>
        /// Logs in every build, so never put anything about the learner in an exception's message. It
        /// takes no system, because the Console shows the exception's own message and stack trace.
        /// </summary>
        [HideInCallstack]
        public static void Exception(Exception exception, Object context = null)
        {
            Debug.LogException(exception, context);
        }

        private static string Format(string system, object message)
        {
            return string.IsNullOrEmpty(system) ? $"{message}" : $"[{system}]: {message}";
        }
    }
}
