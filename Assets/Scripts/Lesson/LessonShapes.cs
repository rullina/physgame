using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Meadow.Lesson
{
    /// <summary>Small flat-shaded meshes for the Meadow shader, which reads vertex colors.</summary>
    public sealed class LessonShapes
    {
        // The Meadow shader picks its look from vertex alpha.
        public const float Lit = .55f, Flat = .25f;

        readonly List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
        readonly List<Color> colors = new List<Color>();
        readonly List<int> triangles = new List<int>();

        public static Color Paint(int rgb, float mode = Lit)
        {
            var color = new Color((rgb >> 16) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f).linear;
            color.a = mode;
            return color;
        }

        /// <summary>Flat triangle whose normal faces away from the point inside.</summary>
        public void Triangle(Vector3 a, Vector3 b, Vector3 c, Color color, Vector3 inside)
        {
            var normal = Vector3.Cross(b - a, c - a).normalized;
            if (Vector3.Dot(normal, (a + b + c) / 3 - inside) < 0)
            {
                (b, c) = (c, b);
                normal = -normal;
            }
            foreach (var point in new[] { a, b, c })
            {
                triangles.Add(points.Count);
                points.Add(point);
                normals.Add(normal);
                colors.Add(color);
            }
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color, Vector3 inside)
        {
            Triangle(a, b, c, color, inside);
            Triangle(a, c, d, color, inside);
        }

        public void Box(Vector3 center, Vector3 size, Color color, Quaternion turn)
        {
            Vector3 x = turn * Vector3.right * (size.x / 2), y = turn * Vector3.up * (size.y / 2),
                z = turn * Vector3.forward * (size.z / 2);
            void Side(Vector3 out_, Vector3 u, Vector3 v) => Quad(center + out_ - u - v, center + out_ + u - v,
                center + out_ + u + v, center + out_ - u + v, color, center);
            Side(x, y, z); Side(-x, y, z);
            Side(y, x, z); Side(-y, x, z);
            Side(z, x, y); Side(-z, x, y);
        }

        public Mesh Build(string name)
        {
            var mesh = new Mesh
            {
                name = name,
                indexFormat = points.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16
            };
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            points.Clear();
            normals.Clear();
            colors.Clear();
            triangles.Clear();
            return mesh;
        }

        public static GameObject Show(string name, Mesh mesh, Material material, Transform parent, bool shadow)
        {
            var item = new GameObject(name);
            item.transform.SetParent(parent, false);
            item.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = item.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return item;
        }
    }
}
