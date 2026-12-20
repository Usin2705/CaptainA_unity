using UnityEngine;

namespace SaySuomi.Modals
{
    /// <summary>
    /// One answer in a form, such as an age group. It sits on the toggle of the OptionRow prefab, and
    /// each row in the scene sets its own value.
    /// </summary>
    public sealed class OptionRow : MonoBehaviour
    {
        [Tooltip("Sent to the server, which only accepts its own values, such as age_18_28.")]
        [SerializeField]
        private string value = "";

        public string Value => value;
    }
}
