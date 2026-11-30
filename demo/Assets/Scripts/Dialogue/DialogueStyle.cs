using UnityEngine;
using TMPro;

namespace Karkas.Dialogue
{
    /// <summary>
    /// Внешний вид окна диалога для одного NPC: шрифт, цвета, спрайт или цвет плашки.
    /// Позже каждому персонажу можно дать свой ассет, не трогая код.
    /// Меню: Create → Karkas → Dialogue Style.
    /// </summary>
    [CreateAssetMenu(fileName = "NewDialogueStyle", menuName = "Karkas/Dialogue Style")]
    public class DialogueStyle : ScriptableObject
    {
        [Header("Шрифт")]
        public TMP_FontAsset font;

        [Header("Окно")]
        public Sprite boxSprite;
        public Color boxColor = new Color(0f, 0f, 0f, 0.72f);
        public Color buttonRowColor = new Color(0f, 0f, 0f, 0.35f);

        [Header("Текст")]
        public Color nameColor = new Color(1f, 0.92f, 0.7f, 1f);
        public Color bodyColor = Color.white;
        public Color choiceColor = Color.white;
        public Color portraitColor = new Color(0.18f, 0.18f, 0.18f, 1f);
    }
}
