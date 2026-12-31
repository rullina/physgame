using System.Collections.Generic;
using UnityEngine;

namespace Meadow.Movement
{
    internal sealed class SpanRopes : MonoBehaviour
    {
        const int Bays = 11;
        const float Step = 2f, Length = Bays * Step, Rail = 1.08f;
        const float HangerX = TimberDeck.HalfWidth - .01f;
        const float Drop = 1.25f, Rise = .3f;
        static readonly Color Timber = Tone(0xA0643E), Oak = Tone(0xCB9057), Iron = Tone(0x42505A);
        static readonly Color Cable = Tone(0x70472F), Hemp = Tone(0xBC8650), Twine = Tone(0xE0B77F);
        static readonly Color[] Cloth = { Tone(0xC96348), Tone(0x559D9B), Tone(0xE2AF59) };

        readonly float[] left = new float[Bays + 1], right = new float[Bays + 1];
        Material material;
        Mesh supports, rigging;
        GameObject towers, lines;
        Vector3[] vertices;
        List<(int first, int count, int bay, float t, float weight)> rings;
        float[] restY;

        internal void Build()
        {
            if (supports) return;
            var shader = Shader.Find("Meadow/Alpine");
            if (!shader)
            {
                Debug.LogError("SpanRopes requires Meadow/Alpine.", this);
                return;
            }
            material = new Material(shader) { name = "Span timber and rope" };
            var rigid = new Batch();
            var moving = new Batch();
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * HangerX;
                Tower(rigid, x, 0, -1);
                Tower(rigid, x, Length, 1);
                var rail = new Vector3[Bays * 4 + 1];
                var main = new Vector3[rail.Length + 4];
                main[0] = new Vector3(x, .26f, -Anchor);
                main[1] = new Vector3(x, 4.59f, -.19f);
                main[main.Length - 2] = new Vector3(x, 4.59f, Length + .19f);
                main[main.Length - 1] = new Vector3(x, .26f, Length + Anchor);
                for (int i = 0; i < rail.Length; i++)
                {
                    float z = i * Step / 4, t = (i % 4) * .25f;
                    main[i + 2] = Crown(x, z);
                    rail[i] = new Vector3(x, Rail - .32f * t * (1 - t), z);
                }
                rigid.Tube(main, .10f, Cable);
                moving.Tube(rail, .046f, Hemp, 7, .5f, .5f);

                for (int i = 1; i < Bays; i++)
                    Hanger(rigid, moving, x, i * Step);
                for (int i = 1; i < Bays; i += 2)
                    Tab(rigid, x, (i + .5f) * Step, Cloth[(i + side + 1) % Cloth.Length]);
            }

            towers = Attach("Span towers and cables", rigid, false, out supports);
            lines = Attach("Span hangers and handropes", moving, true, out rigging);
            rings = moving.rings;
            vertices = moving.points.ToArray();
            restY = new float[vertices.Length];
            for (int i = 0; i < vertices.Length; i++) restY[i] = vertices[i].y;
        }

        // Follow each edge independently. Ends stay pinned to the towers.
        internal void Deflect(TimberDeck deck)
        {
            if (!rigging) return;
            bool changed = false;
            for (int side = -1; side <= 1; side += 2)
            {
                var heights = side < 0 ? left : right;
                for (int i = 1; i < Bays; i++)
                {
                    float y = Mathf.Clamp(deck.Surface(i * Step, side * HangerX), -Drop, Rise);
                    if (Mathf.Abs(y - heights[i]) < .0005f && y != 0) continue;
                    changed |= heights[i] != y;
                    heights[i] = y;
                }
            }
            if (!changed) return;
            foreach (var ring in rings)
            {
                var heights = vertices[ring.first].x < 0 ? left : right;
                float dy = ring.weight * Mathf.Lerp(heights[ring.bay], heights[ring.bay + 1], ring.t);
                for (int i = ring.first; i < ring.first + ring.count; i++)
                    vertices[i].y = restY[i] + dy;
            }
            rigging.SetVertices(vertices, 0, vertices.Length, UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
        }

        // A uniformly loaded deck gives the main cable a parabolic profile.
        static Vector3 Crown(float x, float z)
        {
            float u = 2 * z / Length - 1;
            return new Vector3(x, 1.62f + 3.06f * u * u, z);
        }

        const float Anchor = 2.55f;

        void Tower(Batch b, float x, float z, int outwards)
        {
            float post = Mathf.Sign(x) * 2.76f;
            Vector3 P(float y, float reach = 0) => new Vector3(post, y, z + outwards * reach);
            Vector3 X(float half) => Vector3.right * half;
            var pillar = gameObject.AddComponent<BoxCollider>();
            pillar.center = P(1.88f);
            pillar.size = new Vector3(.44f, 5.1f, .44f);
            var anchor = gameObject.AddComponent<BoxCollider>();
            anchor.center = P(0, Anchor);
            anchor.size = new Vector3(.46f, 1.12f, .46f);

            b.Bar(P(-.68f), P(4.45f), .225f, Timber, 4);
            b.Bar(P(-.42f), P(.29f), .29f, Oak, 4);
            b.Bar(P(.18f), P(.32f), .30f, Iron, 4);
            b.Bar(P(-.22f, 1.18f), P(3.52f), .138f, Oak, 4);
            b.Bar(P(4.14f), P(4.42f), .285f, Oak, 4);
            b.Bar(P(4.43f) - X(.32f), P(4.43f) + X(.32f), .158f, Iron, 10);
            for (int j = 0; j < 3; j++)
            {
                float y = j == 0 ? .61f : j == 1 ? 3.18f : 4.28f;
                b.Bar(P(y, -.32f), P(y, .32f), .061f, Iron, 6);
            }
            for (int j = 0; j < 4; j++)
            {
                float y = .96f + .061f * j;
                b.Bar(P(y), P(y + .055f), .249f, j % 2 == 0 ? Twine : Hemp, 4);
                b.Bar(P(y + 2.77f), P(y + 2.825f), .249f, Hemp, 4);
            }

            b.Bar(P(-.55f, Anchor), P(.53f, Anchor), .225f, Timber, 4);
            b.Bar(P(.16f, Anchor), P(.35f, Anchor), .255f, Iron, 4);
            b.Bar(P(.49f, Anchor), P(.57f, Anchor), .24f, Oak, 4);
        }

        static void Hanger(Batch rigid, Batch moving, float x, float z)
        {
            var top = Crown(x, z);
            var foot = new Vector3(x, -.095f, z);
            var rail = new Vector3(x, Rail, z);
            rigid.Bar(Crown(x, z - .115f), Crown(x, z + .115f), .124f, Iron);
            rigid.Bar(top - Vector3.up * .24f, top, .058f, Twine);
            moving.Bar(foot, top, .032f, Hemp, 6, 1, 0);
            moving.Bar(foot - Vector3.right * .125f, foot + Vector3.right * .125f, .082f, Iron, 4, 1, 1);
            moving.Bar(rail - Vector3.forward * .085f, rail + Vector3.forward * .085f, .061f, Twine, 7, .5f, .5f);
            for (int j = 0; j < 3; j++)
            {
                var p = foot + Vector3.up * (.103f + j * .045f);
                moving.Bar(p, p + Vector3.up * .039f, .061f, j == 1 ? Hemp : Twine, 7, 1, 1);
            }
        }

        static void Tab(Batch b, float x, float z, Color dye)
        {
            var a = Crown(x, z - .115f);
            var c = Crown(x, z + .115f);
            b.Bar(a, c, .109f, dye);
            var fold = new Vector3(Mathf.Sign(x) * .105f, -.27f, .06f);
            var tail = new Vector3(Mathf.Sign(x) * .035f, -.54f, .17f);
            var notch = (a + c) * .5f + tail + Vector3.up * .11f;
            b.Face(a, c, c + fold, a + fold, dye);
            b.Face(a + fold, c + fold, c + tail, notch, Color.Lerp(dye, Twine, .14f));
            b.Face(a + fold, notch, a + tail, a + tail, dye);
        }

        GameObject Attach(string label, Batch b, bool dynamicMesh, out Mesh mesh)
        {
            mesh = new Mesh { name = label };
            if (dynamicMesh) mesh.MarkDynamic();
            mesh.SetVertices(b.points);
            mesh.SetColors(b.colors);
            mesh.SetTriangles(b.indices, 0);
            mesh.RecalculateNormals();
            if (dynamicMesh)
            {
                var bounds = mesh.bounds;
                bounds.Expand(Vector3.up * (2 * Drop));
                mesh.bounds = bounds;
            }
            var child = new GameObject(label) { layer = gameObject.layer };
            child.transform.SetParent(transform, false);
            child.AddComponent<MeshFilter>().sharedMesh = mesh;
            child.AddComponent<MeshRenderer>().sharedMaterial = material;
            return child;
        }

        void OnDestroy()
        {
            if (lines) Destroy(lines);
            if (towers) Destroy(towers);
            if (rigging) Destroy(rigging);
            if (supports) Destroy(supports);
            if (material) Destroy(material);
        }

        static Color Tone(int rgb) =>
            new Color((rgb >> 16) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f).linear;

        sealed class Batch
        {
            internal readonly List<Vector3> points = new();
            internal readonly List<Color> colors = new();
            internal readonly List<int> indices = new();
            internal readonly List<(int first, int count, int bay, float t, float weight)> rings = new();

            void Triangle(int a, int b, int c)
            {
                indices.Add(a);
                indices.Add(b);
                indices.Add(c);
            }

            internal void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color tint)
            {
                int k = points.Count;
                points.Add(a); points.Add(b); points.Add(c);
                colors.Add(tint); colors.Add(tint); colors.Add(tint);
                Triangle(k, k + 1, k + 2);
                if (d == c) return;
                points.Add(d); colors.Add(tint);
                Triangle(k, k + 2, k + 3);
            }

            internal void Bar(Vector3 a, Vector3 b, float r, Color tint, int sides = 8, float start = 0, float end = 0)
                => Tube(new[] { a, b }, r, tint, sides, start, end);

            // Duplicate the edges between facets. Adjacent spans share their rings.
            internal void Tube(Vector3[] path, float r, Color tint, int sides = 8, float start = 0, float end = 0)
            {
                int stride = sides * 2, last = path.Length - 1, previous = 0;
                if (sides == 4) r *= Mathf.Sqrt(2);
                for (int j = 0; j <= last; j++)
                {
                    var p = path[j];
                    var axis = (path[Mathf.Min(j + 1, last)] - path[Mathf.Max(0, j - 1)]).normalized;
                    var u = Mathf.Abs(axis.x) > .9f ? Vector3.up : Vector3.right;
                    var v = Vector3.Cross(axis, u).normalized;
                    int first = points.Count;
                    for (int i = 0; i < sides; i++)
                    {
                        float a = (i + .5f) * (2 * Mathf.PI / sides);
                        var q = p + r * (Mathf.Cos(a) * u + Mathf.Sin(a) * v);
                        points.Add(q); points.Add(q);
                        colors.Add(tint); colors.Add(tint);
                        if (j == 0) continue;
                        int k = 2 * i + 1, next = (k + 1) % stride;
                        Triangle(previous + k, previous + next, first + next);
                        Triangle(previous + k, first + next, first + k);
                    }
                    previous = first;
                    if (j == 0 || j == last)
                    {
                        int cap = points.Count;
                        for (int i = 0; i < sides; i++)
                        {
                            points.Add(points[first + i * 2]);
                            colors.Add(tint);
                            if (i < 2) continue;
                            if (j == 0) Triangle(cap, cap + i, cap + i - 1);
                            else Triangle(cap, cap + i - 1, cap + i);
                        }
                    }
                    float weight = Mathf.Lerp(start, end, (float)j / last);
                    if (weight == 0) continue;
                    int bay = Mathf.Clamp(Mathf.FloorToInt(p.z / Step), 0, Bays - 1);
                    rings.Add((first, points.Count - first, bay, p.z / Step - bay, weight));
                }
            }
        }
    }
}
