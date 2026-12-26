using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Meadow.Winter
{
    /// <summary>
    /// Flat-shaded mesh builder using the world kit's vertex layout: linear vertex colour with alpha .55,
    /// UV0 in metres / 2 for the detail map, UV1 = (detail channel, strength).
    /// </summary>
    public sealed class MeshSink
    {
        public const int Wood = 0, Stone = 1, Metal = 2, Fibre = 3;

        readonly List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
        readonly List<Color> colours = new List<Color>();
        readonly List<Vector2> uvs = new List<Vector2>(), surfaces = new List<Vector2>();
        readonly List<int> triangles = new List<int>();

        /// <summary>Detail channel and strength given to the faces added from now on.</summary>
        public int Channel = Stone;
        public float Strength = .25f;

        public int VertexCount => points.Count;

        /// <summary>sRGB hex to the linear vertex colour the shader expects.</summary>
        public static Color Hex(int rgb, float shade = 1)
        {
            var c = new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f).linear;
            return new Color(c.r * shade, c.g * shade, c.b * shade, .55f);
        }

        /// <summary>A triangle facing the side that <paramref name="outward"/> points to.</summary>
        public void Tri(Vector3 a, Vector3 b, Vector3 c, Color colour, Vector3 outward)
        {
            var n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-12f) return;
            n.Normalize();
            if (Vector3.Dot(n, outward) < 0) { var t = b; b = c; c = t; n = -n; }
            Add(a, n, colour);
            Add(b, n, colour);
            Add(c, n, colour);
        }

        /// <summary>A quad given in order around its edge.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color colour, Vector3 outward)
        {
            Tri(a, b, c, colour, outward);
            Tri(a, c, d, colour, outward);
        }

        public void Box(Vector3 centre, Vector3 size, Color colour, Quaternion turn)
        {
            Vector3 x = turn * Vector3.right * (size.x * .5f), y = turn * Vector3.up * (size.y * .5f),
                z = turn * Vector3.forward * (size.z * .5f);
            Side(x, y, z); Side(-x, y, z); Side(y, z, x); Side(-y, z, x); Side(z, x, y); Side(-z, x, y);
            void Side(Vector3 k, Vector3 u, Vector3 v) =>
                Quad(centre + k - u - v, centre + k + u - v, centre + k + u + v, centre + k - u + v, colour, k);
        }

        /// <summary>A closed n-sided frustum from a (radius ra) to b (radius rb). A radius of 0 makes a point.</summary>
        public void Cone(Vector3 a, float ra, Vector3 b, float rb, Color colour, int sides = 8)
        {
            var axis = (b - a).normalized;
            var u = Vector3.Cross(axis, Mathf.Abs(axis.y) < .9f ? Vector3.up : Vector3.right).normalized;
            var v = Vector3.Cross(axis, u);
            for (int i = 0; i < sides; i++)
            {
                float p = i * Mathf.PI * 2 / sides, q = (i + 1) * Mathf.PI * 2 / sides;
                Vector3 d = u * Mathf.Cos(p) + v * Mathf.Sin(p), e = u * Mathf.Cos(q) + v * Mathf.Sin(q);
                var side = d + e;
                if (rb > 0) Quad(a + d * ra, a + e * ra, b + e * rb, b + d * rb, colour, side);
                else Tri(a + d * ra, a + e * ra, b, colour, side + axis * .3f);
                if (ra > 0) Tri(a, a + e * ra, a + d * ra, colour, -axis);
                if (rb > 0) Tri(b, b + d * rb, b + e * rb, colour, axis);
            }
        }

        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            if (points.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetColors(colours);
            mesh.SetUVs(0, uvs);
            mesh.SetUVs(1, surfaces);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        void Add(Vector3 p, Vector3 n, Color colour)
        {
            float x = Mathf.Abs(n.x), y = Mathf.Abs(n.y), z = Mathf.Abs(n.z);
            var uv = y >= x && y >= z ? new Vector2(p.x, p.z) : x >= z ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y);
            triangles.Add(points.Count);
            points.Add(p);
            normals.Add(n);
            colours.Add(colour);
            uvs.Add(uv * .5f);
            surfaces.Add(new Vector2(Channel, Strength));
        }
    }
}
