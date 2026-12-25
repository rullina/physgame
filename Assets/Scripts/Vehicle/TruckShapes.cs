using System.Collections.Generic;
using UnityEngine;

namespace Meadow.Vehicle
{
    /// <summary>Small flat-shaded meshes and URP materials made in code.</summary>
    public static class TruckShapes
    {
        static readonly Dictionary<Color, Material> paints = new Dictionary<Color, Material>();

        public static Material Paint(Color color)
        {
            if (paints.TryGetValue(color, out var done) && done) return done;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) shader = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (!shader) shader = Shader.Find("Standard");
            var paint = new Material(shader);
            paint.SetColor("_BaseColor", color);
            paint.SetColor("_Color", color);
            paint.SetFloat("_Smoothness", .12f);
            return paints[color] = paint;
        }

        /// <summary>A mesh object with no collider.</summary>
        public static GameObject Part(Transform parent, string name, Mesh mesh, Color color, Vector3 position,
            Quaternion rotation = default)
        {
            var item = new GameObject(name);
            item.transform.SetParent(parent, false);
            item.transform.localPosition = position;
            item.transform.localRotation = rotation.Equals(default(Quaternion)) ? Quaternion.identity : rotation;
            item.AddComponent<MeshFilter>().sharedMesh = mesh;
            item.AddComponent<MeshRenderer>().sharedMaterial = Paint(color);
            return item;
        }

        public static Mesh Box(Vector3 size)
        {
            var h = size / 2;
            var points = new List<Vector3>();
            var faces = new List<int>();
            var corner = new Vector3[8];
            for (int i = 0; i < 8; i++)
                corner[i] = new Vector3((i & 1) == 0 ? -h.x : h.x, (i & 2) == 0 ? -h.y : h.y, (i & 4) == 0 ? -h.z : h.z);
            int[,] sides = { { 0, 2, 3, 1 }, { 5, 7, 6, 4 }, { 4, 6, 2, 0 }, { 1, 3, 7, 5 }, { 2, 6, 7, 3 }, { 4, 0, 1, 5 } };
            for (int s = 0; s < 6; s++)
                Quad(points, faces, corner[sides[s, 0]], corner[sides[s, 1]], corner[sides[s, 2]], corner[sides[s, 3]]);
            return Finish("Box", points, faces);
        }

        /// <summary>A cylinder around the X axis, like an axle.</summary>
        public static Mesh Drum(float radius, float length, int sides)
        {
            var points = new List<Vector3>();
            var faces = new List<int>();
            var half = Vector3.right * (length / 2);
            for (int i = 0; i < sides; i++)
            {
                Vector3 a = Rim(i, sides, radius), b = Rim(i + 1, sides, radius);
                Quad(points, faces, a - half, b - half, b + half, a + half);
                Triangle(points, faces, half, a + half, b + half);
                Triangle(points, faces, -half, b - half, a - half);
            }
            return Finish("Drum", points, faces);
        }

        static Vector3 Rim(int i, int sides, float radius)
        {
            float angle = i * 2 * Mathf.PI / sides;
            return new Vector3(0, Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }

        /// <summary>A cone standing on its base at the origin.</summary>
        public static Mesh Cone(float radius, float height, int sides)
        {
            var points = new List<Vector3>();
            var faces = new List<int>();
            var tip = Vector3.up * height;
            for (int i = 0; i < sides; i++)
            {
                float a = i * 2 * Mathf.PI / sides, b = (i + 1) * 2 * Mathf.PI / sides;
                var p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * radius;
                var q = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)) * radius;
                Triangle(points, faces, p, tip, q);
                Triangle(points, faces, p, q, Vector3.zero);
            }
            return Finish("Cone", points, faces);
        }

        public static void Quad(List<Vector3> points, List<int> faces, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Triangle(points, faces, a, b, c);
            Triangle(points, faces, a, c, d);
        }

        public static void Triangle(List<Vector3> points, List<int> faces, Vector3 a, Vector3 b, Vector3 c)
        {
            faces.Add(points.Count);
            points.Add(a);
            faces.Add(points.Count);
            points.Add(b);
            faces.Add(points.Count);
            points.Add(c);
        }

        public static Mesh Finish(string name, List<Vector3> points, List<int> faces)
        {
            var mesh = new Mesh { name = name };
            if (points.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(points);
            mesh.SetTriangles(faces, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
