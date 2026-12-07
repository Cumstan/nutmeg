using UnityEngine;

namespace Krakatuk
{
    /// <summary>Greybox sprites generated at runtime (replaced by art in stage E4).</summary>
    public static class Shapes
    {
        static Sprite square, circle;

        public static Sprite Square => square ??= Sprite.Create(
            Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);

        public static Sprite Circle => circle ??= MakeCircle(128);

        static Sprite triangle;
        public static Sprite Triangle => triangle ??= MakeTriangle(128);

        /// <summary>Isosceles triangle pointing up, base = width, centred on pos.</summary>
        public static SpriteRenderer Tri(string name, Transform parent, Color color,
                                         Vector2 size, Vector2 pos, int order = 0)
            => Make(name, parent, Triangle, color, size, pos, order);

        public static SpriteRenderer Rect(string name, Transform parent, Color color,
                                          Vector2 size, Vector2 pos, int order = 0)
            => Make(name, parent, Square, color, size, pos, order);

        public static SpriteRenderer Disc(string name, Transform parent, Color color,
                                          float diameter, Vector2 pos, int order = 0)
            => Make(name, parent, Circle, color, Vector2.one * diameter, pos, order);

        static SpriteRenderer Make(string name, Transform parent, Sprite sprite, Color color,
                                   Vector2 size, Vector2 pos, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }

        static Sprite MakeTriangle(int px)
        {
            var tex = new Texture2D(px, px, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var pixels = new Color32[px * px];
            for (int y = 0; y < px; y++)
            {
                float half = (1f - (y + 0.5f) / px) * px / 2f;     // half-width shrinks to the top
                for (int x = 0; x < px; x++)
                {
                    float d = half - Mathf.Abs(x + 0.5f - px / 2f);
                    pixels[y * px + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(d) * 255));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, px, px), new Vector2(0.5f, 0.5f), px);
        }

        static Sprite MakeCircle(int px)
        {
            var tex = new Texture2D(px, px, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            float r = px / 2f;
            var pixels = new Color32[px * px];
            for (int y = 0; y < px; y++)
            for (int x = 0; x < px; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                byte a = (byte)(Mathf.Clamp01(r - d) * 255);
                pixels[y * px + x] = new Color32(255, 255, 255, a);
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, px, px), new Vector2(0.5f, 0.5f), px);
        }
    }
}
