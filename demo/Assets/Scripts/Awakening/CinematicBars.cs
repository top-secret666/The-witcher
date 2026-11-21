using UnityEngine;
using UnityEngine.UI;

namespace Karkas.Awakening
{
    /// <summary>
    /// Тонкие чёрные кинематографические полосы сверху и снизу виртуального кадра.
    /// Рисуются поверх леса, шума и век, поэтому на полосах нет шума.
    /// </summary>
    public class CinematicBars : MonoBehaviour
    {
        public const float DefaultHeightFraction = 0.11f;

        [Tooltip("Высота каждой полосы относительно высоты кадра. 0,11 ≈ 11% (на 360 px это 40 px).")]
        [SerializeField, Range(0.04f, 0.25f)]
        float heightFraction = DefaultHeightFraction;

        [SerializeField] RectTransform topBar;
        [SerializeField] RectTransform bottomBar;
        [SerializeField] Image topImage;
        [SerializeField] Image bottomImage;

        public float HeightFraction
        {
            get { return heightFraction > 0f ? heightFraction : DefaultHeightFraction; }
        }

        public float BarHeight
        {
            get
            {
                var rt = transform as RectTransform;
                float h = rt != null ? rt.rect.height : WakeTimeline.VirtualHeight;
                if (h < 1f)
                    h = WakeTimeline.VirtualHeight;
                return Mathf.Max(1f, Mathf.Round(h * HeightFraction));
            }
        }

        void Awake()
        {
            EnsureBars();
            Apply();
        }

        void OnEnable()
        {
            Apply();
        }

        void OnRectTransformDimensionsChange()
        {
            if (isActiveAndEnabled)
                Apply();
        }

#if UNITY_EDITOR
        void OnValidate()
        {
            if (!isActiveAndEnabled)
                return;
            if (topBar == null || bottomBar == null)
                return;
            Apply();
        }
#endif

        public void Apply()
        {
            EnsureBars();
            float h = BarHeight;
            LayoutBar(topBar, topImage, atTop: true, h);
            LayoutBar(bottomBar, bottomImage, atTop: false, h);
        }

        void EnsureBars()
        {
            if (topBar == null)
                topBar = FindOrCreateBar("TopBar", out topImage);
            else if (topImage == null)
                topImage = topBar.GetComponent<Image>();

            if (bottomBar == null)
                bottomBar = FindOrCreateBar("BottomBar", out bottomImage);
            else if (bottomImage == null)
                bottomImage = bottomBar.GetComponent<Image>();
        }

        RectTransform FindOrCreateBar(string name, out Image image)
        {
            Transform existing = transform.Find(name);
            RectTransform rt;
            if (existing != null)
            {
                rt = existing as RectTransform;
                if (rt == null)
                    rt = existing.gameObject.AddComponent<RectTransform>();
            }
            else
            {
                var go = new GameObject(name, typeof(RectTransform));
                go.transform.SetParent(transform, false);
                rt = go.GetComponent<RectTransform>();
            }

            image = rt.GetComponent<Image>();
            if (image == null)
                image = rt.gameObject.AddComponent<Image>();
            return rt;
        }

        static void LayoutBar(RectTransform bar, Image image, bool atTop, float height)
        {
            if (bar == null)
                return;

            if (atTop)
            {
                bar.anchorMin = new Vector2(0f, 1f);
                bar.anchorMax = new Vector2(1f, 1f);
                bar.pivot = new Vector2(0.5f, 1f);
            }
            else
            {
                bar.anchorMin = new Vector2(0f, 0f);
                bar.anchorMax = new Vector2(1f, 0f);
                bar.pivot = new Vector2(0.5f, 0f);
            }

            bar.anchoredPosition = Vector2.zero;
            bar.sizeDelta = new Vector2(0f, height);
            bar.localScale = Vector3.one;

            if (image != null)
            {
                image.color = Color.black;
                image.raycastTarget = false;
            }
        }
    }
}
