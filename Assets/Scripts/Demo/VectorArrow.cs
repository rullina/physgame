using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Meadow.Demo
{
    /// <summary>
    /// A flat arrow that turns toward the camera, with a dark rim. It is drawn over the scene,
    /// so the ground and the box never hide a vector.
    /// </summary>
    public sealed class VectorArrow
    {
        const float Rim = .011f, Head = .17f;
        static readonly Color RimColor = new Color(.04f, .06f, .09f, .9f);
        static readonly int Tint = Shader.PropertyToID("_Color");

        readonly GameObject fill, rim;
        readonly Mesh fillMesh, rimMesh;

        public VectorArrow(string name, Transform parent, Color color)
        {
            fill = Layer(name, parent, color, 4001, out fillMesh);
            rim = Layer(name + " rim", parent, new Color(RimColor.r, RimColor.g, RimColor.b, RimColor.a * color.a),
                4000, out rimMesh);
            Show(false);
        }

        public static Material Paint(Color color, int queue)
        {
            var material = new Material(Resources.Load<Shader>("Shaders/DemoArrow")) { renderQueue = queue };
            material.SetColor(Tint, color);
            return material;
        }

        public static GameObject Layer(string name, Transform parent, Color color, int queue, out Mesh mesh)
        {
            var item = new GameObject(name);
            item.transform.SetParent(parent, false);
            mesh = new Mesh { name = name };
            mesh.MarkDynamic();
            item.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = item.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Paint(color, queue);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return item;
        }

        public void Show(bool on)
        {
            fill.SetActive(on);
            rim.SetActive(on);
        }

        public void Set(Vector3 from, Vector3 to, float width, Vector3 eye)
        {
            var span = to - from;
            float length = span.magnitude;
            var across = Vector3.Cross(span, eye - from);
            if (length < .06f || across.sqrMagnitude < 1e-8f)
            {
                Show(false);
                return;
            }
            Show(true);
            var along = span / length;
            across.Normalize();
            float head = Mathf.Min(Head, length * .55f);
            Draw(fillMesh, from, to, along, across, width / 2, head, width * 1.6f, 0);
            Draw(rimMesh, from, to, along, across, width / 2, head, width * 1.6f, Rim);
        }

        static void Draw(Mesh mesh, Vector3 from, Vector3 to, Vector3 along, Vector3 across,
            float half, float head, float wing, float grow)
        {
            var neck = to - along * (head + grow);
            var tail = from - along * grow;
            var end = neck + along * grow * 2;
            float broad = half + grow, spread = wing + grow * 2.2f;
            var points = new[]
            {
                tail - across * broad, tail + across * broad, end + across * broad, end - across * broad,
                neck - across * spread, neck + across * spread, to + along * grow * 2.4f
            };
            mesh.Clear();
            mesh.vertices = points;
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3, 4, 5, 6 };
            mesh.RecalculateBounds();
        }
    }
}
