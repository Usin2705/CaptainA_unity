using SaySuomi.CoreTypes;
using SaySuomi.Navigation;
using UnityEngine;
using UnityEngine.UI;

namespace SaySuomi.Screens
{
    public class PracticeScreen : AppScreen
    {
        [SerializeField]
        private Button freestyleButton;

        [SerializeField]
        private Button flashcardsButton;

        [SerializeField]
        private Button numberGameButton;

        public override bool IsTabRoot => true;

        protected override void Bind()
        {
            ButtonWiring.Replace(
                freestyleButton,
                () => Navigator.GetManager().Push<FreestyleScreen>()
            );
            ButtonWiring.Replace(
                flashcardsButton,
                () => Navigator.GetManager().Push<FlashcardsScreen>()
            );
            ButtonWiring.Replace(numberGameButton, () => OnNumberGameButtonClicked());
        }

        private void OnNumberGameButtonClicked(NGTaskType taskType = NGTaskType.EASY)
        {
            // Go to number game (not very polished or functional for now)
            Navigator.GetManager().Push<NumberGameScreen>().SetTaskType(taskType);
        }
    }
}
