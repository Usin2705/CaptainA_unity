using System;
using SaySuomi.CoreTypes;
using SaySuomi.Navigation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SaySuomi.Screens
{
    /// <summary>
    /// One difficulty of the number game. <see cref="NumberGameScreen"/> decides which one is
    /// selected.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class DifficultyButton : MonoBehaviour
    {
        [SerializeField]
        private NGTaskType taskType;

        [SerializeField]
        private Image background;

        [SerializeField]
        private TextMeshProUGUI label;

        [Header("Selected")]
        [SerializeField]
        private Color selectedBackgroundColor = new Color32(0x1A, 0x59, 0xF2, 0xFF);

        [SerializeField]
        private Color selectedLabelColor = Color.white;

        private Color normalBackgroundColor;
        private Color normalLabelColor;

        public NGTaskType TaskType => taskType;

        public void Bind(Action<NGTaskType> onTapped)
        {
            MissingReferences.Report(this);

            normalBackgroundColor = background.color;
            normalLabelColor = label.color;

            ButtonWiring.Replace(GetComponent<Button>(), () => onTapped(taskType));
        }

        public void ShowSelected(bool isSelected)
        {
            background.color = isSelected ? selectedBackgroundColor : normalBackgroundColor;
            label.color = isSelected ? selectedLabelColor : normalLabelColor;
        }
    }
}
