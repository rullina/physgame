using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Meadow.Movement
{
    // A pair of wildflower crowns. The nearby one cups a second ball. Both pop
    // only when their own first contacts agree in space and time.
    public sealed class LandingFlowers : MonoBehaviour
    {
        internal float Lift;
        internal bool Ready;
        Transform bloom, cup, spray;
        Mesh wreath, leaves, petals;
        float open, bounce, bloomAt;
        static readonly Color Cream = new(1, .905f, .63f);
        static readonly Color Gold = new(1, .42f, .027f);
        static readonly Color Green = new(.089f, .29f, .034f);

        internal static LandingFlowers Plant(Vector3 center, Material paint, int seed)
        {
            var origin = new GameObject("Daisies").transform;
            origin.position = center;
            var group = origin.gameObject.AddComponent<LandingFlowers>();
            group.wreath = Garden(seed, 0);
            group.leaves = Garden(seed, 1);
            group.petals = Garden(seed, 2);
            group.bloom = Part(group.wreath);
            group.cup = Part(group.leaves);
            group.spray = Part(group.petals);
            group.Clear();
            return group;

            Transform Part(Mesh mesh)
            {
                var item = new GameObject(mesh.name);
                item.transform.SetParent(origin, false);
                item.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = item.AddComponent<MeshRenderer>();
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.sharedMaterial = paint;
                return item.transform;
            }
        }

        internal void Clear()
        {
            Lift = open = bounce = 0;
            if (bloom) bloom.localScale = new Vector3(1, .64f, 1);
            Ready = false;
            bloomAt = -10;
            cup.gameObject.SetActive(false);
            spray.gameObject.SetActive(false);
        }

        internal void HideSpray(bool hide) => spray.GetComponent<Renderer>().forceRenderingOff = hide;

        internal void Touch() => bounce = 1;

        internal void Burst()
        {
            bloomAt = Time.time;
            spray.gameObject.SetActive(true);
        }

        void LateUpdate()
        {
            open = Mathf.MoveTowards(open, Ready ? 1 : 0, Time.deltaTime * 4);
            bounce = Mathf.MoveTowards(bounce, 0, Time.deltaTime * 2.4f);
            float pulse = open * (.17f + .085f * Mathf.Sin(Time.time * 6));
            float hit = Mathf.Sin(bounce * Mathf.PI);
            bloom.localScale = new Vector3(1, .64f + pulse + .42f * open + 1.1f * hit, 1) * (1 + .15f * hit);
            float raised = cup.gameObject.activeSelf ? cup.localScale.y : 0;
            raised = Mathf.MoveTowards(raised, Lift, Time.deltaTime * 5.8f);
            cup.gameObject.SetActive(raised > .008f);
            if (raised > .008f) cup.localScale = new Vector3(1, raised, 1);
            if (!spray.gameObject.activeSelf) return;
            float t = Time.time - bloomAt;
            if (t > 1.01f) { spray.gameObject.SetActive(false); return; }
            spray.localPosition = Vector3.up * (4.25f * t - 4.9f * t * t);
            spray.localScale = Vector3.one * (.72f + 1.18f * t);
            spray.localRotation = Quaternion.Euler(0, 62 * t, 0);
        }

        static Mesh Garden(int seed, int part)
        {
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var colors = new List<Color>();
            var faces = new List<int>();
            var rng = new System.Random(seed);
            float Next(float min, float max) => Mathf.Lerp(min, max, (float)rng.NextDouble());
            Vector3 Dir(float a) => new(Mathf.Cos(a), 0, Mathf.Sin(a));
            void Vertex(Vector3 p, Color col)
            {
                points.Add(p);
                colors.Add(col);
                normals.Add(Vector3.up);
            }
            void Blade(Vector3 a, Vector3 b, Vector3 axis, float width, Color col)
            {
                int start = points.Count;
                Vector3 mid = Vector3.Lerp(a, b, .6f);
                Color shade = Color.Lerp(col, Green, .21f);
                Vertex(a, shade);
                Vertex(mid + axis * width, col);
                Vertex(b, col);
                Vertex(mid - axis * width, col);
                faces.Add(start);
                faces.Add(start + 1);
                faces.Add(start + 2);
                faces.Add(start);
                faces.Add(start + 2);
                faces.Add(start + 3);
            }
            int n = part == 0 ? 22 : part == 1 ? 9 : 46;
            for (int i = 0; i < n; ++i)
            {
                float angle = (i + Next(-.19f,.19f)) * Mathf.PI * 2 / n;
                Vector3 radial = Dir(angle), side = Dir(angle + Mathf.PI * .5f);
                if (part == 1)
                {
                    Blade(radial * .16f, radial * Next(.14f, .29f) + Vector3.up * Next(1, 1.18f), side, .058f,
                        i % 2 == 0 ? Green : new Color(.22f,.456f,.065f));
                    continue;
                }
                var root = radial * Next(.49f, .68f);
                if (part == 2)
                {
                    root += radial * Next(-.24f, .10f) + Vector3.up * Next(-.09f, .38f);
                    Blade(root, root + radial * Next(.07f, .15f) + Vector3.up * Next(-.15f, .185f), side, .053f,
                        i % 3 == 0 ? Gold : Cream);
                    continue;
                }

                var tip = root + Vector3.up * Next(.082f, .151f) + radial * .028f;
                Blade(root, tip, side, .018f, Green);
                Blade(root, root + radial * .126f + Vector3.up * .1f, side, .038f, Green);
                var flower = i % 4 == 1 ? new Color(1, .65f, .065f) : Cream;
                for (int j = 0; j < 7; j++)
                {
                    var axis = Dir(angle + j * 2 * Mathf.PI / 7);
                    var b = tip + axis * Next(.078f,.115f) + Vector3.up * Next(.01f,.049f);
                    Blade(tip, b, Vector3.Cross(Vector3.up,axis), .032f, flower);
                }
                var center = tip + Vector3.up * .013f;
                Blade(center + radial * .042f, center - radial * .042f, side, .035f, Gold);
            }
            var mesh = new Mesh { name = part == 0 ? "Buttercups" : part == 1 ? "Stems" : "Loose petals" };
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetTriangles(faces, 0);
            return mesh;
        }

        void OnDestroy()
        {
            if (wreath) Destroy(wreath);
            if (leaves) Destroy(leaves);
            if (petals) Destroy(petals);
        }
    }
}
