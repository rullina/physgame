using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Meadow.Movement
{
    internal sealed class LivingTrack : MonoBehaviour
    {
        const int MaxSamples = 256;
        // Four blades, two crossed stem faces and five petals at most per sample.
        readonly List<Vector3> points = new(MaxSamples * 44);
        readonly List<Vector3> normals = new(MaxSamples * 44);
        readonly List<Color32> colors = new(MaxSamples * 44);
        readonly List<int> faces = new(MaxSamples * 66);
        static readonly Color32 Root = new(7, 45, 6, 140);
        static readonly Color32 Green = new(44, 158, 12, 140);
        static readonly Color32 Lime = new(122, 202, 19, 140);
        static readonly Color32 Honey = new(246, 79, 2, 140);
        static readonly Color32 Yellow = new(255, 204, 15, 140);

        Collider pasture;
        GameObject patch;
        Mesh mesh;
        System.Random random;
        Vector3 previous, anchor;
        float next;
        int samples, untilFlower;

        internal void Begin(Collider ground, Vector3 origin)
        {
            Clear();
            if (!ground || !ground.TryGetComponent<Renderer>(out var surface) || !surface.sharedMaterial) return;
            pasture = ground;
            previous = anchor = origin;
            random = new System.Random(713);
            next = .08f;
            samples = 0;
            untilFlower = random.Next(3, 6);

            // Keep the geometry on the pasture even if the host follows the ball.
            patch = new GameObject("Living track");
            patch.transform.position = origin;
            patch.transform.SetParent(ground.transform, true);
            mesh = new Mesh { name = "Meadow sprouts" };
            mesh.MarkDynamic();
            patch.AddComponent<MeshFilter>().sharedMesh = mesh;
            var foliage = patch.AddComponent<MeshRenderer>();
            foliage.sharedMaterial = surface.sharedMaterial; // Meadow/Alpine, lit vertex colors
            foliage.shadowCastingMode = ShadowCastingMode.Off;
        }

        internal void Paint(Vector3 ballCentre, float radius, float dt)
        {
            if (!pasture || !patch || dt <= 0 || samples >= MaxSamples) return;
            var start = previous;
            previous = ballCentre;
            var delta = ballCentre - start;
            float distance = Mathf.Sqrt(delta.x * delta.x + delta.z * delta.z);
            if (distance <= 0) return;
            if (distance > 3f) { next = .08f; return; } // Skip teleports.

            int before = points.Count;
            var side = new Vector3(delta.z, 0, -delta.x) / distance;
            float spread = Mathf.Clamp(radius * .86f, .14f, .34f);
            while (next <= distance && samples < MaxSamples)
            {
                Plant(start + delta * (next / distance), side, spread, radius);
                next += Range(.19f, .31f);
                samples++;
            }
            next -= distance;
            if (points.Count == before) return;
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetTriangles(faces, 0);
        }

        void Plant(Vector3 centre, Vector3 side, float spread, float radius)
        {
            var down = Vector3.down;
            var up = Vector3.up;
            if (!pasture.Raycast(new Ray(centre + up * .08f, down), out var path, radius + 12f)
                || path.normal.y < .82f) return;

            // Probe the offset root separately. Reject ledges and steep cross-slopes.
            float offset = Range(-spread, spread);
            var from = path.point + side * offset + up * .3f;
            if (!pasture.Raycast(new Ray(from, down), out var soil, .6f) || soil.normal.y < .82f
                || Mathf.Abs(soil.point.y - path.point.y) > .035f + .7f * Mathf.Abs(offset)) return;

            var root = soil.point - anchor - up * .012f;
            float angle = Range(0, 2 * Mathf.PI);
            float height = Range(.11f, .19f);
            for (int i = 0; i < 4; ++i)
            {
                var dir = Heading(angle + i * 2.4f);
                var tip = root + dir * Range(.04f, .105f) + up * (height * Range(.68f, 1.1f));
                Leaf(root, tip, Vector3.Cross(up, dir) * Range(.012f, .023f), Root,
                    Color32.Lerp(Green, Lime, Range(0, 1)));
            }

            if (--untilFlower > 0) return;
            untilFlower = random.Next(6, 12);
            var cup = root + up * (height + .058f) + Heading(angle) * .032f;
            Leaf(root, cup, Vector3.right * .007f, Root, Green);
            Leaf(root, cup, Vector3.forward * .007f, Root, Green);
            for (int i = 0; i < 5; ++i)
            {
                var dir = Heading(angle + i * (2 * Mathf.PI / 5));
                var tip = cup + dir * .048f + up * (.018f + .014f * dir.x);
                Leaf(cup, tip, Vector3.Cross(up, dir) * .021f, Honey, Yellow);
            }
        }

        float Range(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        static Vector3 Heading(float a) => new(Mathf.Cos(a), 0, Mathf.Sin(a));

        void Leaf(Vector3 a, Vector3 b, Vector3 wing, Color32 baseColor, Color32 tipColor)
        {
            int n = points.Count;
            var mid = Vector3.Lerp(a, b, .46f);
            points.Add(a); points.Add(mid + wing); points.Add(b); points.Add(mid - wing);
            colors.Add(baseColor); colors.Add(tipColor); colors.Add(tipColor); colors.Add(tipColor);
            for (int i = 0; i < 4; ++i) normals.Add(Vector3.up);
            faces.Add(n); faces.Add(n + 1); faces.Add(n + 2);
            faces.Add(n); faces.Add(n + 2); faces.Add(n + 3);
        }

        internal void Clear()
        {
            pasture = null;
            if (patch) { patch.SetActive(false); Destroy(patch); }
            if (mesh) Destroy(mesh);
            patch = null;
            mesh = null;
            points.Clear();
            normals.Clear();
            colors.Clear();
            faces.Clear();
        }

        void OnDisable() => Clear();
    }
}
