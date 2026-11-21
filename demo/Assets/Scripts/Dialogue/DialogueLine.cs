using System;
using System.Collections.Generic;
using UnityEngine;

namespace Karkas.Dialogue
{
    /// <summary>
    /// Чем выбор влияет на счётчик «жестокое / милосердное» в StoryState.
    /// В прототипе были дельты trust/suspicion (VnChoice, VnChoiceEffects).
    /// </summary>
    public enum ChoiceEffect
    {
        Neutral = 0,
        Cruel = 1,
        Merciful = 2
    }

    /// <summary>
    /// Один вариант ответа в реплике.
    /// Откуда: VnChoice.java, VnChoiceEffects.java.
    /// </summary>
    [Serializable]
    public class DialogueChoice
    {
        [Tooltip("Текст на кнопке.")]
        public string text;

        [Tooltip("Индекс следующей реплики в этом же диалоге. -1 = следующая по порядку.")]
        public int nextLineIndex = -1;

        [Tooltip("Если задан, после выбора начнётся другой диалог с его первой реплики.")]
        public DialogueData nextDialogue;

        [Tooltip("Как выбор меняет счётчик для формы рта в финале.")]
        public ChoiceEffect effect = ChoiceEffect.Neutral;
    }

    /// <summary>
    /// Одна реплика диалога: кто говорит, текст, портрет, выборы.
    /// Откуда: VnSceneState.java (speaker, body, choices).
    /// </summary>
    [Serializable]
    public class DialogueLine
    {
        [Tooltip("Имя говорящего. Можно оставить пустым — тогда это повествование.")]
        public string speaker;

        [TextArea(2, 6)]
        public string text;

        [Tooltip("Портрет. Можно не назначать — слот просто скроется.")]
        public Sprite portrait;

        public List<DialogueChoice> choices = new List<DialogueChoice>();

        [Tooltip("Следующая реплика, если выбора нет. -1 = дальше по списку, -2 = конец диалога.")]
        public int nextLineIndex = -1;

        public bool HasChoices => choices != null && choices.Count > 0;

        public string SpeakerOrNarration =>
            string.IsNullOrWhiteSpace(speaker) ? "Повествование" : speaker;
    }
}
