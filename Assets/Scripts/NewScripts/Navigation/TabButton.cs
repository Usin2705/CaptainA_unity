using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SaySuomi.Navigation
{
    /// <summary>One tab: the screen it opens, its icon and label. TabBar finds these by class
    /// and tells them which colors to use.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class TabButton : MonoBehaviour
    {
        [Tooltip("The screen this tab opens.")]
        [SerializeField]
        private AppScreen root;

        [Tooltip("The icon. Use a white sprite so it can be tinted.")]
        [SerializeField]
        private Image icon;

        [Tooltip("The text under the icon, tinted the same as the icon.")]
        [SerializeField]
        private TMP_Text label;

        public AppScreen Root => root;

        /// <summary>Where the selected indicator should sit.</summary>
        public RectTransform IndicatorTarget => icon.rectTransform;

        internal void Wire(Navigator navigator)
        {
            MissingReferences.Report(this);
            ButtonWiring.Replace(GetComponent<Button>(), () => navigator.SelectTab(root));
        }

        internal void ShowSelected(bool isSelected, Color selectedColor, Color unselectedColor)
        {
            Color color = isSelected ? selectedColor : unselectedColor;
            icon.color = color;
            label.color = color;
        }
    }
}
