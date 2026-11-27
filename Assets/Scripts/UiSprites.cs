using System;
using UnityEngine;

// Draws the shapes and icons for the interface with code, so there are no image files to import.
public static class UiSprites
{
    private const int Size = 64;

    private static Sprite panel;
    private static Sprite border;
    private static Sprite circle;
    private static Sprite coin;
    private static Sprite shield;
    private static Sprite magnet;
    private static Sprite vignette;
    private static Sprite white;

    // A rounded box that stretches without distorting its corners
    public static Sprite Panel
    {
        get
        {
            if (panel == null) panel = BuildRoundedRect("UI Panel", false);
            return panel;
        }
    }

    // The same box, but only its outline
    public static Sprite Border
    {
        get
        {
            if (border == null) border = BuildRoundedRect("UI Border", true);
            return border;
        }
    }

    public static Sprite Circle
    {
        get
        {
            if (circle == null)
            {
                circle = Make("UI Circle", Size, Vector4.zero, (u, v) =>
                {
                    float dx = u - 0.5f;
                    float dy = v - 0.5f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    return new Color(1f, 1f, 1f, Mathf.Clamp01((0.5f - r) * Size));
                });
            }
            return circle;
        }
    }

    public static Sprite White
    {
        get
        {
            if (white == null) white = Make("UI White", 4, Vector4.zero, (u, v) => Color.white);
            return white;
        }
    }

    // Dark at the top and bottom, clear in the middle
    public static Sprite Vignette
    {
        get
        {
            if (vignette == null)
            {
                vignette = Make("UI Vignette", Size, Vector4.zero, (u, v) =>
                {
                    float d = Mathf.Abs(v - 0.5f) * 2f;
                    return new Color(0f, 0f, 0f, 0.8f * d * d);
                });
            }
            return vignette;
        }
    }

    public static Sprite Coin
    {
        get
        {
            if (coin == null) coin = Make("UI Coin", Size, Vector4.zero, CoinPixel);
            return coin;
        }
    }

    public static Sprite Shield
    {
        get
        {
            if (shield == null) shield = Make("UI Shield", Size, Vector4.zero, ShieldPixel);
            return shield;
        }
    }

    public static Sprite Magnet
    {
        get
        {
            if (magnet == null) magnet = Make("UI Magnet", Size, Vector4.zero, MagnetPixel);
            return magnet;
        }
    }

    // ---------- Shapes ----------

    private static Sprite BuildRoundedRect(string spriteName, bool outline)
    {
        const float radius = 18f;
        const float ringWidth = 3.5f;

        return Make(spriteName, Size, new Vector4(radius, radius, radius, radius), (u, v) =>
        {
            float px = (u - 0.5f) * Size;
            float py = (v - 0.5f) * Size;

            float qx = Mathf.Abs(px) - (Size / 2f - radius);
            float qy = Mathf.Abs(py) - (Size / 2f - radius);

            float outsideX = Mathf.Max(qx, 0f);
            float outsideY = Mathf.Max(qy, 0f);
            float distance = Mathf.Sqrt(outsideX * outsideX + outsideY * outsideY)
                + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;

            float alpha = Mathf.Clamp01(0.5f - distance);
            if (outline) alpha *= Mathf.Clamp01(distance + ringWidth + 0.5f);

            return new Color(1f, 1f, 1f, alpha);
        });
    }

    private static Color CoinPixel(float u, float v)
    {
        float dx = u - 0.5f;
        float dy = v - 0.5f;
        float r = Mathf.Sqrt(dx * dx + dy * dy);

        float edge = Mathf.Clamp01((0.47f - r) * Size);
        if (edge <= 0f) return Color.clear;

        Color face = Color.Lerp(new Color(0.93f, 0.66f, 0.15f), new Color(1f, 0.89f, 0.42f), v);
        Color rim = new Color(0.60f, 0.38f, 0.07f);

        Color c = Color.Lerp(face, rim, Smooth(0.34f, 0.42f, r));

        // Engraved ring
        float groove = 1f - Mathf.Clamp01(Mathf.Abs(r - 0.27f) * 40f);
        c = Color.Lerp(c, rim, groove * 0.7f);

        // Small shine, top left
        float sx = u - 0.36f;
        float sy = v - 0.66f;
        float shine = 1f - Mathf.Clamp01(Mathf.Sqrt(sx * sx + sy * sy) * 9f);
        c = Color.Lerp(c, Color.white, shine * 0.5f);

        c.a = edge;
        return c;
    }

    private static Color ShieldPixel(float u, float v)
    {
        float outer = ShieldCoverage(u, v, 1f);
        if (outer <= 0f) return Color.clear;

        float inner = ShieldCoverage(u, v, 0.72f);

        Color rim = new Color(0.15f, 0.45f, 0.70f);
        Color face = Color.Lerp(new Color(0.35f, 0.80f, 1f), new Color(0.70f, 0.95f, 1f), v);

        Color c = Color.Lerp(rim, face, inner);
        c.a = outer;
        return c;
    }

    private static float ShieldCoverage(float u, float v, float scale)
    {
        // The shield's own space: (0, 0) is the middle and a scale of 1 is full size
        float x = (u - 0.5f) / scale;
        float y = (0.5f - v) / scale;

        const float top = 0.44f;
        const float bottom = -0.46f;
        const float shoulder = -0.05f;

        if (y > top || y < bottom) return 0f;

        float halfWidth = y > shoulder
            ? 0.36f
            : 0.36f * Mathf.Sqrt(Mathf.Max(0f, (y - bottom) / (shoulder - bottom)));

        return Mathf.Clamp01((halfWidth - Mathf.Abs(x)) * Size) * Mathf.Clamp01((top - y) * Size);
    }

    private static Color MagnetPixel(float u, float v)
    {
        float dx = u - 0.5f;
        float dy = v - 0.55f;
        float r = Mathf.Sqrt(dx * dx + dy * dy);

        bool arch = dy >= 0f && r <= 0.36f && r >= 0.17f;
        bool legs = v >= 0.14f && v < 0.55f && ((u >= 0.14f && u <= 0.33f) || (u >= 0.67f && u <= 0.86f));

        if (!arch && !legs) return Color.clear;

        // Red body with silver tips
        Color baseColor = v < 0.30f ? new Color(0.86f, 0.87f, 0.92f) : new Color(0.86f, 0.18f, 0.18f);
        float shade = 0.75f + 0.25f * v;

        return new Color(baseColor.r * shade, baseColor.g * shade, baseColor.b * shade, 1f);
    }

    // ---------- Helpers ----------

    private static float Smooth(float a, float b, float x)
    {
        float t = Mathf.Clamp01((x - a) / (b - a));
        return t * t * (3f - 2f * t);
    }

    private static Sprite Make(string spriteName, int size, Vector4 border, Func<float, float, Color> pixel)
    {
        Color32[] pixels = new Color32[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                pixels[y * size + x] = pixel((x + 0.5f) / size, (y + 0.5f) / size);
            }
        }

        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = spriteName;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        texture.SetPixels32(pixels);
        texture.Apply(false);

        return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
            SpriteMeshType.FullRect, border);
    }
}