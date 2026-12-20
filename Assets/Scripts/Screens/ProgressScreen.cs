using System.Collections.Generic;
using System.Linq;
using SaySuomi.Modals;
using SaySuomi.Navigation;
using SaySuomi.Utils;
using UnityEngine;
using UnityEngine.UI;

namespace SaySuomi.Screens
{
    /// <summary>
    /// Lists the learner's average score for every sound, the weakest first and the untried last.
    /// </summary>
    public class ProgressScreen : AppScreen
    {
        [SerializeField]
        private PhonemeScoreCard cardPrefab;

        [Tooltip("The scroll content the cards are added to.")]
        [SerializeField]
        private GameObject content;

        [SerializeField]
        private Button backButton;

        private readonly List<PhonemeScoreCard> cards = new();

        protected override void Bind()
        {
            MissingReferences.Report(cardPrefab);
            ButtonWiring.Replace(backButton, () => Navigator.GetManager().Back());
        }

        private void OnEnable()
        {
            IEnumerable<PhonemeScore> phonemeScores = SaveData
                .LoadUserData()
                .phonemeScores.OrderBy(score => score.no_tries == 0)
                .ThenBy(score => score.average_score);

            foreach (PhonemeScore phonemeScore in phonemeScores)
            {
                PhonemeScoreCard card = Instantiate(cardPrefab, content.transform, false);
                card.Show(
                    phonemeScore,
                    phoneme => Navigator.GetManager().Open<PhonemeModal>().Show(phoneme)
                );
                cards.Add(card);
            }

            if (!PlayerPrefs.HasKey(Const.PREF_INS_PROFILE))
            {
                InstructionModal.Show(Const.PREF_INS_PROFILE, Const.INSTRUCTION_PROFILE);
            }
        }

        private void OnDisable()
        {
            foreach (PhonemeScoreCard card in cards)
            {
                Destroy(card.gameObject);
            }

            cards.Clear();
        }
    }
}
