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

        [Tooltip("Keep this last on the screen, below any practice added later.")]
        [SerializeField]
        private Button progressButton;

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
            ButtonWiring.Replace(
                numberGameButton,
                () => Navigator.GetManager().Push<NumberGameScreen>().SetTaskType(NGTaskType.EASY)
            );
            ButtonWiring.Replace(
                progressButton,
                () => Navigator.GetManager().Push<ProgressScreen>()
            );
        }
    }
}
