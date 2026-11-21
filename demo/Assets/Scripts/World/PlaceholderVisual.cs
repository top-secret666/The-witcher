using UnityEngine;

namespace Karkas.World
{
    public enum PlaceholderShape
    {
        Rect = 0,
        Oval = 1
    }

    /// <summary>
    /// Цветной прямоугольник или овал. Картинку рисует сам, чтобы Дане было что заменить позже.
    /// Имя объекта (ART_...) оставляй, когда будешь подставлять настоящий спрайт.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(SpriteRenderer))]
    public class PlaceholderVisual : MonoBehaviour
    {
        [SerializeField] PlaceholderShape shape = PlaceholderShape.Rect;
        [SerializeField] Color color = Color.white;
        [SerializeField] Vector2 size = Vector2.one;
        [SerializeField] int sortingOrder;

        SpriteRenderer rend;

        public void Configure(PlaceholderShape newShape, Color newColor, Vector2 newSize, int order)
        {
            shape = newShape;
            color = newColor;
            size = newSize;
            sortingOrder = order;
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
            if (rend == null)
                rend = GetComponent<SpriteRenderer>();
            if (rend == null)
                return;

            if (size.x < 0.01f)
                size.x = 0.01f;
            if (size.y < 0.01f)
                size.y = 0.01f;

            rend.sprite = shape == PlaceholderShape.Oval
                ? PlaceholderArt.OvalSprite()
                : PlaceholderArt.RectSprite();
            rend.color = color;
            rend.drawMode = SpriteDrawMode.Simple;
            rend.sortingOrder = sortingOrder;
            Material mat = PlaceholderArt.SpriteMaterial();
            if (mat != null)
                rend.sharedMaterial = mat;
            transform.localScale = new Vector3(size.x, size.y, 1f);
        }
    }
}
