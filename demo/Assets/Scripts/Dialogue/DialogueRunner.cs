using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using Karkas.Core;

namespace Karkas.Dialogue
{
    /// <summary>
    /// Печать текста, Авто, Назад, выборы.
    /// Откуда: BossVnTypingEngine / Constants / State, IntroController (Авто, Назад, пауза при истории).
    /// Тайминги прототипа: 32 мс на букву, в Авто 16 мс, пауза перед следующей репликой 0,8 с.
    /// </summary>
    public class DialogueRunner : MonoBehaviour
    {
        public const float NormalSecondsPerChar = 0.032f;
        public const float AutoSecondsPerChar = 0.016f;
        public const float AutoAdvanceDelaySeconds = 0.8f;

        [Header("Данные")]
        [SerializeField] DialogueData dialogueData;
        [Tooltip("Если в сцене есть GameFlow, возьмётся его копия (StoryState.Active). Это поле — запасной вариант.")]
        [SerializeField] StoryState storyState;

        [Header("Текст на экране")]
        [SerializeField] TMP_Text speakerText;
        [SerializeField] TMP_Text bodyText;
        [SerializeField] Image portraitImage;

        [Header("Выборы")]
        [Tooltip("Родитель, куда ставятся кнопки выбора.")]
        [SerializeField] Transform choicesRoot;
        [Tooltip("Префаб кнопки. Если пусто, будут взяты уже готовые дочерние кнопки.")]
        [SerializeField] Button choiceButtonPrefab;

        [Header("Связанные панели")]
        [SerializeField] DialogueHistory history;

        [Tooltip("Запустить диалог в Start. Для сцены 02, где нет пробуждения.")]
        [SerializeField] bool startOnAwake;

        [Header("Тайминги")]
        [SerializeField] float secondsPerChar = NormalSecondsPerChar;
        [SerializeField] float autoSecondsPerChar = AutoSecondsPerChar;
        [SerializeField] float autoAdvanceDelay = AutoAdvanceDelaySeconds;

        [Header("События")]
        public UnityEvent OnLineShown;
        public UnityEvent OnDialogueEnded;
        public UnityEvent OnChoiceMade;

        readonly List<Checkpoint> visited = new List<Checkpoint>();
        readonly List<RaycastResult> raycastBuffer = new List<RaycastResult>();

        DialogueData activeData;
        int lineIndex = -1;
        int visibleChars;
        int totalChars;
        float typeTimer;
        float autoWaitTimer;
        bool waitingForAdvance;
        bool waitingForChoice;
        bool autoMode;
        bool ended;
        bool currentLineCommittedToHistory;
        int ignoreInputUntilFrame = -1;

        public bool IsAutoMode => autoMode;
        public bool IsRunning => activeData != null && !ended && lineIndex >= 0;
        public bool CanGoBack => visited.Count > 0;
        public bool IsWaitingForAdvance => waitingForAdvance;
        public DialogueLine CurrentLine { get; private set; }
        public DialogueChoice LastChoice { get; private set; }

        StoryState ResolvedState => StoryState.Active != null ? StoryState.Active : storyState;

        public string CurrentSpeaker => CurrentLine != null ? CurrentLine.SpeakerOrNarration : "";
        public string CurrentFullText => CurrentLine != null ? CurrentLine.text ?? "" : "";

        public string CurrentVisibleText
        {
            get
            {
                string full = CurrentFullText;
                if (string.IsNullOrEmpty(full) || bodyText == null)
                    return full;
                int end = Mathf.Clamp(visibleChars, 0, full.Length);
                // maxVisibleCharacters считает символы TMP; для истории достаточно обрезки строки.
                return visibleChars >= totalChars ? full : full.Substring(0, Mathf.Min(end, full.Length));
            }
        }

        void Start()
        {
            if (startOnAwake)
                StartDialogue();
        }

        /// <summary>Старт того диалога, который назначен в инспекторе. Для UnityEvent (после пробуждения).</summary>
        public void StartDialogue()
        {
            StartDialogue(dialogueData);
        }

        public void StartDialogue(DialogueData data)
        {
            if (data == null || data.LineCount == 0)
            {
                Debug.LogWarning("DialogueRunner: нет данных диалога или реплики пустые.", this);
                return;
            }

            activeData = data;
            dialogueData = data;
            ended = false;
            waitingForChoice = false;
            waitingForAdvance = false;
            lineIndex = -1;
            visited.Clear();
            LastChoice = null;
            HideChoices();
            if (history != null)
                history.Clear();

            // Пробел, которым пропустили пробуждение, не должен сразу допечатать первую реплику.
            ignoreInputUntilFrame = Time.frameCount;
            ShowLine(0, rememberPrevious: false);
        }

        public void ToggleAuto()
        {
            autoMode = !autoMode;
            autoWaitTimer = 0f;
        }

        public void SetAuto(bool on)
        {
            autoMode = on;
            autoWaitTimer = 0f;
        }

        /// <summary>Вернуться к предыдущей реплике. На первой реплике ничего не делает.</summary>
        public void GoBack()
        {
            if (!CanGoBack || ended)
                return;

            Checkpoint previous = visited[visited.Count - 1];
            visited.RemoveAt(visited.Count - 1);

            if (history != null)
            {
                // Текущую убираем, только если она уже была записана (строка допечаталась).
                if (currentLineCommittedToHistory)
                    history.RemoveLast();
                // Реплику, к которой возвращаемся, тоже убираем: она снова попадёт в историю, когда допечатается.
                history.RemoveLast();
                if (history.IsOpen)
                    history.Close();
            }

            ShowLine(previous.data, previous.lineIndex, rememberPrevious: false);
        }

        void Update()
        {
            if (!IsRunning)
                return;
            if (history != null && history.IsOpen)
                return;
            if (waitingForChoice)
                return;

            bool advance = WantsAdvance();
            float dt = Time.deltaTime;

            if (waitingForAdvance)
            {
                if (advance)
                {
                    AdvanceLine();
                    return;
                }

                if (autoMode)
                {
                    autoWaitTimer += dt;
                    if (autoWaitTimer >= autoAdvanceDelay)
                        AdvanceLine();
                }

                return;
            }

            // Клик / пробел посреди печати — сразу показать всю строку.
            if (advance)
            {
                RevealAll();
                return;
            }

            float step = autoMode ? autoSecondsPerChar : secondsPerChar;
            typeTimer += dt;
            while (typeTimer >= step && !waitingForAdvance)
            {
                typeTimer -= step;
                RevealNext();
            }
        }

        void ShowLine(int index, bool rememberPrevious)
        {
            ShowLine(activeData, index, rememberPrevious);
        }

        void ShowLine(DialogueData data, int index, bool rememberPrevious)
        {
            if (data == null || index < 0 || index >= data.LineCount)
            {
                EndDialogue();
                return;
            }

            if (rememberPrevious && activeData != null && lineIndex >= 0)
                visited.Add(new Checkpoint(activeData, lineIndex));

            activeData = data;
            lineIndex = index;
            CurrentLine = data.GetLine(index);
            if (CurrentLine == null)
            {
                EndDialogue();
                return;
            }

            typeTimer = 0f;
            autoWaitTimer = 0f;
            waitingForAdvance = false;
            waitingForChoice = false;
            currentLineCommittedToHistory = false;
            visibleChars = 0;
            HideChoices();

            if (speakerText != null)
                speakerText.text = CurrentLine.SpeakerOrNarration;

            if (portraitImage != null)
            {
                bool hasPortrait = CurrentLine.portrait != null;
                portraitImage.gameObject.SetActive(hasPortrait);
                if (hasPortrait)
                    portraitImage.sprite = CurrentLine.portrait;
            }

            if (bodyText != null)
            {
                bodyText.text = CurrentLine.text ?? "";
                bodyText.maxVisibleCharacters = 0;
                bodyText.ForceMeshUpdate();
                totalChars = bodyText.textInfo != null ? bodyText.textInfo.characterCount : (CurrentLine.text ?? "").Length;
            }
            else
            {
                totalChars = (CurrentLine.text ?? "").Length;
            }

            if (totalChars <= 0)
                RevealAll();

            OnLineShown?.Invoke();
        }

        void RevealNext()
        {
            visibleChars++;

            // Как в прототипе: если только что напечатали \n, все сразу следующие \n тоже открываем.
            if (bodyText != null && bodyText.textInfo != null && visibleChars > 0)
            {
                var info = bodyText.textInfo.characterInfo;
                int just = visibleChars - 1;
                if (just < info.Length && info[just].character == '\n')
                {
                    while (visibleChars < totalChars && visibleChars < info.Length && info[visibleChars].character == '\n')
                        visibleChars++;
                }
            }

            if (visibleChars >= totalChars)
            {
                RevealAll();
                return;
            }

            ApplyVisible();
        }

        void RevealAll()
        {
            visibleChars = totalChars;
            ApplyVisible();

            if (CurrentLine != null && CurrentLine.HasChoices)
            {
                waitingForAdvance = false;
                waitingForChoice = true;
                ShowChoices(CurrentLine);
                CommitCurrentLineToHistory();
                return;
            }

            waitingForAdvance = true;
            autoWaitTimer = 0f;
            CommitCurrentLineToHistory();
        }

        void CommitCurrentLineToHistory()
        {
            if (currentLineCommittedToHistory || history == null || CurrentLine == null)
                return;
            history.Add(CurrentLine.SpeakerOrNarration, CurrentLine.text ?? "");
            currentLineCommittedToHistory = true;
        }

        void ApplyVisible()
        {
            if (bodyText != null)
                bodyText.maxVisibleCharacters = Mathf.Clamp(visibleChars, 0, totalChars);
        }

        void AdvanceLine()
        {
            waitingForAdvance = false;
            int next = lineIndex + 1;
            if (CurrentLine != null && CurrentLine.nextLineIndex == -2)
            {
                EndDialogue();
                return;
            }
            if (CurrentLine != null && CurrentLine.nextLineIndex >= 0)
                next = CurrentLine.nextLineIndex;
            if (next >= activeData.LineCount)
            {
                EndDialogue();
                return;
            }

            ShowLine(next, rememberPrevious: true);
        }

        void ShowChoices(DialogueLine line)
        {
            if (choicesRoot == null)
            {
                Debug.LogWarning("DialogueRunner: нет choicesRoot, кнопки выбора показать некуда.", this);
                return;
            }

            HideChoiceTemplate();
            EnsureChoiceButtonCount(line.choices.Count);

            int slot = 0;
            for (int i = 0; i < choicesRoot.childCount; i++)
            {
                Transform child = choicesRoot.GetChild(i);
                if (choiceButtonPrefab != null && child.gameObject == choiceButtonPrefab.gameObject)
                    continue;

                bool used = slot < line.choices.Count;
                child.gameObject.SetActive(used);
                if (!used)
                {
                    slot++;
                    continue;
                }

                Button button = child.GetComponent<Button>();
                if (button == null)
                {
                    slot++;
                    continue;
                }

                TMP_Text label = button.GetComponentInChildren<TMP_Text>();
                if (label != null)
                    label.text = line.choices[slot].text ?? "";

                int captured = slot;
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => SelectChoice(captured));
                slot++;
            }
        }

        void HideChoiceTemplate()
        {
            // Если префаб лежит в сцене как шаблон, прячем его, чтобы он сам не мешался.
            // У ассета из Project scene.IsValid() = false, его не трогаем.
            if (choiceButtonPrefab != null && choiceButtonPrefab.gameObject.scene.IsValid())
                choiceButtonPrefab.gameObject.SetActive(false);
        }

        void EnsureChoiceButtonCount(int count)
        {
            if (choiceButtonPrefab == null)
                return;

            int existing = 0;
            for (int i = 0; i < choicesRoot.childCount; i++)
            {
                if (choicesRoot.GetChild(i).gameObject != choiceButtonPrefab.gameObject)
                    existing++;
            }

            while (existing < count)
            {
                Instantiate(choiceButtonPrefab, choicesRoot).gameObject.SetActive(true);
                existing++;
            }
        }

        void HideChoices()
        {
            if (choicesRoot == null)
                return;
            for (int i = 0; i < choicesRoot.childCount; i++)
            {
                GameObject child = choicesRoot.GetChild(i).gameObject;
                if (choiceButtonPrefab != null && child == choiceButtonPrefab.gameObject)
                    continue;
                child.SetActive(false);
            }
        }

        void SelectChoice(int index)
        {
            if (CurrentLine == null || !CurrentLine.HasChoices)
                return;
            if (index < 0 || index >= CurrentLine.choices.Count)
                return;

            DialogueChoice choice = CurrentLine.choices[index];
            LastChoice = choice;
            waitingForChoice = false;
            HideChoices();

            if (ResolvedState != null)
                ResolvedState.ApplyEffect(choice.effect);

            OnChoiceMade?.Invoke();

            // Сначала другой диалог, потом прыжок по индексу, иначе — следующая реплика.
            if (choice.nextDialogue != null)
            {
                visited.Add(new Checkpoint(activeData, lineIndex));
                ShowLine(choice.nextDialogue, 0, rememberPrevious: false);
                return;
            }

            int next = choice.nextLineIndex >= 0 ? choice.nextLineIndex : lineIndex + 1;
            if (next >= activeData.LineCount)
            {
                EndDialogue();
                return;
            }

            ShowLine(next, rememberPrevious: true);
        }

        void EndDialogue()
        {
            ended = true;
            waitingForAdvance = false;
            waitingForChoice = false;
            HideChoices();
            OnDialogueEnded?.Invoke();
        }

        bool WantsAdvance()
        {
            if (Time.frameCount <= ignoreInputUntilFrame)
                return false;

            if (Input.GetKeyDown(KeyCode.Space))
                return true;

            if (!Input.GetMouseButtonDown(0))
                return false;

            // Клик по кнопке (Назад / История / Авто / выбор) не листает реплику.
            return !IsPointerOverUiButton();
        }

        bool IsPointerOverUiButton()
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null)
                return false;

            var pointer = new PointerEventData(eventSystem) { position = Input.mousePosition };
            raycastBuffer.Clear();
            eventSystem.RaycastAll(pointer, raycastBuffer);
            for (int i = 0; i < raycastBuffer.Count; i++)
            {
                if (raycastBuffer[i].gameObject.GetComponentInParent<Button>() != null)
                    return true;
            }

            return false;
        }

        struct Checkpoint
        {
            public DialogueData data;
            public int lineIndex;

            public Checkpoint(DialogueData data, int lineIndex)
            {
                this.data = data;
                this.lineIndex = lineIndex;
            }
        }
    }
}
