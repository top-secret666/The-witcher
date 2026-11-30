using UnityEngine;
using UnityEngine.UI;

namespace Karkas.Awakening
{
    /// <summary>
    /// Показывает виртуальный кадр (сейчас 640×360, 16:9) на весь экран: cover, без полей.
    /// На 1920×1080 это ровно ×3, Point-фильтр. На других разрешениях масштаб может быть дробным.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class IntegerLetterbox : MonoBehaviour
    {
        [SerializeField] int virtualWidth = WakeTimeline.VirtualWidth;
        [SerializeField] int virtualHeight = WakeTimeline.VirtualHeight;

        RectTransform rt;
        Canvas canvas;
        int lastW = -1;
        int lastH = -1;

        void Awake()
        {
            rt = transform as RectTransform;
            canvas = GetComponentInParent<Canvas>();
            // Старый материал RetroPresent выжигал кадр и сыпал зерно на весь 480×360.
            var raw = GetComponent<RawImage>();
            if (raw != null && raw.material != null && raw.material.shader != null)
            {
                string shaderName = raw.material.shader.name;
                if (shaderName == "Karkas/RetroPresent" || shaderName == "Karkas/WakeGaussianBlur")
                    raw.material = null;
            }
            Apply(true);
        }

        void OnEnable()
        {
            Apply(true);
        }

        void LateUpdate()
        {
            Apply(false);
        }

        void OnRectTransformDimensionsChange()
        {
            if (isActiveAndEnabled)
                Apply(true);
        }

        void Apply(bool force)
        {
            if (rt == null)
                rt = transform as RectTransform;
            if (canvas == null)
                canvas = GetComponentInParent<Canvas>();

            int w;
            int h;
            if (canvas != null)
            {
                Rect pixel = canvas.pixelRect;
                w = Mathf.Max(1, Mathf.RoundToInt(pixel.width));
                h = Mathf.Max(1, Mathf.RoundToInt(pixel.height));
            }
            else
            {
                w = Mathf.Max(1, Screen.width);
                h = Mathf.Max(1, Screen.height);
            }

            if (!force && w == lastW && h == lastH)
                return;
            lastW = w;
            lastH = h;

            // Cover: заполняем экран по большей из сторон, лишнее обрезается краем экрана.
            float sx = w / (float)virtualWidth;
            float sy = h / (float)virtualHeight;
            float scale = Mathf.Max(sx, sy);
            if (scale < 0.0001f)
                scale = 1f;
            float canvasScale = canvas != null && canvas.scaleFactor > 0.0001f ? canvas.scaleFactor : 1f;

            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.localScale = Vector3.one;
            rt.sizeDelta = new Vector2(virtualWidth * scale, virtualHeight * scale) / canvasScale;
        }
    }
}
