using UnityEngine;

namespace Karkas.World
{
    /// <summary>Общие простые спрайты-заглушки: белый квадрат и белый овал. Цвет задаёт SpriteRenderer.</summary>
    public static class PlaceholderArt
    {
        static Sprite rectSprite;
        static Sprite ovalSprite;
        static Material spriteMaterial;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            rectSprite = null;
            ovalSprite = null;
            spriteMaterial = null;
        }

        public static Material SpriteMaterial()
        {
            if (spriteMaterial != null)
                return spriteMaterial;

            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null)
                shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");
            if (shader != null)
                spriteMaterial = new Material(shader) { name = "PlaceholderSpriteMat" };
            return spriteMaterial;
        }

        public static Sprite RectSprite()
        {
            if (rectSprite == null)
                rectSprite = MakeSolid(16, 16, filled: true);
            return rectSprite;
        }

        public static Sprite OvalSprite()
        {
            if (ovalSprite == null)
                ovalSprite = MakeSolid(64, 64, filled: false);
            return ovalSprite;
        }

        static Sprite MakeSolid(int width, int height, bool filled)
        {
            var tex = new Texture2D(width, height, TextureFormat.ARGB32, false)
            {
                name = filled ? "PlaceholderRect" : "PlaceholderOval",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            var pixels = new Color32[width * height];
            var on = new Color32(255, 255, 255, 255);
            var off = new Color32(255, 255, 255, 0);
            float cx = (width - 1) * 0.5f;
            float cy = (height - 1) * 0.5f;
            float rx = width * 0.5f - 0.5f;
            float ry = height * 0.5f - 0.5f;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    bool inside = true;
                    if (!filled)
                    {
                        float nx = (x - cx) / rx;
                        float ny = (y - cy) / ry;
                        inside = nx * nx + ny * ny <= 1f;
                    }

                    pixels[y * width + x] = inside ? on : off;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            // ppu = размер текстуры, чтобы спрайт был 1×1 в мировых единицах.
            return Sprite.Create(
                tex,
                new Rect(0f, 0f, width, height),
                new Vector2(0.5f, 0.5f),
                width,
                0,
                SpriteMeshType.FullRect);
        }
    }
}
