using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

namespace Karkas.Dialogue
{
    /// <summary>
    /// Панель истории: все уже показанные реплики (кто сказал и что).
    /// Пока панель открыта, DialogueRunner стоит на месте.
    /// Откуда: IntroController (открытие / закрытие / клик мимо), IntroHistoryText (формат [Имя]).
    /// </summary>
    public class DialogueHistory : MonoBehaviour
    {
        [SerializeField] GameObject panel;
        [SerializeField] ScrollRect scrollRect;
        [SerializeField] TMP_Text historyText;
        [SerializeField] Button closeButton;
        [Tooltip("Кнопка «История». Клик по ней не считается кликом «мимо панели».")]
        [SerializeField] Button toggleButton;

        readonly List<Entry> entries = new List<Entry>();
        readonly List<RaycastResult> raycastBuffer = new List<RaycastResult>();
        readonly StringBuilder builder = new StringBuilder();

        public bool IsOpen => panel != null && panel.activeSelf;
        public int Count => entries.Count;

        public Button ToggleButton => toggleButton;

        void Awake()
        {
            if (closeButton != null)
                closeButton.onClick.AddListener(Close);
            // Кнопку «История» нажимает DialogueButtons или OnClick в инспекторе.
            // Здесь поле нужно только чтобы клик по ней не закрыл панель как «клик мимо».
            if (panel != null)
                panel.SetActive(false);
        }

        void Update()
        {
            if (!IsOpen)
                return;
            if (!Input.GetMouseButtonDown(0))
                return;
            // Крестик и кнопка «История» обрабатываются сами. Клик мимо панели закрывает её.
            if (IsPointerOver(closeButton) || IsPointerOver(toggleButton) || IsPointerOver(panel.transform))
                return;
            Close();
        }

        public void Clear()
        {
            entries.Clear();
            RefreshText();
        }

        public void Add(string speaker, string text)
        {
            entries.Add(new Entry
            {
                speaker = string.IsNullOrWhiteSpace(speaker) ? "Повествование" : speaker,
                text = text ?? ""
            });
            if (IsOpen)
                RefreshText(scrollToBottom: true);
        }

        /// <summary>Убрать последнюю запись — так «Назад» не оставляет лишнюю реплику в истории.</summary>
        public void RemoveLast()
        {
            if (entries.Count == 0)
                return;
            entries.RemoveAt(entries.Count - 1);
            if (IsOpen)
                RefreshText(scrollToBottom: true);
        }

        public void Toggle()
        {
            if (IsOpen)
                Close();
            else
                Open();
        }

        public void Open()
        {
            if (panel == null)
                return;
            panel.SetActive(true);
            RefreshText(scrollToBottom: true);
        }

        public void Close()
        {
            if (panel != null)
                panel.SetActive(false);
        }

        void RefreshText(bool scrollToBottom = false)
        {
            if (historyText == null)
                return;

            builder.Length = 0;
            for (int i = 0; i < entries.Count; i++)
            {
                Entry entry = entries[i];
                builder.Append('[').Append(entry.speaker).Append(']').Append('\n');
                if (!string.IsNullOrWhiteSpace(entry.text))
                    builder.Append(entry.text).Append('\n');
                if (i < entries.Count - 1)
                    builder.Append('\n');
            }

            historyText.text = builder.ToString();

            if (scrollToBottom && scrollRect != null)
            {
                Canvas.ForceUpdateCanvases();
                scrollRect.verticalNormalizedPosition = 0f;
            }
        }

        bool IsPointerOver(Component target)
        {
            if (target == null || EventSystem.current == null)
                return false;

            var pointer = new PointerEventData(EventSystem.current) { position = Input.mousePosition };
            raycastBuffer.Clear();
            EventSystem.current.RaycastAll(pointer, raycastBuffer);
            for (int i = 0; i < raycastBuffer.Count; i++)
            {
                if (raycastBuffer[i].gameObject.transform.IsChildOf(target.transform) ||
                    raycastBuffer[i].gameObject == target.gameObject)
                    return true;
            }

            return false;
        }

        struct Entry
        {
            public string speaker;
            public string text;
        }
    }
}
