using UnityEngine;

namespace Karkas.Awakening
{
    /// <summary>
    /// Точная копия WakeAwakeningTimeline.java.
    /// Шаг таймлайна 16 мс, но игровой цикл прототипа — javax.swing.Timer(33)
    /// (GameWindow.java). 200 тиков × 33 мс = 6,6 с реального времени.
    /// Виртуальный кадр для Unity 16:9 — 640×360 (в Java окно было 480×360 ×2).
    /// </summary>
    public static class WakeTimeline
    {
        public const float DurationSeconds = 3.2f;
        public const float DurationMs = 3200f;
        public const int MsPerTick = 16;
        /// <summary>Интервал игрового цикла прототипа, мс (new Timer(33, ...) в GameWindow).</summary>
        public const float GameLoopIntervalMs = 33f;
        /// <summary>Сколько секунд таймлайна проходит за одну секунду реального времени (16/33).</summary>
        public const float TimelineSecondsPerWallSecond = MsPerTick / GameLoopIntervalMs;
        /// <summary>Реальная длина сцены: 3,2 × 33/16 = 6,6 с.</summary>
        public const float DurationWallSeconds = DurationSeconds * GameLoopIntervalMs / MsPerTick;
        /// <summary>Тиков в секунду реального времени, 1000/33 ≈ 30,303.</summary>
        public const float TicksPerSecond = 1000f / GameLoopIntervalMs;
        /// <summary>Скорость видео, чтобы mp4 шёл в том же темпе, что гифка на тиках по 33 мс.</summary>
        public const float VideoPlaybackSpeed = TimelineSecondsPerWallSecond;

        public const float TBlack = 350f;
        public const float TQuickOpen = 520f;
        public const float TQuickClose = 680f;
        public const float TSlowOpen = 2000f;
        public const float TBlink = 2400f;
        public const float TSlowClose = 3200f;

        public const int VirtualWidth = 640;
        public const int VirtualHeight = 360;

        public static int QuantizeMs(float seconds)
        {
            int ms = Mathf.FloorToInt(seconds * 1000f);
            ms = Mathf.Clamp(ms, 0, (int)DurationMs);
            return (ms / MsPerTick) * MsPerTick;
        }

        public static float EyelidOpen(float seconds)
        {
            return EyelidOpenMs(QuantizeMs(seconds));
        }

        public static float Sharpness(float seconds)
        {
            return SharpnessMs(QuantizeMs(seconds));
        }

        public static float NoiseStrength(float seconds)
        {
            return NoiseStrengthMs(QuantizeMs(seconds));
        }

        public static float FogAmount(float sharpness)
        {
            if (sharpness >= 0.55f)
                return 0f;
            return (0.55f - sharpness) * 0.45f;
        }

        /// <summary>WakeVisionRenderer: down = max(2, round(2 + (1-sharp)*5)). Кэш ключ — bucket = round(sharp*8).</summary>
        public static int DownscaleFactor(float sharpness)
        {
            float blur = 1f - Mathf.Clamp01(sharpness);
            return Mathf.Max(2, Mathf.RoundToInt(2f + blur * 5f));
        }

        public static int SharpnessBucket(float sharpness)
        {
            return Mathf.RoundToInt(sharpness * 8f);
        }

        public static float EyelidOpenMs(float ms)
        {
            ms = Mathf.Clamp(ms, 0f, DurationMs);
            if (ms < TBlack)
                return 0f;
            if (ms < TQuickOpen)
            {
                float t = (ms - TBlack) / (TQuickOpen - TBlack);
                return EaseOutCubic(t) * 0.32f;
            }
            if (ms < TQuickClose)
            {
                float t = (ms - TQuickOpen) / (TQuickClose - TQuickOpen);
                return 0.32f * (1f - EaseInCubic(t));
            }
            if (ms < TSlowOpen)
            {
                float t = (ms - TQuickClose) / (TSlowOpen - TQuickClose);
                return EaseOutCubic(t);
            }
            if (ms < TBlink)
                return BlinkPulse(ms - TSlowOpen, TBlink - TSlowOpen);
            if (ms < TSlowClose)
            {
                float t = (ms - TBlink) / (TSlowClose - TBlink);
                return 1f - EaseInCubic(t);
            }

            return 0f;
        }

        public static float SharpnessMs(float ms)
        {
            float open = EyelidOpenMs(ms);
            if (open < 0.04f || ms < TQuickClose)
                return 0f;

            float clarity;
            if (ms < TSlowOpen)
                clarity = EaseOutCubic((ms - TQuickClose) / (TSlowOpen - TQuickClose));
            else if (ms < TBlink)
                clarity = 0.78f + 0.22f * EaseOutCubic((ms - TSlowOpen) / (TBlink - TSlowOpen));
            else if (ms < TSlowClose)
                clarity = 1f - EaseInCubic((ms - TBlink) / (TSlowClose - TBlink)) * 0.5f;
            else
                clarity = 0f;

            return Mathf.Clamp01(clarity * Mathf.Min(1f, open * 1.2f));
        }

        public static float NoiseStrengthMs(float ms)
        {
            float sharp = SharpnessMs(ms);
            float open = EyelidOpenMs(ms);
            if (open < 0.04f)
                return 0.35f;
            return Mathf.Max(0.06f, (1f - sharp) * 0.88f + 0.08f);
        }

        static float BlinkPulse(float offset, float duration)
        {
            float t = offset / duration;
            if (t < 0.45f)
                return 1f - EaseInCubic(t / 0.45f) * 0.68f;
            return EaseOutCubic((t - 0.45f) / 0.55f);
        }

        public static float EaseOutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            float inv = 1f - t;
            return 1f - inv * inv * inv;
        }

        public static float EaseInCubic(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * t;
        }
    }
}
