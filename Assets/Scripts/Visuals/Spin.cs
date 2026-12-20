using UnityEngine;

namespace SaySuomi.Visuals
{
    /// <summary>Turns an icon for as long as it is shown, to say that the app is waiting.</summary>
    public sealed class Spin : MonoBehaviour
    {
        [Tooltip("Negative is clockwise.")]
        [SerializeField]
        private float degreesPerSecond = -22.5f;

        private void Update()
        {
            transform.Rotate(0, 0, degreesPerSecond * Time.unscaledDeltaTime);
        }

        private void OnDisable()
        {
            transform.localRotation = Quaternion.identity;
        }
    }
}
