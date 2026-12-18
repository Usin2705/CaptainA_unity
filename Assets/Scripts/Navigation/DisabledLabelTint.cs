using UnityEngine;
using UnityEngine.UI;

namespace SaySuomi.Navigation
{
    /// <summary>
    /// Recolours a button's label while the button is disabled. A Button only tints its target
    /// graphic, which is the background, so the label would otherwise still look enabled.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class DisabledLabelTint : MonoBehaviour
    {
        [Tooltip("Its own colour is used while the button is enabled.")]
        [SerializeField]
        private Graphic label;

        [SerializeField]
        private Color disabledColor = new Color32(0x83, 0x8E, 0xAA, 0xFF);

        private Button button;
        private Color enabledColor;

        private void Awake()
        {
            button = GetComponent<Button>();
            enabledColor = label.color;
        }

        // Checked every frame, because a Button has no event for being enabled or disabled.
        private void LateUpdate()
        {
            Color color = button.IsInteractable() ? enabledColor : disabledColor;

            if (label.color != color)
            {
                label.color = color;
            }
        }
    }
}
