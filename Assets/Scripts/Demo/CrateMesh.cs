using System.Collections.Generic;
using UnityEngine;

namespace Meadow.Demo
{
    /// <summary>A plank crate with metal edges, colored per vertex for the Meadow/Alpine shader.</summary>
    public static class CrateMesh
    {
        const float Lit = 1; // Alpine reads vertex alpha: 1 is lit with a warm rim.

        public static Mesh Build(float size, bool ice)
        {
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var colors = new List<Color>();
            var triangles = new List<int>();
            void Slab(Vector3 center, Vector3 extent, Color color)
            {
                for (int axis = 0; axis < 3; axis++)
                    for (int sign = -1; sign <= 1; sign += 2)
                    {
                        Vector3 normal = Vector3.zero, u = Vector3.zero, v = Vector3.zero;
                        normal[axis] = sign;
                        u[(axis + 1) % 3] = extent[(axis + 1) % 3] / 2;
                        v[(axis + 2) % 3] = extent[(axis + 2) % 3] / 2 * sign;
                        var face = center + normal * (extent[axis] / 2);
                        int first = points.Count;
                        points.Add(face - u - v);
                        points.Add(face + u - v);
                        points.Add(face + u + v);
                        points.Add(face - u + v);
                        for (int k = 0; k < 4; k++)
                        {
                            normals.Add(normal);
                            colors.Add(color);
                        }
                        triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
                    }
            }

            var dark = Tone(ice ? 0x3E7FA8 : 0x7A431F);
            var plank = Tone(ice ? 0x8FD8F0 : 0xD98A32);
            var pale = Tone(ice ? 0xC4F1FF : 0xF0AE4C);
            var metal = Tone(ice ? 0x2C5570 : 0x2F4858);
            float half = size / 2, edge = size * .09f, board = (size - edge * 2) / 4;
            Slab(Vector3.zero, Vector3.one * (size - edge * .7f), dark);
            // Four boards on each face.
            for (int axis = 0; axis < 3; axis++)
                for (int sign = -1; sign <= 1; sign += 2)
                    for (int i = 0; i < 4; i++)
                    {
                        var center = Vector3.zero;
                        var extent = Vector3.zero;
                        int across = axis == 1 ? 2 : 1, along = 3 - axis - across;
                        center[axis] = sign * (half - edge * .25f);
                        center[across] = -half + edge + board * (i + .5f);
                        extent[axis] = edge * .3f;
                        extent[across] = board * .9f;
                        extent[along] = size - edge * 1.6f;
                        Slab(center, extent, i % 2 == 0 ? plank : pale);
                    }
            // The twelve edges.
            for (int axis = 0; axis < 3; axis++)
                for (int a = -1; a <= 1; a += 2)
                    for (int b = -1; b <= 1; b += 2)
                    {
                        var center = Vector3.zero;
                        var extent = Vector3.one * edge;
                        center[(axis + 1) % 3] = a * (half - edge / 2);
                        center[(axis + 2) % 3] = b * (half - edge / 2);
                        extent[axis] = size;
                        Slab(center, extent, metal);
                    }

            var mesh = new Mesh { name = ice ? "Slippery crate" : "Crate" };
            mesh.vertices = points.ToArray();
            mesh.normals = normals.ToArray();
            mesh.colors = colors.ToArray();
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateBounds();
            return mesh;
        }

        static Color Tone(int code)
        {
            var color = new Color((code >> 16) / 255f, ((code >> 8) & 255) / 255f, (code & 255) / 255f).linear;
            color.a = Lit;
            return color;
        }
    }
}
