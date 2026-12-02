using System.Collections.Generic;
using UnityEngine;

// Builds the rock formations beside the path with code: a layered sandstone texture
// (strata, rain streaks, cracks, moss) and tall craggy pillars with stepped ledges.
public static class RockFormationFactory
{
    public const int Variants = 5;
    public const float Height = 60f;

    private const float BaseRadius = 6f;
    private const float UvUnit = 30f;

    private static readonly Mesh[] formations = new Mesh[Variants];
    private static Texture2D strata;

    public static void PreloadAll()
    {
        GetStrataTexture();

        for (int i = 0; i < Variants; i++)
        {
            GetFormation(i);
        }
    }

    public static Mesh GetFormation(int variant)
    {
        variant = Mathf.Abs(variant) % Variants;

        if (formations[variant] == null) formations[variant] = BuildFormation(300 + variant * 41);
        return formations[variant];
    }

    // ---------- Texture ----------

    public static Texture2D GetStrataTexture()
    {
        if (strata != null) return strata;

        const int size = 256;
        const int bands = 5;

        // Tan, red-brown, grey-brown and dark umber layers
        Color[] palette =
        {
            new Color(0.66f, 0.54f, 0.42f),
            new Color(0.52f, 0.32f, 0.24f),
            new Color(0.40f, 0.36f, 0.34f),
            new Color(0.26f, 0.22f, 0.21f),
            new Color(0.58f, 0.46f, 0.36f)
        };
        Color moss = new Color(0.34f, 0.38f, 0.15f);

        Color32[] pixels = new Color32[size * size];

        for (int y = 0; y < size; y++)
        {
            float v = (y + 0.5f) / size;

            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size;

                // Wavy layers of rock
                float wobble = (Fbm(u, v, 4, 4, 2, 3) - 0.5f) * 0.07f;
                float bandPosition = (v + wobble) * bands;
                float bandFloor = Mathf.Floor(bandPosition);
                float f = bandPosition - bandFloor;
                int band = (((int)bandFloor % bands) + bands) % bands;

                Color c = palette[(int)(Hash(band, 3, 91) * palette.Length) % palette.Length];

                // Each layer is dark at the bottom, lit at the top, with a bright lip on the ledge
                float shade = 0.62f + 0.46f * Smooth(0.02f, 0.85f, f) + 0.12f * Smooth(0.9f, 0.99f, f);
                c *= shade;

                // Rain streaks running down the face
                float streak = PNoise(u, v, 40, 4, 17);
                c *= 0.82f + 0.30f * streak;

                // Cracks, in some areas
                float crackLine = 1f - Smooth(0f, 0.02f, Mathf.Abs(PNoise(u, v, 10, 6, 29) - 0.5f));
                float crackMask = Smooth(0.45f, 0.65f, PNoise(u, v, 3, 3, 31));
                c *= 1f - 0.5f * crackLine * crackMask;

                // Moss gathers on the ledges
                float mossAmount = Smooth(0.85f, 1f, f) * Smooth(0.5f, 0.7f, PNoise(u, v, 14, 8, 37)) * 0.55f;
                c = Color.Lerp(c, moss, mossAmount);

                // Fine grain
                c *= 0.92f + 0.16f * Hash(x, y, 53);

                c.a = 1f;
                pixels[y * size + x] = c;
            }
        }

        strata = new Texture2D(size, size, TextureFormat.RGBA32, true);
        strata.name = "Generated Rock Strata";
        strata.wrapMode = TextureWrapMode.Repeat;
        strata.filterMode = FilterMode.Bilinear;
        strata.anisoLevel = 4;
        strata.SetPixels32(pixels);
        strata.Apply(true);
        return strata;
    }

    // ---------- Formation shape ----------

    // A tall rock pillar standing on y = 0, about 16 wide at the foot and 60 tall.
    // Its layers match the texture, and the lighting is smooth, so it looks like real rock.
    private static Mesh BuildFormation(int seed)
    {
        const int rings = 40;
        const int segments = 48;

        List<Vector3> verts = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> tris = new List<int>();

        float lean = (Hash(seed, 1, 7) - 0.5f) * 8f;
        int repeats = Mathf.Max(1, Mathf.RoundToInt(2f * Mathf.PI * BaseRadius * 1.1f / UvUnit));

        for (int r = 0; r <= rings; r++)
        {
            float t = (float)r / rings;
            float y = t * Height;
            float tv = Mathf.Min(t, 0.999f);

            for (int s = 0; s <= segments; s++)
            {
                float u = (float)s / segments;
                float angle = u * Mathf.PI * 2f;

                float radius = BaseRadius * Profile(t) * Roughness(u, tv, seed);

                verts.Add(new Vector3(
                    Mathf.Cos(angle) * radius + lean * t * t,
                    y,
                    Mathf.Sin(angle) * radius));

                // A whole number of texture repeats around, so the seam is invisible
                uvs.Add(new Vector2(u * repeats, y / UvUnit));
            }
        }

        int stride = segments + 1;
        for (int r = 0; r < rings; r++)
        {
            for (int s = 0; s < segments; s++)
            {
                int a = r * stride + s;
                int b = a + 1;
                int c = (r + 1) * stride + s;
                int d = c + 1;

                tris.Add(a);
                tris.Add(c);
                tris.Add(b);
                tris.Add(b);
                tris.Add(c);
                tris.Add(d);
            }
        }

        // Flat top
        int sideCount = verts.Count;
        int centerIndex = verts.Count;
        verts.Add(verts[rings * stride] * 0f + new Vector3(lean, Height, 0f));
        uvs.Add(Vector2.zero);

        int capStart = verts.Count;
        for (int s = 0; s < segments; s++)
        {
            Vector3 p = verts[rings * stride + s];
            verts.Add(p);
            uvs.Add(new Vector2(p.x, p.z) / UvUnit);
        }

        for (int s = 0; s < segments; s++)
        {
            tris.Add(centerIndex);
            tris.Add(capStart + (s + 1) % segments);
            tris.Add(capStart + s);
        }

        Mesh mesh = new Mesh();
        mesh.name = "Rock Formation";
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();

        // The first and last vertex of each ring sit at the same spot. Give them the same
        // lighting, so there is no visible line.
        Vector3[] normals = mesh.normals;
        for (int r = 0; r <= rings; r++)
        {
            int first = r * stride;
            int last = r * stride + segments;

            Vector3 average = (normals[first] + normals[last]).normalized;
            normals[first] = average;
            normals[last] = average;
        }

        mesh.normals = normals;
        mesh.RecalculateBounds();
        return mesh;
    }

    // Wide at the foot, slimmer in the middle, and a flared cap, with a ledge every few metres
    private static float Profile(float t)
    {
        float shape = 1.35f - 0.6f * Smooth(0f, 0.55f, t) + 0.2f * Smooth(0.78f, 0.9f, t) - 0.12f * Smooth(0.94f, 1f, t);

        // Each layer stays straight, then steps inward
        const float terraces = 9f;
        float k = Mathf.Floor(t * terraces);
        float f = t * terraces - k;
        float steps = 1f - 0.04f * (k + Smooth(0.8f, 1f, f));

        return shape * steps;
    }

    // Lumps, crags and vertical grooves, so no part is smooth
    private static float Roughness(float u, float t, int seed)
    {
        float lumps = Fbm(u, t, 5, 3, 3, seed);
        float ridges = 1f - Mathf.Abs(2f * Fbm(u, t, 9, 6, 3, seed + 11) - 1f);
        float grooves = PNoise(u, t, 28, 3, seed + 23);

        return 0.78f + 0.40f * lumps + 0.14f * ridges - 0.07f * grooves;
    }

    // ---------- Noise that wraps around, so textures and shapes join without seams ----------

    private static float Smooth(float a, float b, float x)
    {
        float t = Mathf.Clamp01((x - a) / (b - a));
        return t * t * (3f - 2f * t);
    }

    private static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            int h = x * 374761393 + y * 668265263 + seed * 1442695041;
            h = (h ^ (h >> 13)) * 1274126177;
            h ^= h >> 16;
            return (h & 0xFFFFFF) / (float)0xFFFFFF;
        }
    }

    private static float PNoise(float u, float v, int cellsU, int cellsV, int seed)
    {
        float x = u * cellsU;
        float y = v * cellsV;

        int x0 = Mathf.FloorToInt(x);
        int y0 = Mathf.FloorToInt(y);

        float fx = x - x0;
        float fy = y - y0;
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);

        int x1 = (x0 + 1) % cellsU;
        int y1 = (y0 + 1) % cellsV;
        x0 %= cellsU;
        y0 %= cellsV;

        float a = Hash(x0, y0, seed);
        float b = Hash(x1, y0, seed);
        float c = Hash(x0, y1, seed);
        float d = Hash(x1, y1, seed);

        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
    }

    private static float Fbm(float u, float v, int cellsU, int cellsV, int octaves, int seed)
    {
        float sum = 0f;
        float amplitude = 0.5f;
        float total = 0f;

        for (int i = 0; i < octaves; i++)
        {
            sum += PNoise(u, v, cellsU, cellsV, seed + i * 17) * amplitude;
            total += amplitude;
            amplitude *= 0.5f;
            cellsU *= 2;
            cellsV *= 2;
        }

        return sum / total;
    }
}