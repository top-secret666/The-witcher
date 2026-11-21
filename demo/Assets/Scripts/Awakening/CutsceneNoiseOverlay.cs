using UnityEngine;
using UnityEngine.UI;

namespace Karkas.Awakening
{
    /// <summary>
    /// Точная копия CutsceneNoiseOverlay.java: 8 кадров, плотность 0,0025,
    /// тон 90–169, альфа 28–67, красная полоса с p=0,35.
    /// Рисуется на виртуальный кадр 480×360 (как в Java: 0,0,sw,sh)
    /// с SRC_OVER и составной альфой strength * 0,55.
    /// Кадры меняются раз в 16 мс, не каждый кадр Unity.
    /// </summary>
    [RequireComponent(typeof(RawImage))]
    public class CutsceneNoiseOverlay : MonoBehaviour
    {
        public const int FrameCount = 8;

        RawImage image;
        Texture2D[] frames;
        int frameIndex;
        int lastTick = -1;

        void Awake()
        {
            image = GetComponent<RawImage>();
            image.raycastTarget = false;
            image.color = Color.white;
            image.material = null;
            Bake(WakeTimeline.VirtualWidth, WakeTimeline.VirtualHeight);
        }

        public void Apply(float openT, float strength, float seconds)
        {
            bool show = openT > WakeVision.HideOpenThreshold && strength > 0f;
            if (image != null)
                image.enabled = show;
            if (!show || frames == null || frames.Length == 0)
                return;

            // Java: AlphaComposite.SRC_OVER, extra alpha = strength * 0.55,
            // пиксели уже с альфой 28–67/255. Итоговая альфа точки ≈ (28..67)/255 * strength * 0.55.
            Color c = Color.white;
            c.a = Mathf.Clamp01(strength * 0.55f);
            image.color = c;
            image.texture = frames[frameIndex];

            int tick = WakeTimeline.QuantizeMs(seconds);
            if (tick != lastTick)
            {
                lastTick = tick;
                frameIndex = (frameIndex + 1) % frames.Length;
            }
        }

        void Bake(int width, int height)
        {
            frames = new Texture2D[FrameCount];
            for (int i = 0; i < FrameCount; i++)
                frames[i] = BakeFrame(width, height, 31 + i * 97);
        }

        static Texture2D BakeFrame(int width, int height, int seed)
        {
            // linear=false: значения 90–169 — это sRGB, как байты в Java.
            var tex = new Texture2D(width, height, TextureFormat.ARGB32, false, false)
            {
                name = "CutsceneNoise_" + seed,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                alphaIsTransparency = true
            };

            var pixels = new Color32[width * height];
            var rng = new JavaRandom(seed);
            int density = Mathf.Max(1, Mathf.RoundToInt(width * height * 0.0025f));
            int count = pixels.Length;
            for (int i = 0; i < density; i++)
            {
                int idx = rng.NextInt(count);
                byte tone = (byte)(90 + rng.NextInt(80));
                byte alpha = (byte)(28 + rng.NextInt(40));
                pixels[idx] = new Color32(tone, tone, tone, alpha);
            }

            if (rng.NextFloat() < 0.35f)
            {
                int bandY = rng.NextInt(height);
                // Texture2D y=0 снизу; в Java y=0 сверху.
                int unityY = height - 1 - bandY;
                int row = unityY * width;
                var red = new Color32(200, 60, 60, 35);
                for (int x = 0; x < width; x++)
                    pixels[row + x] = red;
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }

        void OnDestroy()
        {
            if (frames == null)
                return;
            for (int i = 0; i < frames.Length; i++)
            {
                if (frames[i] != null)
                    Destroy(frames[i]);
            }
        }
    }
}
