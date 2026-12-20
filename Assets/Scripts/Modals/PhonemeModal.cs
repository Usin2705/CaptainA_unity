using SaySuomi.CoreTypes;
using SaySuomi.Navigation;
using SaySuomi.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SaySuomi.Modals
{
    /// <summary>Explains how to pronounce one sound, with moving pictures of the mouth.</summary>
    public sealed class PhonemeModal : ModalScreen
    {
        // Shown for a letter that the app does not explain.
        private const string FallbackPhoneme = "spacing";

        [SerializeField]
        private Button backButton;

        [SerializeField]
        private TextMeshProUGUI explainText;

        [SerializeField]
        private TextMeshProUGUI creditText;

        [Tooltip("Opens the phoneme's video link. Hidden when it has none.")]
        [SerializeField]
        private Button videoButton;

        [Header("Mouth Images")]
        [Tooltip(
            "Its clips find the four images by path, so do not rename or move anything inside it."
        )]
        [SerializeField]
        private Animation mouthAnimation;

        [Tooltip("Holds both front images. Hidden when the phoneme has none.")]
        [SerializeField]
        private GameObject frontPanel;

        [SerializeField]
        private Image frontMouth1;

        [SerializeField]
        private Image frontMouth2;

        [SerializeField]
        private Image sideMouth1;

        [SerializeField]
        private Image sideMouth2;

        private string videoURL;

        protected override void Bind()
        {
            ButtonWiring.Replace(backButton, () => Navigator.GetManager().Back());
            ButtonWiring.Replace(videoButton, OnVideoButtonClick);
        }

        private void OnDisable()
        {
            mouthAnimation.clip = null;
        }

        public void Show(string phoneme)
        {
            SOPhonemeHelper helper = SOPhonemeHelper.Find(phoneme);
            if (helper == null)
            {
                helper = SOPhonemeHelper.Find(FallbackPhoneme);
            }

            explainText.text =
                TextUtils.WrapPhonemeSO(helper, Const.GOOD_COLOR, isBold: false)
                + " "
                + helper.instruction;

            videoURL = helper.videoURL;
            videoButton.gameObject.SetActive(!string.IsNullOrEmpty(videoURL));

            ShowMouth(helper);

            // Not in OnEnable, because this modal is still opening then and would cover it.
            if (!PlayerPrefs.HasKey(Const.PREF_INS_PHONE))
            {
                InstructionModal.Show(Const.PREF_INS_PHONE, Const.INSTRUCTION_PHONE);
            }
        }

        // Most consonants have no front images, and a few letters have none at all.
        private void ShowMouth(SOPhonemeHelper helper)
        {
            bool hasFront = helper.front_1 != null;
            bool hasSide = helper.side_1 != null;

            frontPanel.SetActive(hasFront);
            mouthAnimation.gameObject.SetActive(hasFront || hasSide);
            creditText.gameObject.SetActive(hasFront || hasSide);

            if (!hasFront && !hasSide)
            {
                return;
            }

            frontMouth1.sprite = helper.front_1;
            frontMouth2.sprite = helper.front_2;
            sideMouth1.sprite = helper.side_1;
            sideMouth2.sprite = helper.side_2;

            mouthAnimation.clip = helper.animaClip;
            mouthAnimation.Play();

            string sideCredit = "Side images: " + helper.side_credit + ".";
            creditText.text = hasFront
                ? "Front images: " + helper.front_credit + ".\n" + sideCredit
                : sideCredit;
        }

        private void OnVideoButtonClick()
        {
            // Otherwise the button stays selected, and a key press on return opens the video again.
            EventSystem.current.SetSelectedGameObject(null);
            Application.OpenURL(videoURL);
        }
    }
}
