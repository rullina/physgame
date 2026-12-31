using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Meadow.Movement
{
    internal sealed class HallLines : MonoBehaviour
    {
        static readonly int Tint = Shader.PropertyToID("_Tint");
        MeshRenderer lines;
        Material ink;
        Mesh mesh;

        internal void Build(Vector3 start, Vector3 along)
        {
            if (!lines)
            {
                var shader = Shader.Find("Meadow/Diagram");
                if (!shader)
                {
                    Debug.LogError("HallLines requires Meadow/Diagram.", this);
                    return;
                }

                mesh = new Drawing().Create();
                ink = new Material(shader) { name = "Hall ink" };
                var hall = new GameObject("Hall lines") { layer = gameObject.layer };
                hall.transform.SetParent(transform, true);
                hall.AddComponent<MeshFilter>().sharedMesh = mesh;
                lines = hall.AddComponent<MeshRenderer>();
                lines.sharedMaterial = ink;
                lines.shadowCastingMode = ShadowCastingMode.Off;
                lines.receiveShadows = false;
                lines.lightProbeUsage = LightProbeUsage.Off;
                lines.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }

            along.y = 0;
            var facing = along.sqrMagnitude > .0001f ? Quaternion.LookRotation(along) : Quaternion.identity;
            lines.transform.SetPositionAndRotation(start, facing);
            Fade(1f);
        }

        internal void Fade(float visible)
        {
            if (!lines) return;
            float opacity = Mathf.Clamp01(visible);
            lines.enabled = opacity > 0;
            ink.SetColor(Tint, new Color(1, 1, 1, opacity));
        }

        void OnDestroy()
        {
            if (lines) Destroy(lines.gameObject);
            if (mesh) Destroy(mesh);
            if (ink) Destroy(ink);
        }

        sealed class Drawing
        {
            readonly List<Vector3> points = new(3840);
            readonly List<Color32> colors = new(3840);
            readonly List<int> indices = new(8640);
            static readonly Vector3 Eye = new(0, 1.9f, -4.6f);

            internal Mesh Create()
            {
                Ridge(-1, new float[] { 1.1f, 2.7f, 3.5f, 5.3f, 3.1f, 4.2f, 6.9f, 4.5f, 5.2f, 3.4f });
                Ridge( 1, new float[] { 1.0f, 2.2f, 4.6f, 3.2f, 4.4f, 3.5f, 5.7f, 7.5f, 4.7f, 5.4f });
                Ribs(-1);
                Ribs(1);
                Parabola(new Vector3(-5.65f, 3.15f, 9.6f));
                Pendulum(new Vector3(5.05f, 4.38f, 8.5f));

                var result = new Mesh { name = "Hall linework" };
                result.SetVertices(points);
                result.SetColors(colors);
                result.SetTriangles(indices, 0);
                result.UploadMeshData(true);
                return result;
            }

            // A bright core and two feathered edges in one strip. Width is set once
            // from the opening view. All strokes then stay fixed in the world.
            void Line(Vector3 a, Vector3 b, float alpha, float width = 1f)
            {
                Vector3 ray = (a + b) * .5f - Eye;
                Vector3 side = Vector3.Cross(b - a, ray).normalized * (.00035f * ray.z * width);
                int first = points.Count;
                Pair(-3f, 0);
                Pair(-.72f, alpha);
                Pair(.72f, alpha);
                Pair(3f, 0);
                for (int i = first; i < first + 6; i += 2)
                {
                    indices.Add(i); indices.Add(i + 1); indices.Add(i + 2);
                    indices.Add(i + 2); indices.Add(i + 1); indices.Add(i + 3);
                }

                void Pair(float offset, float opacity)
                {
                    Color32 c = new(255, 255, 255, (byte)(opacity * 255f));
                    points.Add(a + side * offset);
                    points.Add(b + side * offset);
                    colors.Add(c);
                    colors.Add(c);
                }
            }

            void Ridge(int side, float[] heights)
            {
                Vector3 last = default, foot = default;
                for (int i = 0; i < heights.Length; i++)
                {
                    float x = side * (5.5f + i * 4.9f);
                    var crest = new Vector3(x, heights[i], 46 + i % 3 * 2);
                    var fold = new Vector3(x - side * (i % 2 == 0 ? 1.6f : 3.2f), heights[i] * .49f, 40);
                    if (i > 0)
                    {
                        Line(last, crest, i == 1 ? .13f : .32f, .87f);
                        Line(foot, fold, .095f, .8f);
                        Line(crest, fold, .13f, .75f);
                        if (i % 2 == 0) Line(last, fold, .075f, .7f);
                    }
                    last = crest;
                    foot = fold;
                }
            }

            void Ribs(int side)
            {
                foreach (float z in new float[] { 7, 10, 13, 15, 31, 36 })
                {
                    float light = z < 20 ? .17f : .085f;
                    float span = z < 20 ? 12f : 7.2f;
                    var post = new Vector3(span * side, .04f, z);
                    var spring = new Vector3(post.x, 4.1f, z);
                    Line(post, spring, light);
                    var prev = spring;
                    for (int i = 1; i <= 12; i++)
                    {
                        float angle = i * Mathf.PI / 24;
                        var next = new Vector3(side * (4 + (span - 4) * Mathf.Cos(angle)), 4.1f + 6 * Mathf.Sin(angle), z);
                        Line(prev, next, light * (1 - i / 14f));
                        prev = next;
                    }
                    Line(spring - Vector3.right * .2f, spring + Vector3.right * .2f, light * 2);
                }
                foreach (float y in new float[] { .08f, .24f, 4.1f })
                    Line(new Vector3(12 * side, y, 6), new Vector3(12 * side, y, 15), .14f);
            }

            void Parabola(Vector3 origin)
            {
                Vector3 x = Vector3.right, y = Vector3.up;
                Line(origin - 2.28f * x, origin + 2.28f * x, .48f, .8f);
                Line(origin - .21f * y, origin + 1.87f * y, .45f, .8f);
                for (int i = -4; i <= 4; i++)
                {
                    Vector3 p = origin + i * .45f * x;
                    if (i != 0) Line(p - .045f * y, p + .045f * y, .46f);
                }
                var prev = origin - x * 1.8f;
                for (int i = 1; i <= 48; i++)
                {
                    float t = i / 24f - 1;
                    var p = origin + 1.8f * t * x + 1.55f * (1 - t * t) * y;
                    Line(prev, p, .92f, 1.13f);
                    prev = p;
                }
                Ring(origin - 1.8f * x, .048f, 2.2f);
                Ring(origin + 1.8f * x, .048f, 2.2f);
                Ring(origin + 1.55f * y, .048f, 2.2f);
            }

            static Vector3 Swing(float angle) => new(Mathf.Sin(angle), -Mathf.Cos(angle), 0);

            void Pendulum(Vector3 pivot)
            {
                const float length = 1.75f, angle = .76f;
                Line(pivot - .43f * Vector3.right, pivot + .43f * Vector3.right, .52f);
                for (int i = 0; i < 12; i++)
                    Line(pivot + Vector3.down * (i * .16f), pivot + Vector3.down * (i * .16f + .085f), .35f, .8f);
                for (int i = 0; i < 24; i++)
                {
                    float t = angle * (i / 12f - 1);
                    Line(pivot + Swing(t) * length, pivot + Swing(t + angle / 20) * length, .47f, .82f);
                    Line(pivot + Swing(i * angle / 24) * .52f, pivot + Swing((i + 1) * angle / 24) * .52f, .66f);
                }
                Line(pivot, pivot + Swing(-angle) * length, .2f);
                Line(pivot, pivot + Swing(angle) * (length - .135f), .93f, 1.14f);
                Ring(pivot, .048f, 2.2f);
                Ring(pivot + Swing(angle) * length, .135f, 1.4f);
            }

            void Ring(Vector3 center, float radius, float width)
            {
                const float step = 2 * Mathf.PI / 24;
                for (int i = 0; i < 24; i++)
                    Line(center + radius * Swing(i * step), center + radius * Swing((i + 1) * step), .98f, width);
            }
        }
    }
}
