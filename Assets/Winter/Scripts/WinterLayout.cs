using System;
using UnityEngine;

namespace Meadow.Winter
{
    /// <summary>A named stop on the road. Position is on the centre line; Facing is the driving yaw in degrees.</summary>
    public readonly struct Place
    {
        public readonly string Name;
        public readonly Vector3 Position;
        public readonly float Facing;

        public Place(string name, Vector3 position, float facing)
        {
            Name = name;
            Position = position;
            Facing = facing;
        }
    }

    /// <summary>
    /// The shape of the winter valley: one loop road, a frozen lake, a gorge under the bridge, a mountain pass
    /// and the walls round the edge. Everything is worked out from the numbers here, lazily and the same way
    /// every time. The ground is a height grid, so Height is exactly the terrain mesh.
    /// </summary>
    public static class WinterLayout
    {
        public const float Half = 260;
        public const float RoadWidth = 7;
        public const float LakeRadius = 40;
        /// <summary>How far the ground lies under the road surface.</summary>
        internal const float Bed = .12f;
        internal const float GorgeSouth = 55, GorgeNorth = 222, BridgeX = 65;
        /// <summary>Half the length of the bridge deck.</summary>
        internal const float DeckHalf = 13.5f;
        const float Cell = 2.5f;

        public static Vector3 LakeCentre => new Vector3(-62, 3.5f, 114);

        // Clockwise from the camp: x, height, z. Heights are smoothed afterwards.
        static readonly Vector3[] Keys =
        {
            new Vector3(-130, 0, -100), // camp
            new Vector3(-132, 0, -68),
            new Vector3(-150, 1.5f, -28), // forest
            new Vector3(-154, 3, 30),
            new Vector3(-136, 3.5f, 78),
            new Vector3(-118, 3.5f, 122), // lake
            new Vector3(-88, 3.5f, 153),
            new Vector3(-52, 3.5f, 163),
            new Vector3(-18, 3.5f, 156),
            new Vector3(14, 6.5f, 147),
            new Vector3(40, 8, 146), // bridge, straight
            new Vector3(65, 8, 146),
            new Vector3(90, 8, 146),
            new Vector3(116, 9.5f, 141), // climb
            new Vector3(145, 13.3f, 122),
            new Vector3(162, 17.5f, 90),
            new Vector3(166, 21.3f, 55),
            new Vector3(166, 24.5f, 28), // pass
            new Vector3(166, 24.5f, 0),
            new Vector3(160, 21.5f, -31),
            new Vector3(140, 17.5f, -62),
            new Vector3(112, 13.5f, -88), // descent
            new Vector3(95, 10, -120),
            new Vector3(64, 7, -148),
            new Vector3(20, 4, -161),
            new Vector3(-30, 2, -160),
            new Vector3(-78, .5f, -151),
            new Vector3(-112, 0, -134),
            new Vector3(-127, 0, -118),
        };

        static Vector3[] road, field;
        static Place[] places;
        static float[] lines, heights;
        static bool[] split;

        public static Vector3[] Road => road ?? (road = MakeRoad());

        public static Place[] Places
        {
            get
            {
                if (places != null) return places;
                var camp = At(0, "Camp");
                return places = new[]
                {
                    camp,
                    At(Nearest(-153, 18), "Forest"),
                    At(Nearest(-55, 163), "Lake"),
                    At(Nearest(BridgeX, 146), "Bridge"),
                    At(Nearest(166, 28), "Pass"),
                };
            }
        }

        static Place At(int i, string name)
        {
            var r = Road;
            var along = r[(i + 1) % r.Length] - r[(i + r.Length - 1) % r.Length];
            return new Place(name, r[i], Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg);
        }

        static int Nearest(float x, float z)
        {
            var r = Road;
            int best = 0;
            float near = float.MaxValue;
            for (int i = 0; i < r.Length; i++)
            {
                float d = (r[i].x - x) * (r[i].x - x) + (r[i].z - z) * (r[i].z - z);
                if (d < near) { near = d; best = i; }
            }
            return best;
        }

        // A closed centripetal Catmull-Rom curve through the keys, resampled every two metres.
        static Vector3[] MakeRoad()
        {
            const int fine = 40;
            int n = Keys.Length;
            var dense = new Vector3[n * fine];
            for (int i = 0; i < n; i++)
            {
                Vector3 a = Flat(Keys[(i + n - 1) % n]), b = Flat(Keys[i]), c = Flat(Keys[(i + 1) % n]),
                    d = Flat(Keys[(i + 2) % n]);
                float t1 = Mathf.Sqrt(Vector3.Distance(a, b)), t2 = t1 + Mathf.Sqrt(Vector3.Distance(b, c)),
                    t3 = t2 + Mathf.Sqrt(Vector3.Distance(c, d));
                for (int k = 0; k < fine; k++)
                {
                    float u = k / (float)fine, t = t1 + (t2 - t1) * u;
                    var a1 = a * ((t1 - t) / t1) + b * (t / t1);
                    var a2 = b * ((t2 - t) / (t2 - t1)) + c * ((t - t1) / (t2 - t1));
                    var a3 = c * ((t3 - t) / (t3 - t2)) + d * ((t - t2) / (t3 - t2));
                    var b1 = a1 * ((t2 - t) / t2) + a2 * (t / t2);
                    var b2 = a2 * ((t3 - t) / (t3 - t1)) + a3 * ((t - t1) / (t3 - t1));
                    var p = b1 * ((t2 - t) / (t2 - t1)) + b2 * ((t - t1) / (t2 - t1));
                    p.y = Mathf.Lerp(Keys[i].y, Keys[(i + 1) % n].y, u);
                    dense[i * fine + k] = p;
                }
            }

            var length = new float[dense.Length + 1];
            for (int i = 0; i < dense.Length; i++)
                length[i + 1] = length[i] + Vector3.Distance(Flat(dense[i]), Flat(dense[(i + 1) % dense.Length]));
            float total = length[dense.Length];
            var points = new Vector3[Mathf.RoundToInt(total / 2)];
            for (int i = 0, j = 0; i < points.Length; i++)
            {
                float s = i * total / points.Length;
                while (length[j + 1] < s) j++;
                points[i] = Vector3.Lerp(dense[j], dense[(j + 1) % dense.Length],
                    (s - length[j]) / Mathf.Max(1e-5f, length[j + 1] - length[j]));
            }

            // Round off the crests and dips.
            for (int pass = 0; pass < 40; pass++)
            {
                var y = new float[points.Length];
                for (int i = 0; i < points.Length; i++)
                    y[i] = (points[(i + points.Length - 1) % points.Length].y + points[i].y * 2 +
                            points[(i + 1) % points.Length].y) * .25f;
                for (int i = 0; i < points.Length; i++) points[i].y = y[i];
            }
            // Level where it must be: the camp, the lake shore and the bridge.
            for (int i = 0; i < points.Length; i++)
            {
                var p = points[i];
                Level(ref p, Keys[0], 16, 34);
                Level(ref p, new Vector3(BridgeX, 8, 146), DeckHalf + 2, 30);
                float lake = Vector3.Distance(Flat(p), Flat(LakeCentre));
                p.y = Mathf.Lerp(p.y, LakeCentre.y, 1 - Smooth((lake - LakeRadius - 14) / 14));
                points[i] = p;
            }
            return points;
        }

        static void Level(ref Vector3 p, Vector3 key, float inner, float outer)
        {
            float d = Vector3.Distance(Flat(p), Flat(key));
            p.y = Mathf.Lerp(p.y, key.y, 1 - Smooth((d - inner) / (outer - inner)));
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);

        internal static float Smooth(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3 - 2 * t);
        }

        /// <summary>Horizontal distance to the centre line, and the road height at the closest point.</summary>
        internal static float Closest(float x, float z, out float height)
        {
            var r = Road;
            const int stride = 8;
            float coarse = float.MaxValue;
            for (int i = 0; i < r.Length; i += stride)
            {
                float dx = r[i].x - x, dz = r[i].z - z;
                coarse = Mathf.Min(coarse, dx * dx + dz * dz);
            }
            float limit = Mathf.Sqrt(coarse) + stride * 2 + 1;
            limit *= limit;
            float near = float.MaxValue;
            height = 0;
            for (int i = 0; i < r.Length; i += stride)
            {
                float dx = r[i].x - x, dz = r[i].z - z;
                if (dx * dx + dz * dz > limit) continue;
                for (int k = i - stride / 2 - 1; k <= i + stride / 2; k++)
                {
                    Vector3 a = r[(k + r.Length) % r.Length], b = r[(k + 1 + r.Length) % r.Length];
                    float ex = b.x - a.x, ez = b.z - a.z;
                    float t = Mathf.Clamp01(((x - a.x) * ex + (z - a.z) * ez) / (ex * ex + ez * ez));
                    float px = a.x + ex * t - x, pz = a.z + ez * t - z, d = px * px + pz * pz;
                    if (d < near) { near = d; height = a.y + (b.y - a.y) * t; }
                }
            }
            return Mathf.Sqrt(near);
        }

        public static float RoadDistance(float x, float z) => Closest(x, z, out _);

        /// <summary>The x of the gorge's middle line.</summary>
        internal static float GorgeX(float z) => BridgeX + 7 * (1 - Mathf.Cos((z - 146) * .04f));

        /// <summary>How far past the foot of the valley walls a point is; negative inside the valley.</summary>
        internal static float WallDepth(float x, float z)
        {
            float a = Mathf.Abs(x) / 100, b = Mathf.Abs(z) / 100;
            float norm = Mathf.Pow(Mathf.Pow(a, 5) + Mathf.Pow(b, 5), .2f) * 100;
            return norm - (228 + (Mathf.PerlinNoise(x * .03f + 11.3f, z * .03f + 4.7f) - .5f) * 24);
        }

        /// <summary>The road surface on the road and bridge, the terrain everywhere else.</summary>
        public static float Height(float x, float z)
        {
            float d = Closest(x, z, out float y);
            return d <= RoadWidth * .5f ? y : Terrain(x, z);
        }

        /// <summary>The terrain mesh itself.</summary>
        internal static float Terrain(float x, float z)
        {
            Grid();
            int n = lines.Length, i = Index(x), j = Index(z);
            float u = Mathf.Clamp01((x - lines[i]) / (lines[i + 1] - lines[i]));
            float v = Mathf.Clamp01((z - lines[j]) / (lines[j + 1] - lines[j]));
            float a = heights[j * n + i], b = heights[j * n + i + 1], c = heights[(j + 1) * n + i + 1],
                d = heights[(j + 1) * n + i];
            if (split[j * n + i]) // diagonal from (1,0) to (0,1)
                return u + v <= 1 ? a + (b - a) * u + (d - a) * v : c + (d - c) * (1 - u) + (b - c) * (1 - v);
            return u >= v ? a + (b - a) * u + (c - b) * v : a + (c - d) * u + (d - a) * v;
        }

        static int Index(float x)
        {
            const int outer = 6;
            int n = lines.Length;
            if (x >= -Half && x < Half) return outer + Mathf.FloorToInt((x + Half) / Cell);
            int i = x < 0 ? 0 : n - 1 - outer;
            while (i < n - 2 && x >= lines[i + 1]) i++;
            return i;
        }

        /// <summary>Grid lines, the same along x and z: fine inside the map, wider outside it.</summary>
        internal static float[] Lines { get { Grid(); return lines; } }
        internal static float Vertex(int i, int j) => heights[j * lines.Length + i];
        internal static bool Split(int i, int j) => split[j * lines.Length + i];

        static void Grid()
        {
            if (heights != null) return;
            float[] beyond = { 266, 275, 288, 303, 320, 340 };
            int inner = Mathf.RoundToInt(Half * 2 / Cell);
            var at = new float[inner + 1 + beyond.Length * 2];
            for (int i = 0; i < beyond.Length; i++)
            {
                at[beyond.Length - 1 - i] = -beyond[i];
                at[beyond.Length + inner + 1 + i] = beyond[i];
            }
            for (int i = 0; i <= inner; i++) at[beyond.Length + i] = -Half + i * Cell;

            // Road heights every few points, to spread over the whole valley.
            var r = Road;
            field = new Vector3[(r.Length + 3) / 4];
            for (int i = 0; i < field.Length; i++) field[i] = r[i * 4];

            int n = at.Length;
            var h = new float[n * n];
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                    h[j * n + i] = Shape(at[i], at[j]);
            var cut = new bool[n * n];
            for (int j = 0; j < n - 1; j++)
                for (int i = 0; i < n - 1; i++)
                {
                    // Cut each cell along its flatter diagonal, so cliff edges stay crisp.
                    float one = Mathf.Abs(h[j * n + i] - h[(j + 1) * n + i + 1]);
                    float two = Mathf.Abs(h[j * n + i + 1] - h[(j + 1) * n + i]);
                    cut[j * n + i] = Mathf.Abs(one - two) < .15f
                        ? ((i * 73856093 ^ j * 19349663) >> 3 & 1) == 0
                        : two < one;
                }
            lines = at;
            split = cut;
            heights = h;
        }

        static float Shape(float x, float z)
        {
            float road = Closest(x, z, out float roadY);

            float sum = 0, weight = 0;
            foreach (var p in field)
            {
                float d = (p.x - x) * (p.x - x) + (p.z - z) * (p.z - z) + 400;
                float w = 1 / (d * d);
                sum += p.y * w;
                weight += w;
            }
            // Away from the road the land settles to a low valley floor, so the pass has something to look down on.
            float h = Mathf.Lerp(sum / weight, 2.5f, Smooth((road - 14) / 50));

            // Snow hills, growing away from the road.
            float hills = (Mathf.PerlinNoise(x * .019f + 3.1f, z * .019f + 9.7f) - .42f) * 13 +
                          (Mathf.PerlinNoise(x * .057f + 1.4f, z * .057f + 6.2f) - .5f) * 2.4f;
            h += hills * Smooth((road - 8) / 34);

            // Valley walls: a cliff nobody can climb, then a rising shoulder. Its height changes along the valley.
            float wall = WallDepth(x, z);
            if (wall > 0)
            {
                float tall = Mathf.PerlinNoise(x * .021f + 31, z * .021f + 13);
                h += (13 + 14 * tall) * Smooth(wall / 12) + 18 * Mathf.Clamp01((wall - 12) / 80) +
                     (Facets(x, z, 11) - .5f) * 11 * Smooth(wall / 9) +
                     (Mathf.PerlinNoise(x * .085f + 5.5f, z * .085f + .8f) - .5f) * 3 * Smooth(wall / 9);
            }

            // The level shelf at the pass, reaching out to the left of the road.
            float shelf = Mathf.Sqrt((x - 175) * (x - 175) + (z - 28) * (z - 28));
            h = Mathf.Lerp(h, 25 - Bed, 1 - Smooth((shelf - 30) / 16));

            float camp = Mathf.Sqrt((x + 133) * (x + 133) + (z + 100) * (z + 100));
            h = Mathf.Lerp(h, -Bed, 1 - Smooth((camp - 26) / 18));

            float lake = Mathf.Sqrt((x - LakeCentre.x) * (x - LakeCentre.x) + (z - LakeCentre.z) * (z - LakeCentre.z));
            h = Mathf.Lerp(h, LakeCentre.y, 1 - Smooth((lake - LakeRadius - 5) / 16));

            // The road's bed: wide enough that no terrain triangle pokes through the surface.
            h = Mathf.Lerp(roadY - Bed, h, Smooth((road - 7.2f) / 19));

            // The gorge: a long walkable slope at its south end, a cliff at its north end.
            if (z > GorgeSouth && z < GorgeNorth)
            {
                float deep = Smooth((z - GorgeSouth) / 62) * Smooth((GorgeNorth - z) / 20);
                float off = Mathf.Abs(x - GorgeX(z));
                float inGorge = 1 - Mathf.Clamp01((off - 5.5f) / 5.5f);
                float floor = -7 + (Mathf.PerlinNoise(x * .2f, z * .2f) - .5f) * 1.2f;
                h -= Mathf.Max(0, h - floor) * inGorge * deep;
            }
            return h;
        }

        // Random heights on a coarse triangle lattice: big flat facets for the rock.
        static float Facets(float x, float z, float size)
        {
            float u = x / size + 100, v = z / size + 100;
            int i = Mathf.FloorToInt(u), j = Mathf.FloorToInt(v);
            u -= i;
            v -= j;
            float a = Knot(i, j), b = Knot(i + 1, j), c = Knot(i + 1, j + 1), d = Knot(i, j + 1);
            return u >= v ? a + (b - a) * u + (c - b) * v : a + (c - d) * u + (d - a) * v;
        }

        static float Knot(int i, int j)
        {
            unchecked
            {
                uint h = (uint)(i * 374761393 + j * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffff) / 65536f;
            }
        }

        /// <summary>Is there room for something of this radius: off the road, ice, gorge, places and cliffs.</summary>
        public static bool Free(float x, float z, float radius)
        {
            if (Mathf.Abs(x) > Half - radius || Mathf.Abs(z) > Half - radius) return false;
            if (WallDepth(x, z) > 1) return false;
            if (RoadDistance(x, z) < RoadWidth * .5f + 1.8f + radius) return false;
            if (Within(x, z, LakeCentre.x, LakeCentre.z, LakeRadius + 1.5f + radius)) return false;
            if (z > GorgeSouth - radius && z < GorgeNorth + radius && Mathf.Abs(x - GorgeX(z)) < 12.5f + radius)
                return false;
            var p = Places;
            if (Within(x, z, -133, -100, 21 + radius)) return false; // camp
            if (Within(x, z, p[1].Position.x, p[1].Position.z, 12 + radius)) return false;
            if (Within(x, z, p[2].Position.x, p[2].Position.z, 15 + radius)) return false;
            if (Within(x, z, p[3].Position.x, p[3].Position.z, 18 + radius)) return false;
            if (Within(x, z, 175, 28, 31 + radius)) return false; // pass shelf
            var ramp = Ramp;
            if (Within(x, z, ramp.Position.x, ramp.Position.z, 11 + radius)) return false;

            float reach = Mathf.Max(1.5f, radius), here = Terrain(x, z);
            return Mathf.Abs(Terrain(x + reach, z) - here) < reach * .65f &&
                   Mathf.Abs(Terrain(x - reach, z) - here) < reach * .65f &&
                   Mathf.Abs(Terrain(x, z + reach) - here) < reach * .65f &&
                   Mathf.Abs(Terrain(x, z - reach) - here) < reach * .65f;
        }

        static bool Within(float x, float z, float cx, float cz, float radius) =>
            (x - cx) * (x - cx) + (z - cz) * (z - cz) < radius * radius;

        /// <summary>The snow kicker beside the road on the way down: its middle, on the ground, and its heading.</summary>
        internal static Place Ramp
        {
            get
            {
                var on = At(Nearest(80, -135), "Ramp");
                var spot = on.Position + Quaternion.Euler(0, on.Facing, 0) * new Vector3(6.6f, 0, 0);
                return new Place(on.Name, spot, on.Facing);
            }
        }
    }
}
