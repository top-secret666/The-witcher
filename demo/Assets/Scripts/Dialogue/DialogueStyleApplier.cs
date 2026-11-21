using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Karkas.Dialogue
{
    /// <summary>Вешает DialogueStyle на готовое окно диалога. Стиль можно сменить перед стартом реплик.</summary>
    public class DialogueStyleApplier : MonoBehaviour
    {
        [SerializeField] DialogueStyle defaultStyle;
        [SerializeField] Image boxImage;
        [SerializeField] Image buttonRowImage;
        [SerializeField] Image portraitImage;
        [SerializeField] TMP_Text speakerText;
        [SerializeField] TMP_Text bodyText;
        [SerializeField] Transform choicesRoot;

        public void Apply(DialogueStyle style)
        {
            if (style == null)
                style = defaultStyle;
            if (style == null)
                return;

            ApplyImage(boxImage, style.boxSprite, style.boxColor);
            ApplyImage(buttonRowImage, null, style.buttonRowColor);
            ApplyImage(portraitImage, null, style.portraitColor);
            ApplyText(speakerText, style.font, style.nameColor);
            ApplyText(bodyText, style.font, style.bodyColor);
            ApplyChoices(style);
        }

        void ApplyChoices(DialogueStyle style)
        {
            if (choicesRoot == null)
                return;
            TMP_Text[] labels = choicesRoot.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < labels.Length; i++)
                ApplyText(labels[i], style.font, style.choiceColor);
        }

        static void ApplyImage(Image image, Sprite sprite, Color color)
        {
            if (image == null)
                return;
            if (sprite != null)
                image.sprite = sprite;
            image.color = color;
        }

        static void ApplyText(TMP_Text text, TMP_FontAsset font, Color color)
        {
            if (text == null)
                return;
            if (font != null)
                text.font = font;
            text.color = color;
        }
    }
}
