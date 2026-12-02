using UnityEngine;

// Builds one section of a tall cliff wall beside the path. The face rises in ledges that step back,
// with bulges, crags and vertical gullies, and a jagged top. Everything is worked out from the
// position along the track, so neighbouring sections join exactly, with no seam in the shape or
// the lighting.
public static class CliffWallFactory
{
    public class Row
    {
        public float Distance = 2.8f;     // gap between the path edge and the start of the cliff
        public float BaseTop = 26f;       // average height of the top
        public float TopVariation = 8f;   // how much the top rises and falls
        public float Step = 1f;           // size of the squares the face is made of (smaller = more detail)
        public float Bulge = 4f;          // how far the face bulges toward and away from the path
        public float Setback = 1.3f;      // how far each ledge steps back
        public int Seed = 1;
    }

    // One texture repeat covers this many metres, and holds 5 layers of rock
    public const float UvUnit = 30f;
    public const float TerraceHeight = UvUnit / 5f;

    private const float Bottom = -30f;
    private const float CapDepth = 14f;

    // side is 1 for the right-hand wall and -1 for the left-hand wall.
    // worldZStart is where this section starts along the track.
    public static Mesh Build(int side, float halfTrack, float worldZStart, float length, Row row)
    {
        int cols = Mathf.Max(2, Mathf.RoundToInt(length / row.Step));
        float zStep = length / cols;

        float maxTop = row.BaseTop + row.TopVariation + 2f;
        int rows = Mathf.Max(2, Mathf.CeilToInt((maxTop - Bottom) / row.Step));
        float yStep = (maxTop - Bottom) / rows;

        // One extra ring of points all round, so the lighting matches the neighbouring sections
        int w = cols + 3;
        int h = rows + 3;

        float[] top = new float[w];
        for (int i = 0; i < w; i++)
        {
            top[i] = TopAt(worldZStart + (i - 1) * zStep, row);
        }

        float[] heights = new float[w * h];
        float[] offsets = new float[w * h];

        for (int j = 0; j < h; j++)
        {
            float rawY = Bottom + (j - 1) * yStep;

            for (int i = 0; i < w; i++)
            {
                float wz = worldZStart + (i - 1) * zStep;
                float y = Mathf.Min(rawY, top[i]);

                int index = j * w + i;
                heights[index] = y;
                offsets[index] = Face(wz, y, top[i], row);
            }
        }

        int faceCount = (cols + 1) * (rows + 1);
        int capCount = cols + 1;

        Vector3[] verts = new Vector3[faceCount + capCount * 2];
        Vector3[] normals = new Vector3[verts.Length];
        Vector2[] uvs = new Vector2[verts.Length];

        // The cliff face
        for (int j = 0; j <= rows; j++)
        {
            for (int i = 0; i <= cols; i++)
            {
                int c = (j + 1) * w + (i + 1);

                float wz = worldZStart + i * zStep;
                float y = heights[c];
                float a = offsets[c];

                // Which way the face leans, worked out from its neighbours
                float az = (offsets[c + 1] - offsets[c - 1]) / (2f * zStep);

                float dy = heights[c + w] - heights[c - w];
                float ay = dy > 0.2f ? (offsets[c + w] - offsets[c - w]) / dy : 0f;

                int v = j * (cols + 1) + i;
                verts[v] = new Vector3(side * (halfTrack + row.Distance + a), y, i * zStep);
                normals[v] = new Vector3(-side, ay, az).normalized;
                uvs[v] = new Vector2(wz / UvUnit, y / UvUnit);
            }
        }

        // A flat roof behind the top edge, so there is never a see-through gap
        int nearStart = faceCount;
        int farStart = faceCount + capCount;

        for (int i = 0; i <= cols; i++)
        {
            Vector3 edge = verts[rows * (cols + 1) + i];
            Vector3 back = edge + new Vector3(side * CapDepth, -2f, 0f);
            float wz = worldZStart + i * zStep;

            verts[nearStart + i] = edge;
            verts[farStart + i] = back;

            normals[nearStart + i] = Vector3.up;
            normals[farStart + i] = Vector3.up;

            uvs[nearStart + i] = new Vector2(wz / UvUnit, edge.x / UvUnit);
            uvs[farStart + i] = new Vector2(wz / UvUnit, back.x / UvUnit);
        }

        int[] tris = new int[(cols * rows + cols) * 6];
        int t = 0;

        for (int j = 0; j < rows; j++)
        {
            for (int i = 0; i < cols; i++)
            {
                int v00 = j * (cols + 1) + i;
                int v10 = v00 + 1;
                int v01 = v00 + (cols + 1);
                int v11 = v01 + 1;

                if (side > 0)
                {
                    tris[t++] = v00; tris[t++] = v10; tris[t++] = v01;
                    tris[t++] = v10; tris[t++] = v11; tris[t++] = v01;
                }
                else
                {
                    tris[t++] = v00; tris[t++] = v01; tris[t++] = v10;
                    tris[t++] = v10; tris[t++] = v01; tris[t++] = v11;
                }
            }
        }

        for (int i = 0; i < cols; i++)
        {
            int a = nearStart + i;
            int b = a + 1;
            int c = farStart + i;
            int d = c + 1;

            if (side > 0)
            {
                tris[t++] = a; tris[t++] = b; tris[t++] = c;
                tris[t++] = b; tris[t++] = d; tris[t++] = c;
            }
            else
            {
                tris[t++] = a; tris[t++] = c; tris[t++] = b;
                tris[t++] = b; tris[t++] = c; tris[t++] = d;
            }
        }

        Mesh mesh = new Mesh();
        mesh.name = "Cliff Wall";
        mesh.vertices = verts;
        mesh.normals = normals;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateBounds();
        return mesh;
    }

    // How far the face is pushed away from the path at this spot (about -1.6 up to many metres)
    private static float Face(float wz, float y, float top, Row row)
    {
        int s = row.Seed;
        float aboveFloor = Mathf.Max(y, 0f);

        // Ledges: the rock goes straight up, then steps back, layer after layer
        float k = Mathf.Floor(aboveFloor / TerraceHeight);
        float f = aboveFloor / TerraceHeight - k;

        float stepDepth = row.Setback * (0.45f + 1.1f * Noise(wz * 0.05f, 11.3f, s));
        float terrace = (k + Smooth(0.78f, 1f, f)) * stepDepth;

        // Big bulges, crags and fine breakup
        float bulge = Fbm(wz * 0.045f, y * 0.045f, s + 1) * row.Bulge;
        float crags = (Fbm(wz * 0.2f, y * 0.12f, s + 7) - 0.5f) * 2.4f;
        float fine = (Noise(wz * 0.55f, y * 0.55f, s + 13) - 0.5f) * 0.8f;

        // Vertical gullies worn into the rock
        float channel = Smooth(0.45f, 0.72f, Noise(wz * 0.22f, y * 0.015f, s + 19)) * 1.8f;

        // The top leans back
        float crown = Smooth(top - 7f, top, y) * 3f;

        return terrace + bulge + crags + fine + channel + crown;
    }

    // Height of the top edge at this spot along the track
    private static float TopAt(float wz, Row row)
    {
        float big = (Fbm(wz * 0.03f, 5.3f, row.Seed + 3) - 0.5f) * 2f * row.TopVariation;
        float jag = (Noise(wz * 0.25f, 9.1f, row.Seed + 5) - 0.5f) * 3f;
        return row.BaseTop + big + jag;
    }

    private static float Smooth(float a, float b, float x)
    {
        float t = Mathf.Clamp01((x - a) / (b - a));
        return t * t * (3f - 2f * t);
    }

    private static float Noise(float x, float y, int seed)
    {
        return Mathf.PerlinNoise(x + 100f + seed * 17.31f, y + 100f + seed * 5.77f);
    }

    private static float Fbm(float x, float y, int seed)
    {
        return Noise(x, y, seed) * 0.65f + Noise(x * 2.1f, y * 2.1f, seed + 3) * 0.35f;
    }
}