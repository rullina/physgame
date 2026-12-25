using UnityEngine;

namespace Meadow.Winter
{
    /// <summary>
    /// Turns WinterLayout into meshes: snow and rock in chunks, the ploughed road, the lake ice, the bridge,
    /// the pass lookout, the snow kicker and the ring of mountains behind the valley walls.
    /// </summary>
    public static class WinterTerrain
    {
        const int ChunkCells = 20, OuterCells = 6;
        static PhysicsMaterial slippery;

        public static void Build(Transform parent, Material ground, Material ice)
        {
            Snow(Child("Snow and rock", parent), ground);
            var road = WinterLayout.Road;
            BridgeSpan(road, out int from, out int to);
            Ribbon(Child("Road", parent), ground, road, from, to);
            Lake(parent, ice);
            Bridge(Child("Bridge", parent), ground, road[from], road[to]);
            Lookout(Child("Lookout", parent), ground);
            Kicker(Child("Snow kicker", parent), ground);
            Mountains(Child("Mountains", parent), ground);
        }

        static Transform Child(string name, Transform parent)
        {
            var item = new GameObject(name);
            item.transform.SetParent(parent, false);
            return item.transform;
        }

        static GameObject Show(string name, Transform parent, MeshSink sink, Material material, bool solid)
        {
            var item = Child(name, parent).gameObject;
            var mesh = sink.Build(name);
            item.AddComponent<MeshFilter>().sharedMesh = mesh;
            item.AddComponent<MeshRenderer>().sharedMaterial = material;
            if (solid) item.AddComponent<MeshCollider>().sharedMesh = mesh;
            return item;
        }

        static void Block(Transform parent, Vector3 centre, Vector3 size, Quaternion turn)
        {
            var item = Child("Collider", parent);
            item.position = centre;
            item.rotation = turn;
            item.gameObject.AddComponent<BoxCollider>().size = size;
        }

        // A steady number in [0, 1) for a face, for tint variation.
        static float Hash(int a, int b)
        {
            unchecked
            {
                uint h = (uint)(a * 374761393 + b * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffff) / 65536f;
            }
        }

        static Color Shade(int rgb, float hash, float spread) => MeshSink.Hex(rgb, 1 + (hash - .5f) * spread);

        // ---- Ground ----

        static void Snow(Transform parent, Material material)
        {
            var lines = WinterLayout.Lines;
            int cells = lines.Length - 1;
            for (int z0 = 0; z0 < cells; z0 = Next(z0, cells))
                for (int x0 = 0; x0 < cells; x0 = Next(x0, cells))
                {
                    var sink = new MeshSink();
                    for (int j = z0; j < Next(z0, cells); j++)
                        for (int i = x0; i < Next(x0, cells); i++)
                        {
                            Vector3 a = Corner(lines, i, j), b = Corner(lines, i + 1, j),
                                c = Corner(lines, i + 1, j + 1), d = Corner(lines, i, j + 1);
                            if (WinterLayout.Split(i, j))
                            {
                                Face(sink, a, b, d, i * 2, j);
                                Face(sink, b, c, d, i * 2 + 1, j);
                            }
                            else
                            {
                                Face(sink, a, b, c, i * 2, j);
                                Face(sink, a, c, d, i * 2 + 1, j);
                            }
                        }
                    Show("Ground " + x0 + " " + z0, parent, sink, material, true);
                }
        }

        static int Next(int at, int cells) =>
            at == 0 ? OuterCells : at >= cells - OuterCells ? cells : Mathf.Min(at + ChunkCells, cells - OuterCells);

        static Vector3 Corner(float[] lines, int i, int j) =>
            new Vector3(lines[i], WinterLayout.Vertex(i, j), lines[j]);

        static void Face(MeshSink sink, Vector3 a, Vector3 b, Vector3 c, int u, int v)
        {
            var m = (a + b + c) / 3;
            float up = Mathf.Abs(Vector3.Cross(b - a, c - a).normalized.y), hash = Hash(u, v);
            float wall = WinterLayout.WallDepth(m.x, m.z);
            float patch = Mathf.PerlinNoise(m.x * .06f + 17.1f, m.z * .06f + 3.9f);
            // Rock shows where snow cannot lie, and in bare patches on the valley walls.
            float bare = (1 - up) + (wall > 0 ? (patch - .55f) * .5f : 0);
            bool gorge = m.y < -5.4f && m.z > WinterLayout.GorgeSouth && m.z < WinterLayout.GorgeNorth &&
                         Mathf.Abs(m.x - WinterLayout.GorgeX(m.z)) < 8;
            sink.Strength = .12f;
            Color colour;
            if (gorge && up > .85f)
                colour = Shade(hash < .5f ? 0x6CC3DD : 0x8AD3E4, Hash(v, u), .1f); // the frozen stream
            else if (bare > .27f)
            {
                // Warm banded rock.
                float band = m.y * .11f + Mathf.PerlinNoise(m.x * .045f, m.z * .045f) * 5;
                int layer = ((Mathf.FloorToInt(band) % 4) + 4) % 4;
                int rock = layer == 0 ? 0xA5694B : layer == 1 ? 0x8A5A4C : layer == 2 ? 0xBA8058 : 0x936455;
                colour = Shade(rock, hash, .2f);
                sink.Strength = .4f;
            }
            else
            {
                // Snow: broad drifts of cream, blue and a touch of rose.
                float warm = WinterLayout.Smooth((Mathf.PerlinNoise(m.x * .016f + 40, m.z * .016f + 8) - .36f) / .28f);
                float rose = WinterLayout.Smooth((Mathf.PerlinNoise(m.x * .024f + 2, m.z * .024f + 61) - .55f) / .2f);
                colour = Color.Lerp(MeshSink.Hex(0xCBD9F3), MeshSink.Hex(0xEDE5DF), warm);
                colour = Color.Lerp(colour, MeshSink.Hex(0xEFE0EA), rose * .55f);
                if (bare > .16f && wall > -6) colour = Color.Lerp(colour, MeshSink.Hex(0xB59B94), .45f); // dusted rock
                float shade = 1 + (hash - .5f) * .045f;
                colour = new Color(colour.r * shade, colour.g * shade, colour.b * shade, .55f);
            }
            sink.Tri(a, b, c, colour, Vector3.up);
        }

        // ---- Road ----

        static void BridgeSpan(Vector3[] road, out int from, out int to)
        {
            from = int.MaxValue;
            to = 0;
            for (int i = 0; i < road.Length; i++)
                if (Mathf.Abs(road[i].x - WinterLayout.BridgeX) <= WinterLayout.DeckHalf &&
                    Mathf.Abs(road[i].z - 146) < 12)
                {
                    from = Mathf.Min(from, i);
                    to = Mathf.Max(to, i);
                }
        }

        static readonly float[] Across = { -4.9f, -3.5f, -1.5f, -.8f, .8f, 1.5f, 3.5f, 4.9f };
        static readonly int[] Surface = { 0xE6ECF8, 0xBCC8E2, 0x707A9C, 0xB0BCD8, 0x707A9C, 0xBCC8E2, 0xE6ECF8 };

        static void Ribbon(Transform parent, Material material, Vector3[] road, int from, int to)
        {
            const int piece = 48;
            for (int start = 0; start < road.Length; start += piece)
            {
                var sink = new MeshSink { Strength = .14f };
                for (int i = start; i < Mathf.Min(start + piece, road.Length); i++)
                {
                    if (i >= from && i < to) continue; // the bridge deck
                    int j = (i + 1) % road.Length;
                    Vector3 here = road[i], next = road[j], side = Side(road, i), ahead = Side(road, j);
                    for (int k = 0; k < Surface.Length; k++)
                    {
                        float low = k == 0 ? -.24f : 0, high = k == Surface.Length - 1 ? -.24f : 0;
                        sink.Quad(here + side * Across[k] + Vector3.up * low,
                            here + side * Across[k + 1] + Vector3.up * high,
                            next + ahead * Across[k + 1] + Vector3.up * high,
                            next + ahead * Across[k] + Vector3.up * low,
                            Shade(Surface[k], Hash(i, k), k == 2 || k == 4 ? .14f : .04f), Vector3.up);
                    }
                }
                if (sink.VertexCount > 0) Show("Road " + start / piece, parent, sink, material, true);
            }
        }

        static Vector3 Side(Vector3[] road, int i)
        {
            var along = road[(i + 1) % road.Length] - road[(i + road.Length - 1) % road.Length];
            return new Vector3(along.z, 0, -along.x).normalized;
        }

        // ---- Lake ----

        static void Lake(Transform parent, Material material)
        {
            const float cellWide = 6, cellDeep = 5.2f;
            float radius = WinterLayout.LakeRadius;
            var centre = WinterLayout.LakeCentre + Vector3.up * .04f;
            var sink = new MeshSink { Strength = .08f };
            int cols = Mathf.CeilToInt(radius / cellWide) + 1, rows = Mathf.CeilToInt(radius / cellDeep) + 1;

            Vector3 Point(int i, int j)
            {
                var p = new Vector3(i * cellWide + ((j & 1) == 0 ? 0 : cellWide * .5f) + (Hash(i, j) - .5f) * 2.8f, 0,
                    j * cellDeep + (Hash(j, i + 900) - .5f) * 2.4f);
                if (p.magnitude > radius) p = p.normalized * radius;
                return centre + p;
            }

            void Pane(Vector3 a, Vector3 b, Vector3 c, int u, int v)
            {
                var sum = a + b + c;
                var from = sum / 3 - centre;
                from.y = 0;
                sink.Tri(a, b, c, Ice(from.magnitude / radius, sum, Hash(u, v)), Vector3.up);
            }

            for (int j = -rows; j < rows; j++)
                for (int i = -cols - 1; i < cols; i++)
                {
                    int shift = j & 1;
                    Vector3 a = Point(i, j), b = Point(i + 1, j), c = Point(i + shift, j + 1),
                        d = Point(i + shift + 1, j + 1);
                    if (shift == 0) { Pane(a, b, c, i * 2, j); Pane(b, d, c, i * 2 + 1, j); }
                    else { Pane(a, d, c, i * 2, j); Pane(a, b, d, i * 2 + 1, j); }
                }

            // Long white cracks.
            var random = new System.Random(5);
            for (int crack = 0; crack < 7; crack++)
            {
                float turn = crack * Mathf.PI * 2 / 7 + (float)random.NextDouble();
                var at = centre + new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn)) * (6 + 14 * (float)random.NextDouble());
                for (int step = 0; step < 5; step++)
                {
                    float bend = turn + ((float)random.NextDouble() - .5f) * 1.6f;
                    var to = at + new Vector3(Mathf.Cos(bend), 0, Mathf.Sin(bend)) * 3.2f;
                    if ((to - centre).magnitude > WinterLayout.LakeRadius - 4) break;
                    var wide = Vector3.Cross(Vector3.up, to - at).normalized * (.14f - step * .022f);
                    sink.Tri(at + wide + Vector3.up * .012f, at - wide + Vector3.up * .012f, to + Vector3.up * .012f,
                        MeshSink.Hex(0xE4F8FF), Vector3.up);
                    at = to;
                }
            }

            var item = Show("Lake ice", parent, sink, material, true);
            if (slippery == null)
                slippery = new PhysicsMaterial
                {
                    name = "Winter ice", dynamicFriction = .04f, staticFriction = .04f,
                    frictionCombine = PhysicsMaterialCombine.Minimum
                };
            item.GetComponent<MeshCollider>().sharedMaterial = slippery;
        }

        static Color Ice(float out01, Vector3 sum, float hash)
        {
            var m = sum / 3;
            float deep = Mathf.PerlinNoise(m.x * .05f + 9, m.z * .05f + 4);
            var colour = Color.Lerp(MeshSink.Hex(0x2F97C6), MeshSink.Hex(0x80D3DC),
                WinterLayout.Smooth((deep - .3f) / .4f));
            if (out01 > .86f) colour = Color.Lerp(colour, MeshSink.Hex(0xD5ECF8), .65f); // frosted edge
            else if (Mathf.PerlinNoise(m.x * .09f + 33, m.z * .09f + 12) > .7f)
                colour = Color.Lerp(colour, MeshSink.Hex(0xE8F2FC), .7f); // drifted snow
            float shade = 1 + (hash - .5f) * .09f;
            return new Color(colour.r * shade, colour.g * shade, colour.b * shade, .55f);
        }

        // ---- Bridge ----

        static void Bridge(Transform parent, Material material, Vector3 start, Vector3 end)
        {
            var along = end - start;
            float length = along.magnitude;
            var turn = Quaternion.LookRotation(along / length, Vector3.up);
            var middle = (start + end) * .5f;
            var sink = new MeshSink { Channel = MeshSink.Wood, Strength = .55f };
            Vector3 At(float x, float y, float z) => middle + turn * new Vector3(x, y, z);
            void Beam(Vector3 a, Vector3 b, float thick, Color colour) =>
                sink.Box((a + b) * .5f, new Vector3(thick, thick, (b - a).magnitude), colour,
                    Quaternion.LookRotation((b - a).normalized, Vector3.right));

            int planks = Mathf.CeilToInt(length / .9f);
            float step = length / planks;
            for (int i = 0; i < planks; i++)
            {
                float z = -length / 2 + (i + .5f) * step, hash = Hash(i, 7);
                int wood = hash < .33f ? 0xB56E34 : hash < .66f ? 0x9C5A2C : 0xC6833F;
                sink.Box(At(0, -.11f, z), new Vector3(8.4f + Hash(i, 3) * .3f, .22f, step - .05f),
                    MeshSink.Hex(wood), turn);
                foreach (int side in new[] { -1, 1 }) // wheel tracks
                    sink.Box(At(side * 1.15f, .004f, z), new Vector3(.66f, .012f, step - .05f),
                        Shade(0x6F4838, Hash(i, side + 9), .2f), turn);
            }

            var beam = MeshSink.Hex(0x70401F);
            foreach (int side in new[] { -1, 1 })
            {
                sink.Box(At(side * 3.2f, -.52f, 0), new Vector3(.45f, .6f, length), beam, turn);
                for (float z = -length / 2 + .3f; z <= length / 2; z += (length - .6f) / 9)
                {
                    sink.Box(At(side * 4.02f, .52f, z), new Vector3(.24f, 1.1f, .24f), MeshSink.Hex(0xC53F2E), turn);
                    sink.Box(At(side * 4.02f, 1.13f, z), new Vector3(.34f, .12f, .34f), MeshSink.Hex(0xEEF2FB), turn);
                }
                foreach (float height in new[] { .48f, .88f })
                    sink.Box(At(side * 4.02f, height, 0), new Vector3(.14f, .18f, length), MeshSink.Hex(0xA8622E), turn);
                Block(parent, At(side * 4.02f, .55f, 0), new Vector3(.24f, 1.1f, length), turn);
            }

            // Two braced trestles down to the gorge floor.
            foreach (float z in new[] { -4.2f, 4.2f })
            {
                var foot = new Vector3[2];
                var head = new Vector3[2];
                for (int k = 0; k < 2; k++)
                {
                    int side = k * 2 - 1;
                    head[k] = At(side * 3.2f, -.8f, z);
                    foot[k] = At(side * 4.6f, 0, z * 1.08f);
                    foot[k].y = WinterLayout.Terrain(foot[k].x, foot[k].z) - .4f;
                    Beam(foot[k], head[k], .5f, beam);
                    Block(parent, (foot[k] + head[k]) * .5f, new Vector3(.5f, .5f, (head[k] - foot[k]).magnitude),
                        Quaternion.LookRotation((head[k] - foot[k]).normalized, Vector3.right));
                }
                sink.Box(At(0, -.95f, z), new Vector3(7.4f, .4f, .5f), beam, turn);
                Beam(foot[0], head[1], .24f, MeshSink.Hex(0x8B5229));
                Beam(foot[1], head[0], .24f, MeshSink.Hex(0x8B5229));
            }

            // A gate with bunting at each end.
            int[] flags = { 0xD8402F, 0xF2B233, 0x2A9D8F, 0xEF7B2D, 0x3F6FC4 };
            foreach (int end2 in new[] { -1, 1 })
            {
                float z = end2 * (length / 2 - .2f);
                foreach (int side in new[] { -1, 1 })
                {
                    sink.Box(At(side * 4.35f, 2.3f, z), new Vector3(.32f, 4.8f, .32f), beam, turn);
                    Block(parent, At(side * 4.35f, 2.3f, z), new Vector3(.32f, 4.8f, .32f), turn);
                }
                Vector3 Hang(float t) => At(-4.35f + 8.7f * t, 4.6f - 2.2f * t * (1 - t), z);
                for (int i = 0; i < 12; i++)
                {
                    Beam(Hang(i / 12f), Hang((i + 1) / 12f), .05f, MeshSink.Hex(0x4A3428));
                    Vector3 a = Hang((i + .15f) / 12), b = Hang((i + .85f) / 12);
                    sink.Tri(a, b, (a + b) * .5f - Vector3.up * .62f, MeshSink.Hex(flags[(i + end2 + 1) % 5]),
                        turn * Vector3.forward * end2);
                }
            }
            Show("Bridge timber", parent, sink, material, false);
            Block(parent, At(0, -.25f, 0), new Vector3(8.4f, .5f, length), turn);
        }

        // ---- Lookout ----

        static void Lookout(Transform parent, Material material)
        {
            var pass = WinterLayout.Places[4];
            var turn = Quaternion.Euler(0, pass.Facing, 0);
            var sink = new MeshSink { Channel = MeshSink.Wood, Strength = .55f };
            var middle = pass.Position + turn * new Vector3(13, 0, -1);
            middle.y = WinterLayout.Terrain(middle.x, middle.z);
            Vector3 At(float x, float y, float z) => middle + turn * new Vector3(x, y, z);

            // Rail along the drop, with short returns at both ends.
            void Rail(Vector3 a, Vector3 b, int posts)
            {
                var facing = Quaternion.LookRotation((b - a).normalized, Vector3.up);
                float length = (b - a).magnitude;
                for (int i = 0; i <= posts; i++)
                {
                    var p = Vector3.Lerp(a, b, i / (float)posts);
                    sink.Box(p + Vector3.up * .55f, new Vector3(.22f, 1.2f, .22f), MeshSink.Hex(0x8A4C27), facing);
                    sink.Box(p + Vector3.up * 1.2f, new Vector3(.32f, .12f, .32f), MeshSink.Hex(0xEEF2FB), facing);
                }
                foreach (float height in new[] { .55f, .98f })
                    sink.Box((a + b) * .5f + Vector3.up * height, new Vector3(.12f, .18f, length),
                        MeshSink.Hex(0xB56E34), facing);
                Block(parent, (a + b) * .5f + Vector3.up * .55f, new Vector3(.22f, 1.1f, length), facing);
            }
            Rail(At(2.5f, 0, -7), At(2.5f, 0, 7), 6);
            Rail(At(0, 0, -7), At(2.5f, 0, -7), 1);
            Rail(At(0, 0, 7), At(2.5f, 0, 7), 1);

            // A yellow bench facing the view.
            sink.Box(At(.6f, .5f, -2.5f), new Vector3(.6f, .12f, 2.4f), MeshSink.Hex(0xEBAA2F), turn);
            sink.Box(At(.25f, .95f, -2.5f), new Vector3(.12f, .42f, 2.4f), MeshSink.Hex(0xEBAA2F), turn);
            foreach (float z in new[] { -3.5f, -1.5f })
                sink.Box(At(.45f, .25f, z), new Vector3(.5f, .5f, .16f), MeshSink.Hex(0x6A3D22), turn);
            Block(parent, At(.5f, .45f, -2.5f), new Vector3(.8f, .9f, 2.4f), turn);

            // A flag that can be seen from the valley.
            sink.Box(At(1.6f, 3.2f, 4.5f), new Vector3(.18f, 6.4f, .18f), MeshSink.Hex(0x6A3D22), turn);
            sink.Tri(At(1.6f, 6.35f, 4.6f), At(1.6f, 4.9f, 4.6f), At(1.6f, 5.6f, 7.1f), MeshSink.Hex(0xDB3A2C),
                turn * Vector3.right);
            Block(parent, At(1.6f, 3.2f, 4.5f), new Vector3(.18f, 6.4f, .18f), turn);
            Show("Lookout timber", parent, sink, material, false);
        }

        // ---- Snow kicker ----

        static void Kicker(Transform parent, Material material)
        {
            var ramp = WinterLayout.Ramp;
            var turn = Quaternion.Euler(0, ramp.Facing, 0);
            var sink = new MeshSink { Strength = .15f };
            Vector3 At(float x, float z, float y)
            {
                var p = ramp.Position + turn * new Vector3(x, 0, z);
                p.y = WinterLayout.Terrain(p.x, p.z) + y;
                return p;
            }
            const float w = 2, back = -4.5f, lip = 3.5f, rise = 1.6f;
            Vector3 a = At(-w, back, -.05f), b = At(w, back, -.05f), c = At(w, lip, rise), d = At(-w, lip, rise);
            Vector3 e = At(-w, back, -.8f), f = At(w, back, -.8f), g = At(w, lip, -.8f), h = At(-w, lip, -.8f);
            // Packed blue ice with two orange stripes, so it reads as a jump from the road.
            const int bands = 5;
            for (int i = 0; i < bands; i++)
            {
                float t = i / (float)bands, u = (i + 1) / (float)bands;
                int paint = i == 2 || i == 4 ? 0xF28A34 : 0xC3DCF8;
                sink.Quad(Vector3.Lerp(a, d, t), Vector3.Lerp(b, c, t), Vector3.Lerp(b, c, u), Vector3.Lerp(a, d, u),
                    MeshSink.Hex(paint), Vector3.up);
            }
            var sides = MeshSink.Hex(0xA9CCF2);
            sink.Quad(a, d, h, e, sides, turn * Vector3.left);
            sink.Quad(b, c, g, f, sides, turn * Vector3.right);
            sink.Quad(d, c, g, h, MeshSink.Hex(0x86B4E8), turn * Vector3.forward);
            Show("Kicker", parent, sink, material, true);

            // Orange marker flags at the lip.
            var trim = new MeshSink { Channel = MeshSink.Wood, Strength = .4f };
            foreach (int side in new[] { -1, 1 })
            {
                var foot = At(side * (w + .25f), lip, 0);
                trim.Box(foot + Vector3.up * 1.4f, new Vector3(.1f, 2.8f, .1f), MeshSink.Hex(0x6A3D22), turn);
                var top = foot + Vector3.up * 2.8f;
                trim.Tri(top, top - Vector3.up * .6f, top - Vector3.up * .3f + turn * new Vector3(0, 0, .9f),
                    MeshSink.Hex(0xF27A24), turn * Vector3.right);
            }
            Show("Kicker flags", parent, trim, material, false);
        }

        // ---- Mountains ----

        static void Mountains(Transform parent, Material material)
        {
            const int sides = 180;
            // Distance from the middle, and how much of the crest height each ring reaches.
            float[] radius = { 300, 328, 352, 374, 396, 418, 440, 462, 488, 525, 580 };
            float[] rise = { -.2f, .08f, .24f, .4f, .55f, .73f, .9f, 1, .78f, .5f, 0 };

            var random = new System.Random(41);
            var peaks = new Vector3[22]; // angle, extra height, half width
            for (int i = 0; i < peaks.Length; i++)
                peaks[i] = new Vector3((i + (float)random.NextDouble() * .8f) * Mathf.PI * 2 / peaks.Length,
                    35 + 105 * (float)random.NextDouble(), .13f + .19f * (float)random.NextDouble());

            var crest = new float[sides];
            for (int k = 0; k < sides; k++)
            {
                float turn = k * Mathf.PI * 2 / sides, tall = 0;
                foreach (var peak in peaks)
                {
                    float off = Mathf.Abs(Mathf.DeltaAngle(turn * Mathf.Rad2Deg, peak.x * Mathf.Rad2Deg)) *
                                Mathf.Deg2Rad;
                    tall = Mathf.Max(tall, peak.y * Mathf.Pow(Mathf.Clamp01(1 - off / peak.z), 1.15f));
                }
                crest[k] = 100 + tall;
            }

            var points = new Vector3[radius.Length, sides];
            for (int ring = 0; ring < radius.Length; ring++)
                for (int k = 0; k < sides; k++)
                {
                    float turn = (k + (ring % 2) * .5f + (Hash(k, ring) - .5f) * .55f) * Mathf.PI * 2 / sides;
                    float cos = Mathf.Cos(turn), sin = Mathf.Sin(turn);
                    // A rounded square, to follow the edge of the terrain.
                    float square = 1 / Mathf.Pow(Mathf.Pow(Mathf.Abs(cos), 6) + Mathf.Pow(Mathf.Abs(sin), 6), 1f / 6);
                    float r = (radius[ring] * .92f + (Hash(ring, k + 500) - .5f) * 20) * square;
                    // Spurs and gullies running down from the crest.
                    float spur = Mathf.PerlinNoise(turn * 17 + 3, ring * .37f + 1) - .5f;
                    float y = crest[k] * rise[ring];
                    if (ring > 0 && ring < radius.Length - 1)
                        y += y * spur * .55f + (Hash(k + 900, ring) - .5f) * 15;
                    points[ring, k] = new Vector3(cos * r, y, sin * r);
                }

            const int slices = 6;
            for (int slice = 0; slice < slices; slice++)
            {
                var sink = new MeshSink { Strength = .15f };
                for (int k = slice * sides / slices; k < (slice + 1) * sides / slices; k++)
                    for (int ring = 0; ring < radius.Length - 1; ring++)
                    {
                        Vector3 a = points[ring, k], b = points[ring, (k + 1) % sides];
                        Vector3 c = points[ring + 1, (k + 1) % sides], d = points[ring + 1, k];
                        if (ring % 2 == 0)
                        {
                            Peak(sink, a, b, d, crest[k], k * 2, ring);
                            Peak(sink, b, c, d, crest[k], k * 2 + 1, ring);
                        }
                        else
                        {
                            Peak(sink, a, b, c, crest[k], k * 2, ring);
                            Peak(sink, a, c, d, crest[k], k * 2 + 1, ring);
                        }
                    }
                Show("Mountains " + slice, parent, sink, material, false);
            }
        }

        static void Peak(MeshSink sink, Vector3 a, Vector3 b, Vector3 c, float crest, int u, int v)
        {
            var m = (a + b + c) / 3;
            float up = Mathf.Abs(Vector3.Cross(b - a, c - a).normalized.y), hash = Hash(u + 77, v);
            float patch = Mathf.PerlinNoise(m.x * .019f + 50, m.z * .019f + 50);
            // Brown flanks under snow caps: steep faces shed their snow, and the summits keep it.
            float bare = (1 - up) * 1.6f + (patch - .42f) * 1.1f - Mathf.Max(0, m.y / crest - .74f) * 2.2f;
            Color colour;
            if (bare > .36f && m.y > 22)
            {
                int rock = patch < .45f ? 0x653733 : hash < .5f ? 0x8C4A2F : 0xA25F38;
                colour = Shade(rock, hash, .2f);
                sink.Strength = .3f;
            }
            else
            {
                colour = Shade(bare > .24f ? 0xD5CBD5 : 0xEDF0FA, hash, .07f);
                sink.Strength = .12f;
            }
            sink.Tri(a, b, c, colour, Vector3.up);
        }
    }
}
