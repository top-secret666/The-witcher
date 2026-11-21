using UnityEngine;
using UnityEngine.Events;
using TMPro;
using Karkas.Awakening;

namespace Karkas.Core
{
    /// <summary>
    /// Пропуск катсцены: можно только через 1,5 с после старта.
    /// Тогда появляется подсказка «Пробел — пропустить».
    /// Откуда: CutsceneSkipPolicy.java.
    /// </summary>
    public class CutsceneSkip : MonoBehaviour
    {
        public const float DefaultDelaySeconds = 1.5f;
        public const string DefaultHint = "Пробел — пропустить";

        [SerializeField] float skipDelaySeconds = DefaultDelaySeconds;
        [Tooltip("Объект подсказки (включается, когда пропуск уже разрешён).")]
        [SerializeField] GameObject hintObject;
        [SerializeField] TMP_Text hintText;
        [SerializeField] string hint = DefaultHint;
        [SerializeField] bool beginOnStart;
        [Tooltip("Во сколько раз таймлайн быстрее стены. Как в прототипе: 16/33. Задержка 1,5 с таймлайна ≈ 3,1 с реальных.")]
        [SerializeField] float timelineSecondsPerWallSecond = WakeTimeline.TimelineSecondsPerWallSecond;

        public UnityEvent OnSkip;

        float elapsed;
        bool skipped;
        bool started;

        public bool CanSkip { get; private set; }
        public bool WasSkipped => skipped;

        void Awake()
        {
            if (hintText != null && !string.IsNullOrEmpty(hint))
                hintText.text = hint;
            HideHint();
        }

        void Start()
        {
            if (beginOnStart)
                Begin();
        }

        void Update()
        {
            if (!started || skipped)
                return;

            float rate = timelineSecondsPerWallSecond > 0.01f
                ? timelineSecondsPerWallSecond
                : WakeTimeline.TimelineSecondsPerWallSecond;
            elapsed += Time.deltaTime * rate;
            if (!CanSkip && elapsed >= skipDelaySeconds)
            {
                CanSkip = true;
                ShowHint();
            }

            if (CanSkip && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)))
                Skip();
        }

        void OnDisable()
        {
            HideHint();
        }

        /// <summary>Сбросить таймер и начать ждать пропуск (в начале пробуждения).</summary>
        public void Begin()
        {
            enabled = true;
            started = true;
            skipped = false;
            CanSkip = false;
            elapsed = 0f;
            HideHint();
        }

        public void Skip()
        {
            if (!CanSkip || skipped)
                return;

            skipped = true;
            started = false;
            HideHint();
            OnSkip?.Invoke();
        }

        /// <summary>Остановить ожидание пропуска, когда сцена сама закончилась.</summary>
        public void StopSkip()
        {
            started = false;
            CanSkip = false;
            HideHint();
        }

        void ShowHint()
        {
            if (hintObject != null)
                hintObject.SetActive(true);
        }

        void HideHint()
        {
            if (hintObject != null)
                hintObject.SetActive(false);
        }
    }
}
