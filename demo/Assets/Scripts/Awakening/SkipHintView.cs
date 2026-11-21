using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Karkas.Awakening
{
    /// <summary>
    /// Подсказка «Пробел — пропустить»: цвет текста (210,215,225), общая альфа 0,82.
    /// Если есть кинематографические полосы — текст по центру нижней полосы, без тёмной плашки.
    /// Иначе остаётся старая раскладка прототипа (baseline y = sh-10 и плашка).
    /// </summary>
    public class SkipHintView : MonoBehaviour
    {
        public const float BaselineFromBottom = 10f;
        public const float PlatePadX = 6f;
        public const float PlatePadTop = 2f;
        public const float PlateExtraHeight = 2f;
        public const float CompositeAlpha = 0.82f;
        public const int CornerRadius = 4;

        static readonly Color TextColor = new Color(210f / 255f, 215f / 255f, 225f / 255f, 1f);
        static readonly Color PlateColor = new Color(8f / 255f, 8f / 255f, 10f / 255f, 180f / 255f);

        [SerializeField] TextMeshProUGUI label;
        [SerializeField] Image plate;
        [SerializeField] CanvasGroup canvasGroup;
        [SerializeField] CinematicBars bars;

        Sprite plateSprite;

        void Awake()
        {
            if (label == null)
                label = GetComponentInChildren<TextMeshProUGUI>(true);
            if (canvasGroup == null)
                canvasGroup = GetComponent<CanvasGroup>();
            if (bars == null)
            {
                bars = GetComponentInParent<CinematicBars>();
                if (bars == null)
                {
                    var canvas = GetComponentInParent<Canvas>();
                    if (canvas != null)
                        bars = canvas.GetComponentInChildren<CinematicBars>(true);
                }
            }

            if (canvasGroup != null)
                canvasGroup.alpha = CompositeAlpha;

            if (label != null)
            {
                label.color = TextColor;
                label.fontSize = 10f;
                label.raycastTarget = false;
#if UNITY_6000_0_OR_NEWER
                label.textWrappingMode = TextWrappingModes.NoWrap;
#else
                label.enableWordWrapping = false;
#endif
                label.overflowMode = TextOverflowModes.Overflow;
            }

            if (plate != null)
            {
                plate.raycastTarget = false;
                plate.color = PlateColor;
            }

            Layout();
        }

        void OnRectTransformDimensionsChange()
        {
            if (isActiveAndEnabled)
                Layout();
        }

        void OnEnable()
        {
            Layout();
        }

        public void Layout()
        {
            if (label == null)
                return;

            if (bars != null)
            {
                LayoutOnBottomBar();
                return;
            }

            LayoutLegacy();
        }

        void LayoutOnBottomBar()
        {
            if (plate != null)
                plate.enabled = false;

            label.alignment = TextAlignmentOptions.Center;
            label.ForceMeshUpdate();
            float width = Mathf.Max(1f, label.preferredWidth);
            float height = Mathf.Max(1f, label.preferredHeight);

            float barHeight = bars.BarHeight;
            var textRt = label.rectTransform;
            textRt.anchorMin = new Vector2(0.5f, 0f);
            textRt.anchorMax = new Vector2(0.5f, 0f);
            textRt.pivot = new Vector2(0.5f, 0.5f);
            textRt.anchoredPosition = new Vector2(0f, barHeight * 0.5f);
            textRt.sizeDelta = new Vector2(width + 2f, height + 2f);
        }

        void LayoutLegacy()
        {
            label.alignment = TextAlignmentOptions.Bottom;
            label.ForceMeshUpdate();
            float width = Mathf.Max(1f, label.preferredWidth);
            float ascent = Ascent(label);
            float descent = Descent(label);
            float fontHeight = Mathf.Max(1f, ascent + descent);

            var textRt = label.rectTransform;
            textRt.anchorMin = new Vector2(0.5f, 0f);
            textRt.anchorMax = new Vector2(0.5f, 0f);
            textRt.pivot = new Vector2(0.5f, 0f);
            // Нижняя точка прямоугольника так, чтобы baseline оказался на 10 px от низа.
            textRt.anchoredPosition = new Vector2(0f, BaselineFromBottom - descent);
            textRt.sizeDelta = new Vector2(width + 2f, fontHeight + 4f);

            if (plate == null)
                return;

            plate.enabled = true;
            plate.color = PlateColor;
            plate.sprite = EnsurePlateSprite();
            plate.type = Image.Type.Sliced;
            plate.pixelsPerUnitMultiplier = 1f;

            var plateRt = plate.rectTransform;
            plateRt.anchorMin = new Vector2(0.5f, 0f);
            plateRt.anchorMax = new Vector2(0.5f, 0f);
            plateRt.pivot = new Vector2(0.5f, 0f);
            // Java: fillRoundRect(x-6, y-ascent-2, width+12, height+2, 4, 4), y = baseline.
            float plateBottom = BaselineFromBottom - ascent - PlatePadTop;
            plateRt.anchoredPosition = new Vector2(0f, plateBottom);
            plateRt.sizeDelta = new Vector2(width + PlatePadX * 2f, fontHeight + PlateExtraHeight);
        }

        static float Scale(TMP_Text tmp)
        {
            if (tmp.font == null)
                return 1f;
            float point = tmp.font.faceInfo.pointSize;
            if (point <= 0f)
                point = 10f;
            return tmp.fontSize / point;
        }

        static float Ascent(TMP_Text tmp)
        {
            if (tmp.font == null)
                return tmp.fontSize * 0.8f;
            return Mathf.Abs(tmp.font.faceInfo.ascentLine) * Scale(tmp);
        }

        static float Descent(TMP_Text tmp)
        {
            if (tmp.font == null)
                return tmp.fontSize * 0.2f;
            return Mathf.Abs(tmp.font.faceInfo.descentLine) * Scale(tmp);
        }

        Sprite EnsurePlateSprite()
        {
            if (plateSprite != null)
                return plateSprite;

            const int size = 16;
            const int r = CornerRadius;
            var tex = new Texture2D(size, size, TextureFormat.ARGB32, false)
            {
                name = "SkipHintPlate",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            var pixels = new Color32[size * size];
            var on = new Color32(255, 255, 255, 255);
            var off = new Color32(255, 255, 255, 0);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool inside =
                        InsideCorner(x, y, r, r, r) &&
                        InsideCorner(x, y, size - 1 - r, r, r) &&
                        InsideCorner(x, y, r, size - 1 - r, r) &&
                        InsideCorner(x, y, size - 1 - r, size - 1 - r, r);
                    pixels[y * size + x] = inside ? on : off;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            plateSprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                1f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(r, r, r, r));
            return plateSprite;
        }

        static bool InsideCorner(int x, int y, int cx, int cy, int radius)
        {
            // Outside the corner quadrant: always filled.
            if ((x >= radius && x <= 15 - radius) || (y >= radius && y <= 15 - radius))
                return true;
            int dx = x - cx;
            int dy = y - cy;
            return dx * dx + dy * dy <= radius * radius;
        }

        void OnDestroy()
        {
            if (plateSprite == null)
                return;
            Texture tex = plateSprite.texture;
            Destroy(plateSprite);
            if (tex != null)
                Destroy(tex);
        }
    }
}
