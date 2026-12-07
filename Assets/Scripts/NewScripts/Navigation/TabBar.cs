using System;
using UnityEngine;

namespace SaySuomi.Navigation
{
    /// <summary>
    /// The tab buttons, their colors and the selected indicator.
    /// Navigator owns which tab is current, and this follows TabChanged, so back selecting
    /// a tab updates the icons too.
    ///
    /// To add a tab, add a child button with a TabButton component.
    /// </summary>
    public class TabBar : MonoBehaviour
    {
        [Header("Colors")]
        [Tooltip("Icon and label color of the selected tab (drawn on the white indicator).")]
        [SerializeField]
        private Color selectedColor = new Color32(0x1A, 0x59, 0xF2, 0xFF);

        [Tooltip("Icon and label color of the other tabs (drawn on the blue bar).")]
        [SerializeField]
        private Color unselectedColor = new Color32(0x00, 0x00, 0x00, 0xFF);

        [Header("Selected indicator")]
        [Tooltip("The white circle behind the selected tab.")]
        [SerializeField]
        private RectTransform selectedIndicator;

        [Tooltip("How quickly the indicator slides to a new tab. Higher is faster.")]
        [SerializeField]
        private float slideSpeed = 14f;

        private TabButton[] tabs;
        private RectTransform indicatorTarget;

        // Start rather than Awake: Navigator is created after every Awake in the scene.
        private void Start()
        {
            Navigator navigator = Navigator.GetManager();

            tabs = GetComponentsInChildren<TabButton>(true);
            foreach (TabButton tab in tabs)
            {
                tab.Wire(navigator);
            }

            navigator.SetTabOrder(Array.ConvertAll(tabs, tab => tab.Root));
            navigator.TabChanged += OnTabChanged;
            OnTabChanged(navigator.CurrentTab);

            // The layout group hasn't placed the tabs yet on the first frame, so force it,
            // then put the indicator straight on the current tab instead of sliding there.
            Canvas.ForceUpdateCanvases();
            MoveIndicator(1f);
        }

        // Runs every frame, so the indicator also follows the tabs when the screen
        // resizes or rotates.
        private void LateUpdate()
        {
            MoveIndicator(1f - Mathf.Exp(-slideSpeed * Time.unscaledDeltaTime));
        }

        private void OnDestroy()
        {
            Navigator navigator = Navigator.GetManager();
            if (navigator != null)
            {
                navigator.TabChanged -= OnTabChanged;
            }
        }

        private void OnTabChanged(AppScreen current)
        {
            foreach (TabButton tab in tabs)
            {
                bool isSelected = tab.Root == current;
                tab.ShowSelected(isSelected, selectedColor, unselectedColor);
                if (isSelected)
                {
                    indicatorTarget = tab.IndicatorTarget;
                }
            }
        }

        private void MoveIndicator(float t)
        {
            if (selectedIndicator == null || indicatorTarget == null)
            {
                return;
            }

            Vector3 position = selectedIndicator.position;
            position.x = Mathf.Lerp(position.x, indicatorTarget.position.x, t);
            selectedIndicator.position = position;
        }
    }
}
