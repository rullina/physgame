using System.Collections.Generic;
using Meadow.Lesson;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Meadow.Catapult
{
    /// <summary>Moving water, birds, bursts of dust, spray and confetti, and the camera's finishing touches.</summary>
    public sealed class CatapultFx
    {
        const int Across = 62, Along = 56;
        const float WestEdge = -31, NearEdge = 13, Cell = 1f, Level = -2.44f;

        struct Bit
        {
            public Transform Body;
            public Vector3 Velocity, Spin;
            public float Life, Pull;
        }

        readonly Transform root;
        readonly Material paint;
        readonly Mesh water;
        readonly Vector3[] points = new Vector3[Across * Along * 6], normals = new Vector3[Across * Along * 6];
        readonly List<Bit> bits = new List<Bit>();
        readonly Dictionary<int, Mesh> chips = new Dictionary<int, Mesh>();
        readonly Transform[] birds = new Transform[7], wings = new Transform[14];

        public CatapultFx(Transform parent, Material material)
        {
            paint = material;
            root = new GameObject("Effects").transform;
            root.SetParent(parent, false);

            water = new Mesh { name = "Moving water" };
            water.MarkDynamic();
            var colors = new Color[points.Length];
            var order = new int[points.Length];
            var random = new System.Random(7);
            for (int i = 0; i < points.Length; i += 3)
            {
                // Alpha above .8 gives the Meadow shader's glint.
                var tone = LessonShapes.Paint(random.NextDouble() < .5 ? 0x2AA9C4 : 0x2FB4CC);
                tone.a = .9f;
                for (int k = 0; k < 3; k++)
                {
                    colors[i + k] = tone;
                    order[i + k] = i + k;
                }
            }
            Wave(0);
            water.indexFormat = IndexFormat.UInt32;
            water.vertices = points;
            water.normals = normals;
            water.colors = colors;
            water.triangles = order;
            water.bounds = new Bounds(new Vector3(0, Level, NearEdge + Along * Cell / 2),
                new Vector3(Across * Cell + 2, 1, Along * Cell + 2));
            LessonShapes.Show("Water surface", water, paint, root, false);

            var shapes = new LessonShapes();
            Color dark = LessonShapes.Paint(0x2B3448);
            shapes.Triangle(new Vector3(0, 0, .12f), new Vector3(0, 0, -.12f), new Vector3(.55f, .02f, -.05f), dark,
                Vector3.down);
            var wing = shapes.Build("Wing");
            for (int i = 0; i < birds.Length; i++)
            {
                birds[i] = new GameObject("Bird").transform;
                birds[i].SetParent(root, false);
                for (int side = 0; side < 2; side++)
                    wings[i * 2 + side] = LessonShapes.Show("Wing", wing, paint, birds[i], false).transform;
            }
        }

        static float Height(float x, float z, float time) =>
            Level + .03f * Mathf.Sin(.9f * x + .6f * z + 1.5f * time) + .022f * Mathf.Sin(1.7f * z - .8f * x + 2.2f * time);

        void Wave(float time)
        {
            int at = 0;
            for (int j = 0; j < Along; j++)
                for (int i = 0; i < Across; i++)
                {
                    Vector3 P(int a, int b)
                    {
                        float x = WestEdge + a * Cell, z = NearEdge + b * Cell;
                        return new Vector3(x, Height(x, z, time), z);
                    }
                    Vector3 a0 = P(i, j), b0 = P(i + 1, j), c = P(i + 1, j + 1), d = P(i, j + 1);
                    Face(ref at, a0, c, b0);
                    Face(ref at, a0, d, c);
                }
        }

        void Face(ref int at, Vector3 a, Vector3 b, Vector3 c)
        {
            var normal = Vector3.Cross(b - a, c - a).normalized;
            points[at] = a;
            points[at + 1] = b;
            points[at + 2] = c;
            normals[at] = normals[at + 1] = normals[at + 2] = normal;
            at += 3;
        }

        public void Burst(Vector3 at, int color, int count, float speed, float size, float life, float pull = 9.81f)
        {
            if (!chips.TryGetValue(color, out var chip))
            {
                var shapes = new LessonShapes();
                shapes.Box(Vector3.zero, new Vector3(1, .35f, .7f), LessonShapes.Paint(color, LessonShapes.Flat),
                    Quaternion.identity);
                chips[color] = chip = shapes.Build("Chip");
            }
            for (int i = 0; i < count; i++)
            {
                var body = LessonShapes.Show("Bit", chip, paint, root, false).transform;
                body.position = at + Random.insideUnitSphere * .25f;
                body.localScale = Vector3.one * (size * Random.Range(.5f, 1.4f));
                var go = Random.onUnitSphere;
                go.y = Mathf.Abs(go.y) * 1.4f;
                bits.Add(new Bit
                {
                    Body = body, Velocity = go * (speed * Random.Range(.4f, 1f)),
                    Spin = Random.insideUnitSphere * 500, Life = life * Random.Range(.6f, 1.2f), Pull = pull
                });
            }
        }

        public void Tick(float time, float dt)
        {
            Wave(time);
            water.vertices = points;
            water.normals = normals;

            for (int i = 0; i < birds.Length; i++)
            {
                float turn = time * (.11f + .006f * i) + i * .7f, reach = 13 + i * 1.3f;
                var at = new Vector3(Mathf.Cos(turn) * reach - 2, 13 + i % 3 * 1.4f, 36 + Mathf.Sin(turn) * reach * .6f);
                birds[i].SetPositionAndRotation(at,
                    Quaternion.LookRotation(new Vector3(-Mathf.Sin(turn), 0, Mathf.Cos(turn) * .6f)));
                float flap = 28 * Mathf.Sin(time * 5 + i);
                wings[i * 2].localRotation = Quaternion.Euler(0, 0, flap);
                wings[i * 2 + 1].localRotation = Quaternion.Euler(0, 180, flap);
            }

            for (int i = bits.Count - 1; i >= 0; i--)
            {
                var bit = bits[i];
                bit.Life -= dt;
                if (bit.Life <= 0 || !bit.Body)
                {
                    if (bit.Body) Object.Destroy(bit.Body.gameObject);
                    bits.RemoveAt(i);
                    continue;
                }
                bit.Velocity += Vector3.down * (bit.Pull * dt);
                bit.Velocity *= 1 - .8f * dt;
                bit.Body.position += bit.Velocity * dt;
                bit.Body.Rotate(bit.Spin * dt);
                bits[i] = bit;
            }
        }

        /// <summary>Anti-aliasing, a soft bloom, a little contrast and darker corners.</summary>
        public static void Grade(Camera view, Transform parent)
        {
            var data = view.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var volume = new GameObject("Grade").AddComponent<Volume>();
            volume.transform.SetParent(parent, false);
            volume.isGlobal = true;
            volume.priority = 10;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = profile.Add<Bloom>();
            bloom.threshold.Override(.95f);
            bloom.intensity.Override(.45f);
            bloom.scatter.Override(.65f);
            var color = profile.Add<ColorAdjustments>();
            color.contrast.Override(9);
            color.saturation.Override(7);
            var vignette = profile.Add<Vignette>();
            vignette.intensity.Override(.24f);
            vignette.smoothness.Override(.55f);
            volume.sharedProfile = profile;
        }
    }
}
