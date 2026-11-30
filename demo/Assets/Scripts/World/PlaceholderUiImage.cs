using UnityEngine;
using UnityEngine.UI;

namespace Karkas.World
{
    /// <summary>Цветной квадрат или овал для UI (отражение в луже и прочие заглушки).</summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Image))]
    public class PlaceholderUiImage : MonoBehaviour
    {
        [SerializeField] PlaceholderShape shape = PlaceholderShape.Rect;
        [SerializeField] Color color = Color.white;

        Image image;

        public void Configure(PlaceholderShape newShape, Color newColor)
        {
            shape = newShape;
            color = newColor;
            Apply();
        }

        void OnEnable()
        {
            Apply();
        }

        void OnValidate()
        {
            Apply();
        }

        public void Apply()
        {
            if (image == null)
                image = GetComponent<Image>();
            if (image == null)
                return;
            image.sprite = shape == PlaceholderShape.Oval
                ? PlaceholderArt.OvalSprite()
                : PlaceholderArt.RectSprite();
            image.color = color;
            image.raycastTarget = false;
        }
    }
}
