using UnityEngine;

namespace SaySuomi.Storage
{
    /// <summary>
    /// A deletion the server has not confirmed yet. <see cref="ASAUser.Clear"/> keeps it, because
    /// it holds the last copy of the guid.
    /// </summary>
    internal static class PendingDeletion
    {
        private const string GuidKey = "PendingDeleteGuid";
        private const string KeyRejectionsKey = "PendingDeleteKeyRejected";

        private const int MaxKeyRejections = 2;

        /// <summary>The user to delete, or empty if nothing is pending.</summary>
        public static string Guid => PlayerPrefs.GetString(GuidKey);

        public static void Save(string guid)
        {
            PlayerPrefs.SetString(GuidKey, guid);
            PlayerPrefs.Save();
        }

        public static void Clear()
        {
            PlayerPrefs.DeleteKey(GuidKey);
            PlayerPrefs.DeleteKey(KeyRejectionsKey);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Records that the server refused SERVER_DELETE_KEY. Retrying cannot fix a wrong key, so
        /// the deletion is dropped after the second refusal.
        /// </summary>
        public static void RecordRejectedKey()
        {
            string guid = Guid;
            int rejections = PlayerPrefs.GetInt(KeyRejectionsKey, 0) + 1;

            if (rejections < MaxKeyRejections)
            {
                PlayerPrefs.SetInt(KeyRejectionsKey, rejections);
                PlayerPrefs.Save();

                Debug.LogError(
                    $"DELETION REJECTED for guid {guid}: the server refused SERVER_DELETE_KEY. "
                        + "Retrying once at the next launch."
                );
                return;
            }

            Clear();

            Debug.LogError(
                $"DELETION ABANDONED for guid {guid}: the server refused SERVER_DELETE_KEY twice "
                    + "and STILL HOLDS THIS USER'S DATA. Fix the key in Secret.cs and have a "
                    + "maintainer erase this guid by hand."
            );
        }
    }
}
