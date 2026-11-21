using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Karkas.Core;

namespace Karkas.Awakening
{
    /// <summary>
    /// Анимация век: чёрный экран → приоткрыл → закрыл → медленно открыл → моргнул.
    /// Глаза остаются открытыми, чтобы сразу начался диалог.
    /// Откуда: WakeAwakeningTimeline.java, EyesAwakeningController.java.
    /// </summary>
    public class AwakeningSequence : MonoBehaviour
    {
        public const float PrototypeDurationSeconds = 3.2f;

        [Header("Веки")]
        [Tooltip("Верхнее веко. Якорь сверху, высота около половины экрана.")]
        [SerializeField] RectTransform lidTop;
        [Tooltip("Нижнее веко. Якорь снизу, высота около половины экрана.")]
        [SerializeField] RectTransform lidBottom;

        [Header("Тайминг")]
        [Tooltip("Длина сцены в секундах. В прототипе 3,2 с.")]
        [SerializeField] float duration = PrototypeDurationSeconds;
        [Tooltip("0 = глаза закрыты, 1 = открыты. Если кривая пустая, подставится кривая из прототипа.")]
        [SerializeField] AnimationCurve openCurve;

        [Header("Резкость (по желанию)")]
        [Tooltip("Оверлей размытия: alpha = 1 минус резкость. Можно не назначать.")]
        [SerializeField] CanvasGroup blurGroup;
        [Tooltip("Картинка с материалом, у которого есть float-параметр резкости. Можно не назначать.")]
        [SerializeField] Graphic blurGraphic;
        [SerializeField] string sharpnessProperty = "_Sharpness";

        [Header("Пропуск")]
        [Tooltip("Если задан, пробел после 1,5 с сразу открывает глаза.")]
        [SerializeField] CutsceneSkip cutsceneSkip;
        [SerializeField] bool playOnStart = true;

        [Tooltip("Вызывается, когда веки открыты и сцена закончилась (или её пропустили).")]
        public UnityEvent OnFinished;

        float topHeight;
        float bottomHeight;
        int sharpnessId;
        bool running;
        bool finished;
        Coroutine playRoutine;

        /// <summary>0 = закрыто, 1 = открыто. Нужно, чтобы проверить анимацию в Play Mode.</summary>
        public float CurrentOpen { get; private set; }

        void Awake()
        {
            EnsureDefaultCurve();
            if (!string.IsNullOrEmpty(sharpnessProperty))
                sharpnessId = Shader.PropertyToID(sharpnessProperty);
        }

        void Start()
        {
            CacheLidSizes();
            ApplyOpen(0f);
            ApplySharpness(0f);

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
            openCurve = CreateDefaultOpenCurve();
        }

        /// <summary>Запустить пробуждение с начала.</summary>
        public void Play()
        {
            if (playRoutine != null)
                StopCoroutine(playRoutine);

            finished = false;
            running = true;
            CacheLidSizes();
            ApplyOpen(0f);
            ApplySharpness(0f);

            if (cutsceneSkip != null)
                cutsceneSkip.Begin();

            playRoutine = StartCoroutine(PlayRoutine());
        }

        /// <summary>Пропуск: глаза сразу открыты, резкость полная.</summary>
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

            ApplyOpen(1f);
            ApplySharpness(1f);
            Complete();
        }

        IEnumerator PlayRoutine()
        {
            EnsureDefaultCurve();
            float t = 0f;
            float total = Mathf.Max(0.01f, duration);

            while (t < total)
            {
                ApplyFrame(t);
                t += Time.deltaTime;
                yield return null;
            }

            ApplyFrame(total);
            playRoutine = null;
            Complete();
        }

        void ApplyFrame(float seconds)
        {
            float open = Mathf.Clamp01(openCurve.Evaluate(seconds));
            ApplyOpen(open);
            ApplySharpness(ComputeSharpness(seconds, open));
        }

        void ApplyOpen(float open)
        {
            CurrentOpen = open;
            // Высота века уменьшается, когда глаза открываются. Так не важно, куда сдвинут якорь.
            if (lidTop != null)
                lidTop.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, topHeight * (1f - open));
            if (lidBottom != null)
                lidBottom.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, bottomHeight * (1f - open));
        }

        void ApplySharpness(float sharpness)
        {
            if (blurGroup != null)
                blurGroup.alpha = 1f - sharpness;

            if (blurGraphic != null && sharpnessId != 0)
            {
                Material material = blurGraphic.material;
                if (material != null && material.HasProperty(sharpnessId))
                    material.SetFloat(sharpnessId, sharpness);
            }
        }

        /// <summary>
        /// Резкость из WakeAwakeningTimeline.sharpness.
        /// Отличие: после моргания резкость остаётся 1, а не падает (веки больше не закрываем).
        /// </summary>
        static float ComputeSharpness(float seconds, float open)
        {
            if (open < 0.04f || seconds < 0.68f)
                return 0f;

            float clarity;
            if (seconds < 2f)
            {
                float u = (seconds - 0.68f) / (2f - 0.68f);
                clarity = EaseOutCubic(u);
            }
            else if (seconds < 2.4f)
            {
                float u = (seconds - 2f) / 0.4f;
                clarity = 0.78f + 0.22f * EaseOutCubic(u);
            }
            else
            {
                clarity = 1f;
            }

            return Mathf.Clamp01(clarity * Mathf.Min(1f, open * 1.2f));
        }

        static float EaseOutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            float inv = 1f - t;
            return 1f - inv * inv * inv;
        }

        void Complete()
        {
            if (finished)
                return;

            running = false;
            finished = true;
            CurrentOpen = 1f;

            if (cutsceneSkip != null)
                cutsceneSkip.StopSkip();

            OnFinished?.Invoke();
        }

        void CacheLidSizes()
        {
            Canvas.ForceUpdateCanvases();
            const float fallback = 540f; // половина экрана 1920×1080, как в плане сцены
            if (lidTop != null)
                topHeight = lidTop.rect.height > 1f ? lidTop.rect.height : fallback;
            if (lidBottom != null)
                bottomHeight = lidBottom.rect.height > 1f ? lidBottom.rect.height : fallback;
        }

        void EnsureDefaultCurve()
        {
            if (openCurve == null || openCurve.length == 0)
                openCurve = CreateDefaultOpenCurve();
            openCurve.preWrapMode = WrapMode.ClampForever;
            openCurve.postWrapMode = WrapMode.ClampForever;
        }

        /// <summary>
        /// Ключи как в прототипе, но последний кадр открыт (в Java в конце веки закрывались).
        /// 0–0,35 чёрный; к 0,52 приоткрыты (~0,32); к 0,68 закрыты;
        /// к 2,0 открыты; 2,0–2,4 моргание; до 3,2 остаются открытыми.
        /// </summary>
        public static AnimationCurve CreateDefaultOpenCurve()
        {
            var curve = new AnimationCurve(
                new Keyframe(0f, 0f),
                new Keyframe(0.35f, 0f),
                new Keyframe(0.52f, 0.32f),
                new Keyframe(0.68f, 0f),
                new Keyframe(2.0f, 1f),
                new Keyframe(2.2f, 0.6f),
                new Keyframe(2.4f, 1f),
                new Keyframe(3.2f, 1f));
            SetLinearTangents(curve);
            curve.preWrapMode = WrapMode.ClampForever;
            curve.postWrapMode = WrapMode.ClampForever;
            return curve;
        }

        // Линейные касательные, чтобы кривая не «вылезала» ниже 0 и выше 1.
        static void SetLinearTangents(AnimationCurve curve)
        {
            for (int i = 0; i < curve.length; i++)
            {
                Keyframe key = curve[i];
                if (i > 0)
                {
                    Keyframe prev = curve[i - 1];
                    float dt = key.time - prev.time;
                    key.inTangent = dt > 0.0001f ? (key.value - prev.value) / dt : 0f;
                }
                else
                {
                    key.inTangent = 0f;
                }

                if (i < curve.length - 1)
                {
                    Keyframe next = curve[i + 1];
                    float dt = next.time - key.time;
                    key.outTangent = dt > 0.0001f ? (next.value - key.value) / dt : 0f;
                }
                else
                {
                    key.outTangent = 0f;
                }

                curve.MoveKey(i, key);
            }
        }
    }
}
