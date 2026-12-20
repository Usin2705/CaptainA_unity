using SaySuomi.Diagnostics;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SaySuomi.Navigation
{
    /// <summary>One tab: the screen it opens, its icon and label; TabBar sets their colors.
    /// Expects two direct children: an Image icon (white sprite, for tinting) and a TMP label.
    /// The tab's own Image is the button background.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class TabButton : MonoBehaviour
    {
        [Tooltip("The screen this tab opens.")]
        [SerializeField]
        private AppScreen root;

        private Image icon;
        private TMP_Text label;

        public AppScreen Root => root;

        /// <summary>Where the selected indicator should sit.</summary>
        public RectTransform IndicatorTarget =>
            icon != null ? icon.rectTransform : (RectTransform)transform;

        internal void Wire(Navigator navigator)
        {
            MissingReferences.Report(this);
            FindIconAndLabel();
            ButtonWiring.Replace(GetComponent<Button>(), () => navigator.SelectTab(root));
        }

        internal void ShowSelected(bool isSelected, Color selectedColor, Color unselectedColor)
        {
            Color color = isSelected ? selectedColor : unselectedColor;
            if (icon != null)
            {
                icon.color = color;
            }

            if (label != null)
            {
                label.color = color;
            }
        }

        // Direct children only: TMP can add submesh children under the label at runtime.
        private void FindIconAndLabel()
        {
            foreach (Transform child in transform)
            {
                if (icon == null && child.TryGetComponent(out Image image))
                {
                    icon = image;
                }
                else if (label == null && child.TryGetComponent(out TMP_Text text))
                {
                    label = text;
                }
                else
                {
                    Log.Error(
                        nameof(TabButton),
                        $"Unexpected child '{child.name}'. A tab should only have an icon (Image) and a label (TMP text) as children.",
                        this
                    );
                }
            }

            if (icon == null)
            {
                Log.Error(nameof(TabButton), "No icon child with an Image found.", this);
            }

            if (label == null)
            {
                Log.Error(nameof(TabButton), "No label child with a TMP text found.", this);
            }
        }
    }
}
