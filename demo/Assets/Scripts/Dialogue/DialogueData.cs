using System.Collections.Generic;
using UnityEngine;

namespace Karkas.Dialogue
{
    /// <summary>
    /// Данные одного диалога: список реплик. Создаётся в Project, а не в коде.
    /// Меню: Create → Karkas → Dialogue Data.
    /// </summary>
    [CreateAssetMenu(fileName = "NewDialogue", menuName = "Karkas/Dialogue Data")]
    public class DialogueData : ScriptableObject
    {
        public List<DialogueLine> lines = new List<DialogueLine>();

        public int LineCount => lines != null ? lines.Count : 0;

        public DialogueLine GetLine(int index)
        {
            if (lines == null || index < 0 || index >= lines.Count)
                return null;
            return lines[index];
        }
    }
}
