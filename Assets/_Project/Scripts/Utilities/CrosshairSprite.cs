using UnityEngine;

namespace AMI.Utilities
{
    /// <summary>Draws a crosshair (ring, cross, centre dot) into a texture at runtime. No image file needed.</summary>
    public static class CrosshairSprite
    {
        private static Sprite cached;

        public static Sprite Get()
        {
            if (cached == null) cached = Create(128);
            return cached;
        }

        private static Sprite Create(int size)
        {
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "RuntimeCrosshair",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            float scale = size / 128f;
            float center = (size - 1) * 0.5f;
            float ringRadius = 30f * scale;
            float ringHalfWidth = 2.5f * scale;
            float barHalfWidth = 3.5f * scale;
            float dotRadius = 7f * scale;
            float innerGap = 14f * scale;
            float outerEnd = 56f * scale;
            float outline = 2f * scale;

            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x - center, y - center);

                    // Signed distance to the nearest part of the crosshair (negative = inside).
                    float d = Mathf.Abs(p.magnitude - ringRadius) - ringHalfWidth;
                    d = Mathf.Min(d, p.magnitude - dotRadius);
                    d = Mathf.Min(d, SegmentDistance(p, new Vector2(innerGap, 0f), new Vector2(outerEnd, 0f)) - barHalfWidth);
                    d = Mathf.Min(d, SegmentDistance(p, new Vector2(-innerGap, 0f), new Vector2(-outerEnd, 0f)) - barHalfWidth);
                    d = Mathf.Min(d, SegmentDistance(p, new Vector2(0f, innerGap), new Vector2(0f, outerEnd)) - barHalfWidth);
                    d = Mathf.Min(d, SegmentDistance(p, new Vector2(0f, -innerGap), new Vector2(0f, -outerEnd)) - barHalfWidth);

                    float fill = Mathf.Clamp01(0.5f - d);              // white shape
                    float alpha = Mathf.Clamp01(0.5f - (d - outline)); // shape plus a thin dark outline
                    byte shade = (byte)Mathf.RoundToInt(fill * 255f);
                    pixels[y * size + x] = new Color32(shade, shade, shade, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }
    }
}