using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using Karkas.Core;

namespace Karkas.Awakening
{
    /// <summary>
    /// Пробуждение строго по WakeAwakeningTimeline.java: веки, резкость, туман, шум.
    /// Идёт в реальном темпе прототипа (тик 16 мс на цикле 33 мс → 6,6 с).
    /// В конце и при пропуске остаёмся на чёрном экране, следующую сцену не грузим.
    /// </summary>
    public class AwakeningSequence : MonoBehaviour
    {
        public const float PrototypeDurationSeconds = WakeTimeline.DurationSeconds;

        [Header("Веки")]
        [SerializeField] EyelidGraphic eyelids;

        [Header("Тайминг")]
        [Tooltip("Длина таймлайна в «игровых» секундах (в прототипе 3,2). Реальное время длиннее.")]
        [SerializeField] float duration = PrototypeDurationSeconds;
        [Tooltip("Тиков прототипа в одну реальную секунду. Timer(33) → 1000/33 ≈ 30,3.")]
        [SerializeField] float ticksPerSecond = WakeTimeline.TicksPerSecond;

        [Header("Картинка")]
        [SerializeField] WakeVision vision;
        [SerializeField] CutsceneNoiseOverlay noise;

        [Header("Пропуск")]
        [SerializeField] CutsceneSkip cutsceneSkip;
        [SerializeField] bool playOnStart = true;
        [Tooltip("Сейчас выключено: после пробуждения остаёмся на чёрном, диалог не грузим.")]
        [SerializeField] bool loadNextOnFinished;

        [Tooltip("Вызывается, когда сцена закончилась или её пропустили. Глаза в этот момент закрыты.")]
        public UnityEvent OnFinished;

        bool running;
        bool finished;
        Coroutine playRoutine;

        public float CurrentOpen { get; private set; }

        void Awake()
        {
            if (eyelids == null)
                eyelids = GetComponentInChildren<EyelidGraphic>(true);
            if (vision == null)
                vision = GetComponentInChildren<WakeVision>(true);
            if (noise == null)
                noise = GetComponentInChildren<CutsceneNoiseOverlay>(true);
        }

        void Start()
        {
            ApplyFrame(0f);

            if (cutsceneSkip != null)
                cutsceneSkip.OnSkip.AddListener(Skip);

            if (playOnStart)
                Play();
        }

        void OnDestroy()
        {
            if (cutsceneSkip != null)
                cutsceneSkip.OnSkip.RemoveListener(Skip);
        }

        void Reset()
        {
            duration = PrototypeDurationSeconds;
            ticksPerSecond = WakeTimeline.TicksPerSecond;
            loadNextOnFinished = false;
        }

        float TimelineRate()
        {
            float tps = ticksPerSecond > 0.01f ? ticksPerSecond : WakeTimeline.TicksPerSecond;
            return tps * (WakeTimeline.MsPerTick / 1000f);
        }

        public void Play()
        {
            if (playRoutine != null)
                StopCoroutine(playRoutine);

            finished = false;
            running = true;
            ApplyFrame(0f);

            if (cutsceneSkip != null)
                cutsceneSkip.Begin();

            playRoutine = StartCoroutine(PlayRoutine());
        }

        /// <summary>Пропуск: сразу выходим из сцены, глаза не открываем.</summary>
        public void Skip()
        {
            if (!running || finished)
                return;
            if (cutsceneSkip != null && !cutsceneSkip.CanSkip)
                return;

            if (playRoutine != null)
            {
                StopCoroutine(playRoutine);
                playRoutine = null;
            }

            playRoutine = StartCoroutine(CompleteRoutine(waitFrame: false));
        }

        IEnumerator PlayRoutine()
        {
            float t = 0f;
            float total = Mathf.Max(0.01f, duration);

            while (t < total)
            {
                ApplyFrame(t);
                t += Time.deltaTime * TimelineRate();
                yield return null;
            }

            ApplyFrame(total);
            playRoutine = null;
            yield return CompleteRoutine(waitFrame: true);
        }

        void ApplyFrame(float seconds)
        {
            float open = WakeTimeline.EyelidOpen(seconds);
            CurrentOpen = open;
            if (eyelids != null)
                eyelids.Openness = open;

            float sharpness = WakeTimeline.Sharpness(seconds);
            if (vision != null)
                vision.Apply(open, sharpness);

            float noiseStrength = WakeTimeline.NoiseStrength(seconds);
            if (noise != null)
                noise.Apply(open, noiseStrength, seconds);
        }

        IEnumerator CompleteRoutine(bool waitFrame)
        {
            if (finished)
                yield break;

            running = false;
            finished = true;
            ApplyFrame(WakeTimeline.DurationSeconds);

            if (cutsceneSkip != null)
                cutsceneSkip.StopSkip();

            if (waitFrame)
                yield return null;

            OnFinished?.Invoke();
            if (GameFlow.Instance != null)
                GameFlow.Instance.LoadNext();
            else
                SceneManager.LoadScene("02_Swamp");
        }
    }
}
