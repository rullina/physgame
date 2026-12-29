using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Meadow.Movement
{
    /// <summary>Runtime scenery in metres, local to a stationary, unit-scale root. The bridge is separate.</summary>
    internal static class GorgeTerrain
    {
        const float Span = 22f, Water = -10f, Step = 2f, MaxCut = 4f;
        // Cross sections include two worn wheel paths on 1.76 m centres.
        static readonly float[] Across =
        {
            -68, -54, -42, -33, -26, -20, -15, -11, -8, -6, -4.4f, -3.6f,
            -3, -2.1f, -1.26f, -1.1f, -.66f, -.45f, 0, .45f, .66f, 1.1f, 1.26f, 2.1f, 3,
            3.6f, 4.6f, 6.3f, 8.6f, 12, 16, 21, 27, 34, 42, 53, 68
        };
        static readonly Vector3[,] Approach = Surface(-1, 45);
        static readonly Vector3[,] Exit = Surface(1, 52);

        internal static void Build(Transform root)
        {
            if (!root) throw new System.ArgumentNullException(nameof(root));
            var shader = Shader.Find("Meadow/Alpine");
            if (!shader || !shader.isSupported)
                throw new System.InvalidOperationException("Include Meadow/Alpine in the player.");

            var group = new GameObject("Gorge");
            group.transform.SetParent(root, false);
            var owner = group.AddComponent<GorgeTerrainCleanup>();
            var paint = new Material(shader) { name = "Gorge daylight" };
            owner.Owned.Add(paint);

            void Show(string name, Faces faces, bool bank)
            {
                var go = new GameObject(name);
                go.transform.SetParent(group.transform, false);
                var mesh = faces.Mesh(name);
                owner.Owned.Add(mesh);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = paint;
                renderer.shadowCastingMode = bank ? ShadowCastingMode.On : ShadowCastingMode.Off;
                renderer.receiveShadows = true;
                if (!bank) return;
                // No Rigidbody. Each static collider ends at its own abutment.
                var collider = go.AddComponent<MeshCollider>();
                collider.convex = false;
                collider.sharedMesh = mesh;
            }

            Show("South cut", Bank(Approach, -1), true);
            Show("North cut", Bank(Exit, 1), true);
            Show("Glacial run", Stream(), false);
            Show("High pass", Mountains(), false);
        }

        static Vector3[,] Surface(int side, int length)
        {
            int rows = 1 + Mathf.CeilToInt(length / Step);
            var points = new Vector3[rows, Across.Length];
            var random = new System.Random(155 + side);
            float Jitter() => (float)random.NextDouble() * 2 - 1;
            for (int j = 0; j < rows; j++)
            {
                float t = Mathf.Min(j * Step, length);
                float bend = Mathf.Max(0, t - (side < 0 ? 26 : 12));
                float centre = side * .0055f * bend * bend;
                float grade = (side < 0 ? .003f : .0017f) * bend * bend;
                for (int i = 0; i < Across.Length; i++)
                {
                    float u = Across[i], r = Mathf.Abs(u);
                    float verge = Mathf.Clamp01((r - 3) / 4);
                    // Erode the rim away from the span. Keep the road edges exactly 6 m apart.
                    float cut = verge * MaxCut * Mathf.PerlinNoise(13 + u * .14f, 3 + side);
                    float z = (side < 0 ? 0 : Span) + side * (t + cut * Mathf.Clamp01(1 - t / 10));
                    float wobble = r == 3 || r == 0 ? 0 : r < 3 ? .055f : Mathf.Min(.8f, .045f * r);
                    float x = centre + u + wobble * Jitter();
                    float hills = Mathf.PerlinNoise(8 + x * .059f, 8 + z * .052f);
                    float h = grade + Mathf.Max(0, r - 3) * (.32f * hills - .082f)
                              + verge * (.24f * Jitter() + 1.3f * Mathf.Sin(.18f * z + .15f * x));
                    points[j, i] = new Vector3(x, h, z);
                }
            }
            return points;
        }

        /// <summary>Local y on the actual top triangles. Returns -10 in the gap, cutouts and beyond the banks.
        /// Skip this sentinel for decoration. Excludes vertical faces, bridge and stream rocks.</summary>
        internal static float Height(float x, float z)
        {
            if (z > 0 && z < Span) return Water;
            var p = z <= 0 ? Approach : Exit;
            float t = z <= 0 ? -z : z - Span;
            for (int j = 1; j < p.GetLength(0); j++)
            {
                if (t < (j - 1) * Step || t > j * Step + MaxCut) continue;
                for (int i = 1; i < Across.Length; i++)
                {
                    var a = p[j - 1, i - 1];
                    var b = p[j - 1, i];
                    var c = p[j, i];
                    var d = p[j, i - 1];
                    if (x < Mathf.Min(a.x, d.x) || x > Mathf.Max(b.x, c.x)) continue;
                    if (Inside(a, b, c, out float y) || Inside(a, c, d, out y)) return y;
                }
            }
            return Water;

            bool Inside(Vector3 a, Vector3 b, Vector3 c, out float y)
            {
                var u = b - a;
                var v = c - a;
                float det = u.x * v.z - u.z * v.x;
                float s = ((x - a.x) * v.z - (z - a.z) * v.x) / det;
                float w = (u.x * (z - a.z) - u.z * (x - a.x)) / det;
                y = a.y + s * u.y + w * v.y;
                return s >= -.00001f && w >= -.00001f && s + w <= 1.00001f;
            }
        }

        static Faces Bank(Vector3[,] p, int side)
        {
            var f = new Faces(284 + side);
            for (int j = 1; j < p.GetLength(0); j++)
            for (int i = 1; i < Across.Length; i++)
            {
                var a = p[j - 1, i - 1];
                var b = p[j - 1, i];
                var c = p[j, i];
                var d = p[j, i - 1];
                float r = Mathf.Abs((Across[i - 1] + Across[i]) * .5f);
                float patch = Mathf.PerlinNoise(5 + a.x * .14f, 3 + a.z * .18f);
                Color tint;
                if (r < 3)
                {
                    int soil = r < .58f ? 0xCFA873 : r < 1.14f ? 0xAB8056 :
                               r < 1.4f ? 0xC49B6C : r < 2 ? 0xD2AC7A : 0xC19B62;
                    tint = Ink(soil, .86f + patch * .28f);
                }
                else if (r < 3.6f) tint = Color.Lerp(Ink(0x997C48), Ink(0xB4AC50), patch);
                else if (r > 9 && Mathf.Abs(a.y - b.y) > .55f * (b.x - a.x)) tint = Ink(0x887F73);
                else tint = Color.Lerp(Ink(0x436B46), Ink(0xBDCB5A), patch);
                f.Quad(a, b, c, d, tint, Vector3.up);
            }

            // Thin sod, fractured granite, a pale shelf and a dark wet foot.
            float[] depth = { 0, .042f, .26f, .43f, .50f, .78f, 1 };
            float[] inset = { 0, .09f, .42f, .24f, .03f, .56f, .05f };
            int[] rock = { 0x705134, 0x998675, 0x786D68, 0xB19E81, 0x746B69, 0x494B51 };
            Vector3 Wall(int i, int k)
            {
                var v = p[0, i];
                if (k == 0) return v;
                float joint = Mathf.PerlinNoise(12 + .26f * v.x, side + .52f * k + 4);
                v.y = Mathf.Lerp(v.y, Water - 2, depth[k]) + (joint - .5f) * (k == 1 ? .34f : .85f);
                v.z += side * (inset[k] + joint * (.28f + Mathf.Min(1.7f, Mathf.Abs(v.x) * .12f)));
                return v;
            }
            for (int k = 1; k < depth.Length; k++)
            for (int i = 1; i < Across.Length; i++)
                f.Quad(Wall(i - 1, k - 1), Wall(i, k - 1), Wall(i, k), Wall(i - 1, k),
                    Ink(rock[k - 1], f.Range(.79f, 1.14f)), -side * Vector3.forward);
            return f;
        }

        static Faces Stream()
        {
            var f = new Faces(611);
            float[] lanes = { -6, 1, 4, 8, 12, 15, 19, 22, 28 };
            int[] pool = { 0x26504F, 0x397778, 0x429C99, 0x39AAA9, 0x35999C, 0x438F90, 0x347071, 0x244D51 };
            Vector3 Flow(int i, int j) => new(i * 4, Water,
                lanes[j] + 1.25f * Mathf.Sin(i * .46f + j * .32f) + .48f * Mathf.Cos(i * .92f));
            for (int i = -28; i < 28; i++)
            for (int j = 1; j < lanes.Length; j++)
                f.Quad(Flow(i, j - 1), Flow(i, j), Flow(i + 1, j), Flow(i + 1, j - 1),
                    Ink(pool[j - 1]), Vector3.up);

            // Broken ribbons of white water trail the shallows. All stream geometry is visual.
            for (int i = 0; i < 96; i++)
            {
                float radius = f.Range(.22f, 1.22f);
                float z = f.Range(.35f, i % 5 == 0 ? 11 : 4.7f);
                var p = new Vector3(f.Range(-66, 66), Water, i % 2 == 0 ? z : Span - z);
                var tip = p + new Vector3(-.24f, .72f, .12f) * radius;
                for (int k = 0; k < 6; k++)
                {
                    Vector3 Foot(int n) => p + radius * new Vector3(1.5f * Mathf.Cos(n * Mathf.PI / 3),
                        -.24f, Mathf.Sin(n * Mathf.PI / 3));
                    f.Tri(Foot(k), tip, Foot(k + 1), Ink(0x666361), Vector3.up);
                }
                for (int k = -1; k <= 1; k += 2)
                {
                    var start = p + new Vector3(0, .035f, k * .72f * radius);
                    f.Tri(start, start + new Vector3(.48f, 0, k * .22f) * radius,
                        start + new Vector3(f.Range(1.8f, 4), 0, -k * .32f) * radius,
                        Ink(0xBEF1DE), Vector3.up);
                }
            }
            return f;
        }

        static Faces Mountains()
        {
            var f = new Faces(198);
            const int count = 96;
            var range = new Vector3[count, 6];
            for (int i = 0; i < count; i++)
            {
                float a = i * 2 * Mathf.PI / count;
                float high = 32 + 9 * Mathf.Sin(6 * a - .9f) - 7 * Mathf.Cos(11 * a) + f.Range(-5, 6);
                float snow = Mathf.Min(high - .8f, f.Range(23, 31));
                Vector3 Ridge(float distance, float y) =>
                    new(Mathf.Sin(a) * distance, y, 11 + Mathf.Cos(a) * distance);
                range[i, 0] = Ridge(45, -16);
                range[i, 1] = Ridge(f.Range(66, 71), -2);
                range[i, 2] = Ridge(f.Range(77, 88), f.Range(5, 13));
                range[i, 3] = Ridge(f.Range(90, 107), high * .45f);
                range[i, 4] = Ridge(f.Range(110, 125), snow);
                range[i, 5] = Ridge(f.Range(127, 145), high);
            }
            int[] rock = { 0x374C53, 0x315C53, 0x50666A, 0x727B8A, 0xF4F4ED };
            for (int i = 0; i < count; i++)
            for (int k = 1; k < 6; k++)
            {
                int next = (i + 1) % count;
                bool bare = k == 5 && range[i, k].y < 26;
                var tint = Ink(bare ? 0x808596 : rock[k - 1], f.Range(.83f, 1.14f));
                f.Quad(range[i, k - 1], range[i, k], range[next, k], range[next, k - 1], tint, Vector3.up);
            }
            return f;
        }

        static Color Ink(int rgb, float scale = 1)
        {
            var c = new Color((rgb >> 16) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f).linear;
            return new Color(c.r * scale, c.g * scale, c.b * scale, .55f);
        }

        sealed class Faces
        {
            readonly List<Vector3> vertices = new();
            readonly List<Color> colors = new();
            readonly List<int> indices = new();
            readonly System.Random random;

            internal Faces(int seed) => random = new System.Random(seed);
            internal float Range(float lo, float hi) => Mathf.Lerp(lo, hi, (float)random.NextDouble());

            internal void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color tint, Vector3 facing)
            {
                Tri(a, b, c, tint, facing);
                Tri(a, c, d, tint, facing);
            }

            internal void Tri(Vector3 a, Vector3 b, Vector3 c, Color tint, Vector3 facing)
            {
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), facing) < 0) (b, c) = (c, b);
                float shade = Range(.93f, 1.07f);
                tint = new Color(tint.r * shade, tint.g * shade, tint.b * shade, tint.a);
                int n = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                colors.Add(tint); colors.Add(tint); colors.Add(tint);
                indices.Add(n); indices.Add(n + 1); indices.Add(n + 2);
            }

            internal Mesh Mesh(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(vertices);
                mesh.SetColors(colors);
                mesh.SetTriangles(indices, 0);
                mesh.RecalculateNormals(); // Face-local vertices preserve the hard edges.
                return mesh;
            }
        }
    }

    internal sealed class GorgeTerrainCleanup : MonoBehaviour
    {
        internal readonly List<Object> Owned = new();

        void OnDestroy()
        {
            foreach (var item in Owned)
                if (item) Destroy(item);
        }
    }
}
