using UnityEngine;
using UnityEngine.UI;

namespace Karkas.Awakening
{
    /// <summary>
    /// Точная копия WakeVisionRenderer.java:
    /// bilinear downscale (2..7) и bilinear upscale, без квантования картинки попиксельно,
    /// кэш по bucket = round(sharp*8). Туман только на прямоугольнике леса.
    /// </summary>
    public class WakeVision : MonoBehaviour
    {
        public const float HideOpenThreshold = 0.03f;

        [SerializeField] RawImage forestImage;
        [SerializeField] Texture sourceTexture;
        [SerializeField] Graphic fogGraphic;
        [SerializeField] GameObject forestRoot;
        [SerializeField] VideoHideOnEnd videoEnd;

        static readonly Color32 FogColor = new Color32(4, 3, 2, 255);

        RenderTexture blurred;
        int lastBucket = int.MinValue;
        Texture lastSource;
        bool warnedBlit;

        public void SetSource(Texture texture)
        {
            sourceTexture = texture;
        }

        public void Apply(float openT, float sharpness)
        {
            bool show = openT > HideOpenThreshold && (videoEnd == null || !videoEnd.Finished);
            if (forestRoot != null)
                forestRoot.SetActive(show);
            else if (forestImage != null)
                forestImage.enabled = show;

            if (!show)
            {
                SetFog(0f);
                return;
            }

            Texture source = ActiveSource();
            if (source == null)
            {
                SetFog(0f);
                return;
            }

            if (sharpness >= 0.97f)
            {
                if (forestImage != null)
                    forestImage.texture = source;
            }
            else if (BlitSoft(source, sharpness))
            {
                if (forestImage != null)
                    forestImage.texture = blurred;
            }
            else if (forestImage != null)
            {
                forestImage.texture = source;
            }

            SetFog(WakeTimeline.FogAmount(sharpness));
        }

        Texture ActiveSource()
        {
            if (sourceTexture != null)
                return sourceTexture;
            return forestImage != null ? forestImage.texture : null;
        }

        bool BlitSoft(Texture source, float sharpness)
        {
            int w = source.width;
            int h = source.height;
            if (w <= 0 || h <= 0)
                return false;

            int bucket = WakeTimeline.SharpnessBucket(sharpness);
            if (blurred != null && lastSource == source && lastBucket == bucket)
                return true;

            if (!EnsureBlurred(source, w, h))
                return false;

            int down = WakeTimeline.DownscaleFactor(sharpness);
            int dw = Mathf.Max(1, w / down);
            int dh = Mathf.Max(1, h / down);

            RenderTextureReadWrite rw = ReadWriteOf(source);
            RenderTexture tmp = RenderTexture.GetTemporary(dw, dh, 0, RenderTextureFormat.ARGB32, rw);
            tmp.filterMode = FilterMode.Bilinear;
            tmp.wrapMode = TextureWrapMode.Clamp;

            RenderTexture prev = RenderTexture.active;
            // Встроенный Blit учитывает sRGB/Linear. Без своих шейдеров — меньше риск выжечь картинку.
            Graphics.Blit(source, tmp);
            Graphics.Blit(tmp, blurred);
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(tmp);

            lastSource = source;
            lastBucket = bucket;
            return true;
        }

        bool EnsureBlurred(Texture source, int w, int h)
        {
            if (blurred != null && blurred.width == w && blurred.height == h)
                return true;

            ReleaseBlurred();
            RenderTextureReadWrite rw = ReadWriteOf(source);
            blurred = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32, rw)
            {
                name = "ForestBlurred",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                antiAliasing = 1,
                useMipMap = false,
                autoGenerateMips = false
            };
            if (!blurred.Create())
            {
                if (!warnedBlit)
                {
                    Debug.LogWarning("WakeVision: не удалось создать RenderTexture для размытия.", this);
                    warnedBlit = true;
                }
                ReleaseBlurred();
                return false;
            }

            return true;
        }

        static RenderTextureReadWrite ReadWriteOf(Texture source)
        {
            var rt = source as RenderTexture;
            if (rt != null)
                return rt.sRGB ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear;
            return RenderTextureReadWrite.sRGB;
        }

        void SetFog(float amount)
        {
            if (fogGraphic == null)
                return;

            // Java: SRC_OVER с alpha=fog и непрозрачным цветом (4,3,2).
            var c = (Color)FogColor;
            c.a = Mathf.Clamp01(amount);
            fogGraphic.color = c;
            fogGraphic.enabled = amount > 0.001f;
        }

        void ReleaseBlurred()
        {
            if (blurred == null)
                return;
            blurred.Release();
            Destroy(blurred);
            blurred = null;
            lastBucket = int.MinValue;
            lastSource = null;
        }

        void OnDestroy()
        {
            ReleaseBlurred();
        }
    }
}
