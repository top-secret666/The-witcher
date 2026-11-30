using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Karkas.Dialogue;

namespace Karkas.UI
{
    /// <summary>
    /// Подписи и нажатия кнопок «Назад», «История», «Авто».
    /// Откуда: VnButtonLabels.java, IntroController (обработчики этих кнопок).
    /// </summary>
    public class DialogueButtons : MonoBehaviour
    {
        public const string BackLabel = "Назад";
        public const string HistoryLabel = "История";
        public const string AutoLabel = "Авто";

        [SerializeField] DialogueRunner runner;
        [SerializeField] DialogueHistory history;

        [SerializeField] Button backButton;
        [SerializeField] Button historyButton;
        [SerializeField] Button autoButton;

        [SerializeField] TMP_Text backText;
        [SerializeField] TMP_Text historyText;
        [SerializeField] TMP_Text autoText;

        [Tooltip("Необязательный индикатор, что Авто включено.")]
        [SerializeField] GameObject autoOnIndicator;

        void Awake()
        {
            ApplyLabels();

            if (backButton != null)
                backButton.onClick.AddListener(OnBackClicked);
            if (historyButton != null)
                historyButton.onClick.AddListener(OnHistoryClicked);
            if (autoButton != null)
                autoButton.onClick.AddListener(OnAutoClicked);
        }

        void Update()
        {
            if (backButton != null)
                backButton.interactable = runner != null && runner.CanGoBack;

            if (autoOnIndicator != null && runner != null)
                autoOnIndicator.SetActive(runner.IsAutoMode);
        }

        public void ApplyLabels()
        {
            if (backText != null)
                backText.text = BackLabel;
            if (historyText != null)
                historyText.text = HistoryLabel;
            if (autoText != null)
                autoText.text = AutoLabel;
        }

        void OnBackClicked()
        {
            if (runner != null)
                runner.GoBack();
        }

        void OnHistoryClicked()
        {
            if (history != null)
                history.Toggle();
        }

        void OnAutoClicked()
        {
            if (runner != null)
                runner.ToggleAuto();
        }
    }
}
