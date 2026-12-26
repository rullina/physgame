using System.Collections.Generic;
using UnityEngine;

namespace Meadow.Winter
{
    /// <summary>
    /// Low-poly props of the winter map, built from code. Every kind (and variant) is one cached mesh shared by
    /// all its copies. Origin on the ground, +Z is the front, metres at scale 1.
    /// </summary>
    public static class WinterProps
    {
        public enum Kind { Pine, Larch, Rock, FencePost, Mailbox, Cabin, RadioMast, Woodpile, Snowman }

        const int Variants = 3;
        static readonly Mesh[] cache = new Mesh[9 * Variants];

        const int Snow = 0xF4F6FA, PineDark = 0x1F5E3C, PineLight = 0x2F7A45, Gold = 0xD99A1F, Rust = 0xC96F1C,
            Trunk = 0x7A4526, Stone = 0xA08468, Red = 0xC23A22, Teal = 0x178C8C, Cream = 0xF0D9A8, Timber = 0xB8742F,
            Iron = 0x4A4E57, Coal = 0x23242A, Ice = 0xCBE6F7;

        // Mast section heights and half widths, shared by its mesh and colliders.
        static readonly float[] MastLevels = { 0, 4.6f, 8.8f, 12.6f, 16, 19.2f, 22.2f, 25 };
        static float MastHalf(float y) => Mathf.Lerp(2.1f, .42f, y / 25);

        /// <summary>Footprint radius at scale 1, used to keep clear of the road.</summary>
        public static float Radius(Kind kind)
        {
            switch (kind)
            {
                case Kind.Pine: return 2.2f;
                case Kind.Larch: return 1.7f;
                case Kind.Rock: return 1.1f;
                case Kind.FencePost: return .15f;
                case Kind.Mailbox: return .55f;
                case Kind.Cabin: return 4.5f;
                case Kind.RadioMast: return 3.2f;
                case Kind.Woodpile: return 2.1f;
                default: return .75f;
            }
        }

        public static GameObject Spawn(Kind kind, int variant, Transform parent, Vector3 position, float yaw,
            float scale, Material material)
        {
            bool varies = kind == Kind.Pine || kind == Kind.Larch || kind == Kind.Rock;
            variant = varies ? Mathf.Clamp(variant, 0, Variants - 1) : 0;
            var mesh = MeshFor(kind, variant);
            var item = new GameObject(kind.ToString());
            if (parent) item.transform.SetParent(parent, false);
            item.transform.position = position;
            item.transform.rotation = Quaternion.Euler(0, yaw, 0);
            item.transform.localScale = new Vector3(scale, scale, scale);
            item.AddComponent<MeshFilter>().sharedMesh = mesh;
            item.AddComponent<MeshRenderer>().sharedMaterial = material;
            Colliders(kind, item, mesh);
            return item;
        }

        static Mesh MeshFor(Kind kind, int variant)
        {
            int slot = (int)kind * Variants + variant;
            if (cache[slot] != null) return cache[slot];
            var sink = new MeshSink();
            var random = new System.Random(101 + slot * 37);
            switch (kind)
            {
                case Kind.Pine: Pine(sink, random, variant); break;
                case Kind.Larch: Larch(sink, random, variant); break;
                case Kind.Rock: Rock(sink, random, variant); break;
                case Kind.FencePost: FencePost(sink); break;
                case Kind.Mailbox: Mailbox(sink); break;
                case Kind.Cabin: Cabin(sink, random); break;
                case Kind.RadioMast: RadioMast(sink); break;
                case Kind.Woodpile: Woodpile(sink, random); break;
                default: Snowman(sink); break;
            }
            return cache[slot] = sink.Build("Winter " + kind + " " + variant);
        }

        // ---------------------------------------------------------------- colliders

        static void Colliders(Kind kind, GameObject item, Mesh mesh)
        {
            switch (kind)
            {
                case Kind.Pine: Capsule(item, new Vector3(0, 1.8f, 0), .28f, 4.4f); break;
                case Kind.Larch: Capsule(item, new Vector3(0, 1.6f, 0), .23f, 4); break;
                case Kind.Rock:
                    var hull = item.AddComponent<MeshCollider>();
                    hull.sharedMesh = mesh;
                    hull.convex = true;
                    break;
                case Kind.FencePost: Capsule(item, new Vector3(0, .5f, 0), .08f, 1.3f); break;
                case Kind.Mailbox:
                    Capsule(item, new Vector3(0, .5f, 0), .08f, 1.1f);
                    Block(item, new Vector3(0, 1.22f, 0), new Vector3(.82f, .6f, .56f));
                    break;
                case Kind.Cabin:
                    Block(item, new Vector3(0, 1.3f, 0), new Vector3(6.7f, 3, 4.7f));
                    Block(item, new Vector3(0, .05f, 2.86f), new Vector3(2.4f, .3f, .86f));
                    Block(item, new Vector3(-2.1f, 4, -1.1f), new Vector3(.75f, 2, .75f));
                    // One tilted slab per roof slope, so the roof can be stood on and slid down.
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var run = new Vector3(0, -1.63f, side * 2.75f);
                        var slope = Child(item, "Roof", new Vector3(0, 3.44f, side * 1.375f) +
                            new Vector3(0, .855f, side * .5f) * .1f,
                            Quaternion.LookRotation(run.normalized * side, Vector3.up));
                        Block(slope, Vector3.zero, new Vector3(7.35f, .36f, run.magnitude));
                    }
                    break;
                case Kind.RadioMast:
                    for (int i = 0; i < 4; i++)
                    {
                        Vector3 foot = Corner(i, MastHalf(0), 0), top = Corner(i, MastHalf(25), 25);
                        var leg = Child(item, "Leg", (foot + top) * .5f,
                            Quaternion.FromToRotation(Vector3.up, (top - foot).normalized));
                        Capsule(leg, Vector3.zero, .16f, Vector3.Distance(foot, top));
                    }
                    Block(item, new Vector3(0, .8f, -.3f), new Vector3(1.7f, 1.7f, 1.3f));
                    Block(item, new Vector3(0, 19.2f, 0), new Vector3(2.4f, .14f, 2.4f));
                    break;
                case Kind.Woodpile:
                    Block(item, new Vector3(-.3f, .65f, 0), new Vector3(2.5f, 1.4f, 1));
                    Block(item, new Vector3(1.55f, .25f, .25f), new Vector3(.6f, .5f, .6f));
                    break;
                case Kind.Snowman: Capsule(item, new Vector3(0, .85f, 0), .46f, 1.75f); break;
            }
        }

        static void Capsule(GameObject item, Vector3 centre, float radius, float height)
        {
            var capsule = item.AddComponent<CapsuleCollider>();
            capsule.center = centre;
            capsule.radius = radius;
            capsule.height = height;
        }

        static void Block(GameObject item, Vector3 centre, Vector3 size)
        {
            var box = item.AddComponent<BoxCollider>();
            box.center = centre;
            box.size = size;
        }

        static GameObject Child(GameObject parent, string name, Vector3 position, Quaternion rotation)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent.transform, false);
            child.transform.localPosition = position;
            child.transform.localRotation = rotation;
            return child;
        }

        // ---------------------------------------------------------------- trees

        static void Pine(MeshSink sink, System.Random random, int variant)
        {
            // Rim height, rim radius, apex height, rim points.
            float[,] tiers =
            {
                { 1.05f, 2.15f, 2.95f, 8 }, { 1.95f, 1.88f, 3.85f, 8 }, { 2.85f, 1.60f, 4.70f, 7 },
                { 3.75f, 1.32f, 5.45f, 6 }, { 4.62f, 1.04f, 6.20f, 6 }, { 5.45f, .88f, 7.05f, 5 }
            };
            int low = variant == 1 ? PineDark : PineLight, high = variant == 0 ? PineDark : PineLight;
            if (variant == 1) high = PineDark;
            if (variant == 2) low = PineDark;
            float width = variant == 1 ? .9f : variant == 2 ? 1.04f : 1;
            Tree(sink, random, tiers, width, low, high, .24f, 2.7f, 36);
        }

        static void Larch(MeshSink sink, System.Random random, int variant)
        {
            float[,] tiers =
            {
                { 1.00f, 1.65f, 2.40f, 7 }, { 1.65f, 1.50f, 3.05f, 7 }, { 2.30f, 1.31f, 3.65f, 6 },
                { 2.95f, 1.12f, 4.25f, 6 }, { 3.60f, .93f, 4.85f, 6 }, { 4.22f, .75f, 5.40f, 5 },
                { 4.80f, .68f, 6.05f, 5 }
            };
            int low = variant == 1 ? Rust : Gold, high = variant == 0 ? Gold : Rust;
            if (variant == 2) { low = Rust; high = Gold; }
            Tree(sink, random, tiers, variant == 2 ? .92f : 1, low, high, .2f, 2.3f, 16);
        }

        /// <summary>Stacked ragged cones with shards of snow lying on them and a white tip.</summary>
        static void Tree(MeshSink sink, System.Random random, float[,] tiers, float width, int low, int high,
            float trunk, float trunkHeight, int shards)
        {
            Use(sink, MeshSink.Wood, .5f);
            Tube(sink, new Vector3(0, -.45f, 0), trunk * 1.15f, new Vector3(0, trunkHeight, 0), trunk * .55f,
                MeshSink.Hex(Trunk), 5);
            int count = tiers.GetLength(0), laid = 0;
            float yaw = Range(random, 0, 6.28f);
            for (int t = 0; t < count; t++)
            {
                float rimY = tiers[t, 0], radius = tiers[t, 1] * width, apexY = tiers[t, 2];
                int points = (int)tiers[t, 3], around = points * 2;
                var apex = new Vector3(Range(random, -.05f, .05f), apexY, Range(random, -.05f, .05f));
                var rim = new Vector3[around];
                yaw += 2.4f;
                for (int i = 0; i < around; i++)
                {
                    bool tip = i % 2 == 0;
                    float a = yaw + (i + Range(random, -.18f, .18f)) * Mathf.PI * 2 / around;
                    float r = radius * (tip ? Range(random, .9f, 1.1f) : Range(random, .64f, .74f));
                    float y = rimY + (tip ? Range(random, -.2f, -.04f) : Range(random, .12f, .24f));
                    rim[i] = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                }
                var green = MeshSink.Hex(t * 2 < count ? low : high, Range(random, .94f, 1.07f));
                var under = MeshSink.Hex(low, .62f);
                var hub = new Vector3(0, rimY + .42f, 0);
                Use(sink, MeshSink.Fibre, .35f);
                for (int i = 0; i < around; i++)
                {
                    Vector3 a = rim[i], b = rim[(i + 1) % around];
                    var out_ = a + b; out_.y = 0;
                    sink.Tri(apex, a, b, green, out_.normalized + Vector3.up * .8f);
                    sink.Tri(hub, a, b, under, Vector3.down);
                }

                var white = MeshSink.Hex(Snow);
                Use(sink, MeshSink.Fibre, .1f);
                if (t == count - 1)
                {
                    // Snow on the very top, with a ragged lower edge.
                    var top = apex + Vector3.up * .06f;
                    for (int i = 0; i < around; i++)
                    {
                        int j = (i + 1) % around;
                        var a = Vector3.Lerp(apex, rim[i], i % 2 == 0 ? .64f : .42f);
                        var b = Vector3.Lerp(apex, rim[j], j % 2 == 0 ? .64f : .42f);
                        var out_ = a + b; out_.y = 0;
                        out_ = out_.normalized;
                        sink.Tri(top, a + out_ * .045f, b + out_ * .045f, white, out_ + Vector3.up * .8f);
                    }
                    continue;
                }
                // Wedges of snow on the branch ends, each on a single face so it never cuts through a fold.
                int share = (shards - laid) / (count - 1 - t);
                for (int s = 0; s < share; s++, laid++)
                {
                    int i = (s * around / share + (int)Range(random, 0, 2)) % around;
                    Vector3 a = rim[i], b = rim[(i + 1) % around];
                    bool tipFirst = i % 2 == 0;
                    Vector3 point = tipFirst ? a : b, notch = tipFirst ? b : a;
                    var normal = Vector3.Cross(a - apex, b - apex).normalized;
                    if (normal.y < 0) normal = -normal;
                    var lift = normal * .035f;
                    float size = Range(random, .75f, 1.1f);
                    var p = Weigh(apex, point, notch, .01f, .97f, .02f) + lift;
                    var q = Weigh(apex, point, notch, .03f, .97f - .84f * size, .84f * size) + lift;
                    var r = Weigh(apex, point, notch, .42f * size, .97f - .46f * size, .05f * size) + lift;
                    sink.Tri(p, q, r, white, normal);
                }
            }
        }

        static Vector3 Weigh(Vector3 a, Vector3 b, Vector3 c, float u, float v, float w) =>
            (a * u + b * v + c * w) / (u + v + w);

        // ---------------------------------------------------------------- rocks

        static void Rock(MeshSink sink, System.Random random, int variant)
        {
            if (variant == 0) Boulder(sink, random, Vector3.zero, .88f, .95f, .75f, 7);
            else if (variant == 1) Boulder(sink, random, Vector3.zero, .72f, .72f, 1.3f, 7);
            else
            {
                Boulder(sink, random, new Vector3(-.18f, 0, 0), .95f, .62f, .72f, 7);
                Boulder(sink, random, new Vector3(.7f, 0, .28f), .42f, .4f, .48f, 4);
            }
        }

        /// <summary>A faceted stone sunk into the ground, with a thick cap of snow draped over it.</summary>
        static void Boulder(MeshSink sink, System.Random random, Vector3 at, float rx, float rz, float height, int n)
        {
            var foot = new Vector3[n];
            var belly = new Vector3[n];
            var shoulder = new Vector3[n];
            var lip = new Vector3[n];
            var crown = new Vector3[n];
            float yaw = Range(random, 0, 6.28f);
            var lean = new Vector3(Range(random, -.15f, .15f) * rx, 0, Range(random, -.15f, .15f) * rz);
            for (int i = 0; i < n; i++)
            {
                float a = yaw + (i + Range(random, -.25f, .25f)) * Mathf.PI * 2 / n;
                var d = new Vector3(Mathf.Cos(a) * rx, 0, Mathf.Sin(a) * rz);
                foot[i] = at + d * Range(random, .82f, .95f) + Vector3.up * -.35f;
                belly[i] = at + d * Range(random, .95f, 1.18f) + Vector3.up * height * Range(random, .22f, .42f);
                float high = Range(random, .68f, .88f);
                shoulder[i] = at + lean + d * Range(random, .6f, .76f) + Vector3.up * height * high;
                lip[i] = at + lean + (shoulder[i] - at - lean) * 1.09f;
                lip[i].y = shoulder[i].y - height * (i % 2 == 0 ? .16f : .03f);
                crown[i] = at + lean + d * .46f + Vector3.up * (height * high + .13f);
            }
            var peak = at + lean + Vector3.up * (height + .14f);
            var middle = at + Vector3.up * height * .3f;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Use(sink, MeshSink.Stone, .55f);
                var dark = MeshSink.Hex(Stone, Range(random, .84f, .98f));
                var light = MeshSink.Hex(Stone, Range(random, 1.04f, 1.22f));
                Face(sink, middle, dark, foot[i], foot[j], belly[j]);
                Face(sink, middle, dark, foot[i], belly[j], belly[i]);
                Face(sink, middle, light, belly[i], belly[j], shoulder[j]);
                Face(sink, middle, light, belly[i], shoulder[j], shoulder[i]);
                Use(sink, MeshSink.Fibre, .1f);
                var white = MeshSink.Hex(Snow);
                Face(sink, middle, white, lip[i], lip[j], crown[j]);
                Face(sink, middle, white, lip[i], crown[j], crown[i]);
                sink.Tri(crown[i], crown[j], peak, white, Vector3.up);
            }
        }

        // ---------------------------------------------------------------- small roadside things

        static void FencePost(MeshSink sink)
        {
            Use(sink, MeshSink.Wood, .5f);
            Tube(sink, new Vector3(0, -.35f, 0), .075f, new Vector3(0, 1.1f, 0), .062f, MeshSink.Hex(Trunk), 6);
            Tube(sink, new Vector3(0, .9f, 0), .08f, new Vector3(0, .97f, 0), .08f, MeshSink.Hex(Red), 6);
            Use(sink, MeshSink.Fibre, .1f);
            Tube(sink, new Vector3(0, 1.08f, 0), .085f, new Vector3(0, 1.13f, 0), .078f, MeshSink.Hex(Snow), 6);
            Tube(sink, new Vector3(0, 1.13f, 0), .078f, new Vector3(.01f, 1.2f, 0), 0, MeshSink.Hex(Snow), 6);
        }

        static void Mailbox(MeshSink sink)
        {
            Use(sink, MeshSink.Wood, .5f);
            Tube(sink, new Vector3(0, -.35f, 0), .085f, new Vector3(0, .98f, 0), .07f, MeshSink.Hex(Trunk), 7);
            sink.Box(new Vector3(0, .95f, 0), new Vector3(.5f, .06f, .34f), MeshSink.Hex(Trunk, .8f),
                Quaternion.identity);
            Use(sink, MeshSink.Metal, .3f);
            Bevel(sink, new Vector3(0, 1.2f, 0), new Vector3(.72f, .46f, .48f), .045f, MeshSink.Hex(Teal));
            // Front: flap with a slot and a brass knob.
            Bevel(sink, new Vector3(0, 1.19f, .245f), new Vector3(.56f, .3f, .03f), .012f, MeshSink.Hex(Teal, 1.25f));
            sink.Box(new Vector3(0, 1.27f, .262f), new Vector3(.32f, .035f, .01f), MeshSink.Hex(Coal),
                Quaternion.identity);
            sink.Box(new Vector3(0, 1.14f, .275f), new Vector3(.07f, .05f, .03f), MeshSink.Hex(Gold),
                Quaternion.identity);
            // The raised flag.
            sink.Box(new Vector3(.44f, 1.38f, -.05f), new Vector3(.025f, .42f, .035f), MeshSink.Hex(Iron),
                Quaternion.identity);
            sink.Box(new Vector3(.445f, 1.54f, .06f), new Vector3(.02f, .13f, .2f), MeshSink.Hex(Red),
                Quaternion.identity);
            Use(sink, MeshSink.Fibre, .1f);
            Bevel(sink, new Vector3(0, 1.485f, 0), new Vector3(.8f, .12f, .58f), .045f, MeshSink.Hex(Snow));
        }

        // ---------------------------------------------------------------- cabin

        static void Cabin(MeshSink sink, System.Random random)
        {
            const float w = 3.3f, d = 2.3f, floor = .25f, eaves = 2.75f, ridge = 4.11f;
            var white = MeshSink.Hex(Snow);
            var cream = MeshSink.Hex(Cream);
            var red = MeshSink.Hex(Red);
            var seam = MeshSink.Hex(Red, .68f);
            var beam = MeshSink.Hex(Trunk, .85f);

            // Stone footing, deep enough for a slope.
            Use(sink, MeshSink.Stone, .6f);
            Bevel(sink, new Vector3(0, -.33f, 0), new Vector3(w * 2 + .24f, 1.16f, d * 2 + .24f), .09f,
                MeshSink.Hex(Stone, .8f));
            for (int i = 0; i < 9; i++)
                Decal(sink, new Vector3(-3 + i * .75f, .08f, d + .125f), 0, Range(random, .5f, .66f), .24f,
                    MeshSink.Hex(Stone, Range(random, .8f, 1.1f)));

            // Board walls and gables.
            Use(sink, MeshSink.Wood, .45f);
            sink.Box(new Vector3(0, (floor + eaves) * .5f, 0), new Vector3(w * 2, eaves - floor, d * 2), red,
                Quaternion.identity);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * w;
                sink.Tri(new Vector3(x, eaves, -d), new Vector3(x, eaves, d), new Vector3(x, ridge, 0), red,
                    Vector3.right * side);
                for (float z = -1.75f; z <= 1.8f; z += .5f)
                {
                    float top = eaves + (ridge - eaves) * (1 - Mathf.Abs(z) / d) - .08f;
                    Decal(sink, new Vector3(x + side * .012f, (floor + top) * .5f, z), side * 90, .045f, top - floor, seam);
                }
                for (float bx = -2.85f; bx <= 2.9f; bx += .475f)
                    Decal(sink, new Vector3(bx, (floor + eaves) * .5f, side * (d + .012f)), 90 - side * 90, .045f,
                        eaves - floor, seam);
                // Cream corner boards, sill beam and the beam under the gable.
                for (int end = -1; end <= 1; end += 2)
                    sink.Box(new Vector3(end * w, (floor + eaves) * .5f, side * d), new Vector3(.18f, eaves - floor, .18f),
                        cream, Quaternion.identity);
                sink.Box(new Vector3(0, floor + .05f, side * d), new Vector3(w * 2 + .1f, .12f, .1f), beam,
                    Quaternion.identity);
                sink.Box(new Vector3(x, eaves, 0), new Vector3(.12f, .12f, d * 2), cream, Quaternion.identity);
                Window(sink, new Vector3(x + side * .02f, 3.3f, 0), side * 90, .6f, .5f, false);
            }

            // Roof: timber slabs under a thick layer of snow that hangs over every edge.
            for (int side = -1; side <= 1; side += 2)
            {
                Use(sink, MeshSink.Wood, .45f);
                Extrude(sink, -3.62f, 3.62f, beam, side, new Vector2(0, ridge + .14f), new Vector2(2.75f, 2.62f),
                    new Vector2(2.75f, 2.46f), new Vector2(0, ridge - .02f));
                Use(sink, MeshSink.Fibre, .1f);
                Extrude(sink, -3.74f, 3.74f, white, side, new Vector2(0, ridge + .43f), new Vector2(2.66f, 2.92f),
                    new Vector2(2.87f, 2.73f), new Vector2(2.83f, 2.6f), new Vector2(0, ridge + .14f));
                // Barge boards along the gable ends.
                Use(sink, MeshSink.Wood, .45f);
                for (int end = -1; end <= 1; end += 2)
                    Extrude(sink, end * 3.63f - .05f, end * 3.63f + .05f, cream, side, new Vector2(0, ridge + .14f),
                        new Vector2(2.77f, 2.6f), new Vector2(2.77f, 2.44f), new Vector2(0, ridge - .04f));
            }
            Use(sink, MeshSink.Fibre, .1f);
            Bevel(sink, new Vector3(0, ridge + .4f, 0), new Vector3(7.5f, .2f, .42f), .08f, white);
            // Icicles along the front eave.
            var ice = MeshSink.Hex(Ice, 1.05f);
            for (int i = 0; i < 14; i++)
            {
                float x = -3.45f + i * .53f + Range(random, -.12f, .12f);
                Tube(sink, new Vector3(x, 2.63f, 2.79f), .045f, new Vector3(x, 2.63f - Range(random, .12f, .42f), 2.79f),
                    0, ice, 3);
            }

            // Dormer over the door.
            const float face = 2.4f;
            Use(sink, MeshSink.Wood, .45f);
            sink.Box(new Vector3(0, 3.27f, face - .7f), new Vector3(1.24f, .96f, 1.4f), red, Quaternion.identity);
            sink.Tri(new Vector3(-.62f, 3.75f, face), new Vector3(.62f, 3.75f, face), new Vector3(0, 4.18f, face), red,
                Vector3.forward);
            for (int side = -1; side <= 1; side += 2)
            {
                var eave = new Vector3(side * .82f, 3.68f, 0);
                var top = new Vector3(0, 4.25f, 0);
                var up = new Vector3(side * .57f, .82f, 0);
                Use(sink, MeshSink.Fibre, .1f);
                Plate(sink, eave + up * .06f, top + up * .06f, .3f, face + .24f, .13f, white);
                Use(sink, MeshSink.Wood, .45f);
                Plate(sink, eave - up * .02f, top - up * .02f, .35f, face + .18f, .06f, beam);
                sink.Box(new Vector3(side * .62f, 3.4f, face), new Vector3(.1f, .72f, .1f), cream, Quaternion.identity);
            }
            Window(sink, new Vector3(0, 3.43f, face), 0, .6f, .52f, false);

            // Door with a lit pane, frame, handle and porch step.
            Use(sink, MeshSink.Wood, .4f);
            sink.Box(new Vector3(0, 1.27f, d + .04f), new Vector3(1.08f, 2.04f, .08f), MeshSink.Hex(Teal),
                Quaternion.identity);
            for (int side = -1; side <= 1; side += 2)
                sink.Box(new Vector3(side * .62f, 1.32f, d + .07f), new Vector3(.16f, 2.14f, .14f), cream,
                    Quaternion.identity);
            sink.Box(new Vector3(0, 2.38f, d + .08f), new Vector3(1.56f, .18f, .17f), cream, Quaternion.identity);
            for (int i = -1; i <= 1; i++)
                sink.Box(new Vector3(i * .27f, .8f, d + .085f), new Vector3(.035f, .95f, .02f), MeshSink.Hex(Teal, .65f),
                    Quaternion.identity);
            Window(sink, new Vector3(0, 1.75f, d + .08f), 0, .46f, .46f, false);
            Use(sink, MeshSink.Metal, .2f);
            sink.Box(new Vector3(.38f, 1.25f, d + .12f), new Vector3(.08f, .08f, .09f), MeshSink.Hex(Gold),
                Quaternion.identity);
            Use(sink, MeshSink.Wood, .55f);
            for (int i = 0; i < 3; i++)
                sink.Box(new Vector3(0, .08f, d + .3f + i * .29f), new Vector3(2.4f, .2f, .27f),
                    MeshSink.Hex(Timber, i == 1 ? .85f : 1), Quaternion.identity);
            // Lantern beside the door.
            Use(sink, MeshSink.Metal, .2f);
            sink.Box(new Vector3(.9f, 2.14f, d + .14f), new Vector3(.05f, .05f, .24f), MeshSink.Hex(Iron),
                Quaternion.identity);
            Tube(sink, new Vector3(.9f, 2.1f, d + .24f), .17f, new Vector3(.9f, 2.22f, d + .24f), 0, MeshSink.Hex(Iron), 6);
            Use(sink, MeshSink.Metal, 0);
            sink.Box(new Vector3(.9f, 1.96f, d + .24f), new Vector3(.16f, .24f, .16f), Glow(), Quaternion.identity);
            Use(sink, MeshSink.Metal, .2f);
            sink.Box(new Vector3(.9f, 1.82f, d + .24f), new Vector3(.2f, .04f, .2f), MeshSink.Hex(Iron),
                Quaternion.identity);

            // Windows: two beside the door, two at the back, one in each end wall.
            for (int side = -1; side <= 1; side += 2)
            {
                Window(sink, new Vector3(side * 2.05f, 1.55f, d + .02f), 0, 1.05f, .98f, true);
                Window(sink, new Vector3(side * 1.6f, 1.55f, -d - .02f), 180, 1.05f, .98f, false);
                Window(sink, new Vector3(side * (w + .02f), 1.55f, .1f), side * 90, 1.05f, .98f, false);
            }

            // Stone chimney with a band, pots and snow.
            var chimney = new Vector3(-2.1f, 0, -1.1f);
            Use(sink, MeshSink.Stone, .65f);
            Bevel(sink, chimney + Vector3.up * 3.85f, new Vector3(.66f, 2, .66f), .05f, MeshSink.Hex(Stone));
            Bevel(sink, chimney + Vector3.up * 4.88f, new Vector3(.82f, .16f, .82f), .04f, MeshSink.Hex(Stone, .7f));
            for (int i = 0; i < 7; i++)
                Decal(sink, chimney + new Vector3(Range(random, -.16f, .16f), 3.95f + i * .125f, .34f), 0,
                    Range(random, .18f, .3f), .1f, MeshSink.Hex(Stone, Range(random, .65f, 1.15f)));
            Use(sink, MeshSink.Fibre, .1f);
            Bevel(sink, chimney + Vector3.up * 5, new Vector3(.76f, .1f, .76f), .04f, white);
            Use(sink, MeshSink.Metal, .2f);
            sink.Cone(chimney + Vector3.up * 5.02f, .14f, chimney + Vector3.up * 5.24f, .11f, MeshSink.Hex(Rust, .75f), 6);
            sink.Cone(chimney + Vector3.up * 5.24f, .14f, chimney + Vector3.up * 5.28f, .14f, MeshSink.Hex(Coal), 6);

            // Drifts against the walls.
            Use(sink, MeshSink.Fibre, .1f);
            Mound(sink, new Vector3(-2.35f, 0, d + .22f), 1.15f, .42f, .22f, 8, white);
            Mound(sink, new Vector3(2.7f, 0, d + .18f), .95f, .4f, .27f, 8, white);
            Mound(sink, new Vector3(w + .12f, 0, -.9f), .5f, 1.4f, .3f, 8, white);
            Mound(sink, new Vector3(-w - .12f, 0, .6f), .46f, 1.6f, .26f, 8, white);
            Mound(sink, new Vector3(.4f, 0, -d - .1f), 2.3f, .55f, .34f, 8, white);
        }

        /// <summary>A warm lit window on a wall, facing yaw, with frame, glazing bars and a snowy sill.</summary>
        static void Window(MeshSink sink, Vector3 at, float yaw, float width, float height, bool shutters)
        {
            var turn = Quaternion.Euler(0, yaw, 0);
            // A box standing off the wall, without the back face nobody can see.
            void Part(float x, float y, float z, float sx, float sy, float sz, Color colour)
            {
                Vector3 c = at + turn * new Vector3(x, y, z), r = turn * Vector3.right * (sx * .5f),
                    u = Vector3.up * (sy * .5f), f = turn * Vector3.forward * (sz * .5f);
                sink.Quad(c + f - r - u, c + f + r - u, c + f + r + u, c + f - r + u, colour, f);
                for (int side = -1; side <= 1; side += 2)
                {
                    sink.Quad(c + r * side - u - f, c + r * side + u - f, c + r * side + u + f, c + r * side - u + f,
                        colour, r * side);
                    sink.Quad(c + u * side - r - f, c + u * side + r - f, c + u * side + r + f, c + u * side - r + f,
                        colour, u * side);
                }
            }
            var cream = MeshSink.Hex(Cream);
            Use(sink, MeshSink.Metal, 0);
            Part(0, 0, 0, width, height, .05f, Glow());
            Use(sink, MeshSink.Wood, .25f);
            const float edge = .1f;
            Part(0, height * .5f + edge * .5f, .03f, width + edge * 2, edge, .11f, cream);
            Part(0, -height * .5f - edge * .5f, .05f, width + edge * 2.6f, edge, .17f, cream);
            Part(-width * .5f - edge * .5f, 0, .03f, edge, height, .11f, cream);
            Part(width * .5f + edge * .5f, 0, .03f, edge, height, .11f, cream);
            Part(0, 0, .035f, .05f, height, .03f, cream);
            Part(0, height * .08f, .035f, width, .05f, .03f, cream);
            if (shutters)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * (width * .5f + edge + .18f);
                    Part(x, 0, .03f, .3f, height + .14f, .07f, MeshSink.Hex(Teal));
                    for (int slat = -1; slat <= 1; slat += 2)
                        Decal(sink, at + turn * new Vector3(x, slat * height * .28f, .07f), yaw, .24f, .07f,
                            MeshSink.Hex(Teal, .65f));
                }
            }
            Use(sink, MeshSink.Fibre, .1f);
            Part(0, -height * .5f + .005f, .085f, width + .16f, .07f, .11f, MeshSink.Hex(Snow));
        }

        // ---------------------------------------------------------------- radio mast

        static Vector3 Corner(int i, float half, float y)
        {
            int k = i & 3;
            return new Vector3(k == 0 || k == 3 ? -half : half, y, k < 2 ? half : -half);
        }

        static void RadioMast(MeshSink sink)
        {
            var red = MeshSink.Hex(Red);
            var white = MeshSink.Hex(Snow, .95f);
            var iron = MeshSink.Hex(Iron);
            var snow = MeshSink.Hex(Snow);

            // Concrete footings.
            for (int i = 0; i < 4; i++)
            {
                Use(sink, MeshSink.Stone, .5f);
                sink.Box(Corner(i, MastHalf(0), -.35f), new Vector3(.8f, 1.3f, .8f), MeshSink.Hex(Stone, .9f),
                    Quaternion.identity);
                Use(sink, MeshSink.Fibre, .1f);
                Mound(sink, Corner(i, MastHalf(0), .28f), .34f, .34f, .16f, 6, snow);
            }

            // Lattice in red and white bands.
            Use(sink, MeshSink.Metal, .3f);
            for (int s = 0; s + 1 < MastLevels.Length; s++)
            {
                float y0 = MastLevels[s], y1 = MastLevels[s + 1], h0 = MastHalf(y0), h1 = MastHalf(y1);
                var colour = s % 2 == 0 ? red : white;
                float thick = Mathf.Lerp(.15f, .09f, s / 6f);
                for (int i = 0; i < 4; i++)
                {
                    Tube(sink, Corner(i, h0, y0), thick, Corner(i, h1, y1), thick * .93f, colour, 4);
                    Tube(sink, Corner(i, h1, y1), .065f, Corner(i + 1, h1, y1), .065f, colour, 4);
                    Tube(sink, Corner(i, h0, y0), .05f, Corner(i + 1, h1, y1), .05f, colour, 4);
                    Tube(sink, Corner(i + 1, h0, y0), .05f, Corner(i, h1, y1), .05f, colour, 4);
                }
            }

            // Ladder up the back face.
            for (int side = -1; side <= 1; side += 2)
                Tube(sink, new Vector3(side * .2f, .1f, -MastHalf(0) - .08f), .03f,
                    new Vector3(side * .2f, 19.2f, -MastHalf(19.2f) - .08f), .03f, iron, 3);
            for (float y = .5f; y < 19; y += .8f)
                Tube(sink, new Vector3(-.2f, y, -MastHalf(y) - .08f), .022f, new Vector3(.2f, y, -MastHalf(y) - .08f),
                    .022f, iron, 3);

            // Two platforms with rails.
            Platform(sink, 19.2f, 1.25f, iron, red, snow);
            Platform(sink, 25, .75f, iron, white, snow);

            // Panel aerials, two dishes, the top pole and its beacon.
            Use(sink, MeshSink.Metal, .2f);
            for (int i = 0; i < 4; i++)
            {
                var at = Corner(i, .72f, 23.4f);
                var face = Quaternion.Euler(0, -45 + i * 90, 0);
                sink.Box(at, new Vector3(.34f, 1.5f, .13f), white, face);
                Tube(sink, Corner(i, MastHalf(23.4f), 23.4f), .04f, at, .04f, iron, 3);
            }
            Dish(sink, new Vector3(0, 17.4f, MastHalf(17.4f) + .45f), Vector3.forward, .95f, white, red);
            Dish(sink, new Vector3(-MastHalf(14) - .4f, 14, 0), Vector3.left, .7f, white, red);
            Tube(sink, new Vector3(0, 25, 0), .09f, new Vector3(0, 26.5f, 0), .08f, red, 6);
            Tube(sink, new Vector3(0, 26.5f, 0), .08f, new Vector3(0, 28, 0), .05f, white, 6);
            Tube(sink, new Vector3(-.55f, 26.7f, 0), .03f, new Vector3(.55f, 26.7f, 0), .03f, iron, 3);
            Tube(sink, new Vector3(0, 27.2f, -.4f), .03f, new Vector3(0, 27.2f, .4f), .03f, iron, 3);
            Use(sink, MeshSink.Metal, 0);
            Ball(sink, new Vector3(0, 28.12f, 0), new Vector3(.17f, .17f, .17f), 6, 4, new Color(3, .25f, .08f, .55f));

            // Equipment cabin between the legs.
            var hut = new Vector3(0, 0, -.3f);
            Use(sink, MeshSink.Metal, .3f);
            sink.Box(hut + Vector3.up * .65f, new Vector3(1.6f, 1.7f, 1.2f), MeshSink.Hex(Teal), Quaternion.identity);
            sink.Box(hut + new Vector3(-.3f, .66f, .61f), new Vector3(.66f, 1.25f, .04f), MeshSink.Hex(Cream),
                Quaternion.identity);
            sink.Box(hut + new Vector3(-.08f, .68f, .65f), new Vector3(.06f, .14f, .05f), iron, Quaternion.identity);
            for (int i = 0; i < 4; i++)
                sink.Box(hut + new Vector3(.42f, .85f + i * .12f, .61f), new Vector3(.48f, .05f, .04f), iron,
                    Quaternion.identity);
            Use(sink, MeshSink.Fibre, .1f);
            Bevel(sink, hut + Vector3.up * 1.6f, new Vector3(1.82f, .22f, 1.42f), .08f, snow);
        }

        static void Platform(MeshSink sink, float y, float half, Color deck, Color rail, Color snow)
        {
            Use(sink, MeshSink.Metal, .4f);
            sink.Box(new Vector3(0, y, 0), new Vector3(half * 2, .12f, half * 2), deck, Quaternion.identity);
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = Corner(i, half - .05f, y), b = Corner(i + 1, half - .05f, y);
                Tube(sink, a, .04f, a + Vector3.up * .95f, .04f, rail, 4);
                Tube(sink, (a + b) * .5f, .03f, (a + b) * .5f + Vector3.up * .95f, .03f, rail, 3);
                Tube(sink, a + Vector3.up * .95f, .045f, b + Vector3.up * .95f, .045f, rail, 4);
            }
            Use(sink, MeshSink.Fibre, .1f);
            Mound(sink, new Vector3(half * .5f, y + .05f, half * .4f), half * .42f, half * .5f, .14f, 6, snow);
            Mound(sink, new Vector3(-half * .45f, y + .05f, -half * .5f), half * .5f, half * .35f, .11f, 6, snow);
        }

        static void Dish(MeshSink sink, Vector3 centre, Vector3 facing, float radius, Color bowl, Color feed)
        {
            sink.Cone(centre - facing * .3f, radius * .25f, centre, radius, bowl, 10);
            Tube(sink, centre - facing * .7f, .06f, centre - facing * .28f, .06f, feed, 4);
            Tube(sink, centre, .035f, centre + facing * .45f, .03f, feed, 3);
            sink.Box(centre + facing * .47f, new Vector3(.13f, .13f, .13f), feed, Quaternion.identity);
        }

        // ---------------------------------------------------------------- camp things

        static void Woodpile(MeshSink sink, System.Random random)
        {
            const float radius = .165f;
            var iron = MeshSink.Hex(Iron);
            // Four courses of split logs, their ends to the front.
            for (int row = 0; row < 4; row++)
            {
                int logs = 7 - row % 2;
                for (int i = 0; i < logs; i++)
                {
                    float x = -.3f + (i - (logs - 1) * .5f) * radius * 2.05f;
                    float y = radius * .9f + row * radius * 1.78f;
                    float r = radius * Range(random, .9f, 1.07f);
                    float front = .42f + Range(random, -.07f, .07f);
                    Log(sink, new Vector3(x, y, -.45f), new Vector3(x, y, front), r, Range(random, 0, 1),
                        Range(random, .8f, 1.05f));
                }
            }
            // Stakes holding the stack, and a board roof of snow.
            Use(sink, MeshSink.Wood, .5f);
            for (int side = -1; side <= 1; side += 2)
                for (int end = -1; end <= 1; end += 2)
                    sink.Cone(new Vector3(-.3f + side * 1.26f, -.3f, end * .3f), .065f,
                        new Vector3(-.3f + side * 1.3f, 1.45f, end * .3f), .055f, MeshSink.Hex(Trunk), 6);
            Use(sink, MeshSink.Fibre, .1f);
            var white = MeshSink.Hex(Snow);
            Bevel(sink, new Vector3(-.3f, 1.3f, -.04f), new Vector3(2.36f, .12f, .86f), .05f, white);
            Mound(sink, new Vector3(-.75f, 1.34f, -.05f), .72f, .4f, .17f, 7, white);
            Mound(sink, new Vector3(.3f, 1.34f, -.02f), .6f, .36f, .13f, 7, white);
            // Chopping block with a red axe in it.
            var stump = new Vector3(1.55f, 0, .25f);
            Log(sink, stump + Vector3.up * -.2f, stump + Vector3.up * .5f, .29f, 0, 1);
            Use(sink, MeshSink.Wood, .3f);
            var head = stump + new Vector3(0, .58f, 0);
            Tube(sink, head, .032f, head + new Vector3(.46f, .34f, .04f), .028f, MeshSink.Hex(Timber, 1.15f), 6);
            Use(sink, MeshSink.Metal, .3f);
            var tilt = Quaternion.Euler(0, 0, 36);
            sink.Box(head, new Vector3(.12f, .2f, .07f), MeshSink.Hex(Red), tilt);
            sink.Box(head + tilt * new Vector3(0, -.13f, 0), new Vector3(.13f, .07f, .045f), iron, tilt);
            Use(sink, MeshSink.Fibre, .1f);
            Mound(sink, new Vector3(1.35f, 0, -.3f), .42f, .34f, .2f, 7, white);
        }

        /// <summary>A round log with bark, pale cut ends and a darker heart.</summary>
        static void Log(MeshSink sink, Vector3 from, Vector3 to, float radius, float roll, float shade)
        {
            const int sides = 7;
            var axis = (to - from).normalized;
            var u = Vector3.Cross(axis, Mathf.Abs(axis.y) < .9f ? Vector3.up : Vector3.right).normalized;
            var v = Vector3.Cross(axis, u);
            Vector3 Rim(int i)
            {
                float a = (i + roll) * Mathf.PI * 2 / sides;
                return (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * radius;
            }
            for (int i = 0; i < sides; i++)
            {
                Vector3 d = Rim(i), e = Rim(i + 1);
                Use(sink, MeshSink.Wood, .65f);
                sink.Quad(from + d, from + e, to + e, to + d, MeshSink.Hex(Trunk, shade), d + e);
                Use(sink, MeshSink.Wood, .35f);
                var pale = MeshSink.Hex(0xE3AC62, shade);
                sink.Tri(from, from + d, from + e, pale, -axis);
                sink.Quad(to + d, to + e, to + e * .45f, to + d * .45f, pale, axis);
                sink.Tri(to, to + d * .45f, to + e * .45f, MeshSink.Hex(Timber, shade), axis);
            }
        }

        static void Snowman(MeshSink sink)
        {
            var white = MeshSink.Hex(Snow);
            var coal = MeshSink.Hex(Coal);
            var red = MeshSink.Hex(Red);
            Use(sink, MeshSink.Fibre, .15f);
            Ball(sink, new Vector3(0, .38f, 0), new Vector3(.52f, .46f, .5f), 12, 7, white);
            Ball(sink, new Vector3(0, .98f, 0), new Vector3(.37f, .34f, .35f), 12, 7, white);
            Ball(sink, new Vector3(0, 1.45f, .01f), new Vector3(.26f, .25f, .25f), 12, 7, white);
            Mound(sink, Vector3.zero, .72f, .66f, .16f, 9, white);
            // Face and buttons.
            Use(sink, MeshSink.Stone, .2f);
            for (int side = -1; side <= 1; side += 2)
                sink.Box(new Vector3(side * .09f, 1.52f, .245f), new Vector3(.055f, .06f, .04f), coal,
                    Quaternion.identity);
            for (int i = -2; i <= 2; i++)
                sink.Box(new Vector3(i * .045f, 1.34f + i * i * .012f, .235f), new Vector3(.03f, .03f, .04f), coal,
                    Quaternion.identity);
            for (int i = 0; i < 3; i++)
            {
                float y = .82f + i * .15f, dy = (y - .98f) / .34f;
                sink.Box(new Vector3(0, y, .35f * Mathf.Sqrt(1 - dy * dy)), new Vector3(.065f, .065f, .05f), coal,
                    Quaternion.identity);
            }
            Tube(sink, new Vector3(0, 1.44f, .23f), .055f, new Vector3(.01f, 1.42f, .55f), 0, MeshSink.Hex(0xF07A1C), 7);
            // Scarf with a hanging end.
            Use(sink, MeshSink.Fibre, .6f);
            Tube(sink, new Vector3(0, 1.17f, 0), .27f, new Vector3(0, 1.23f, 0), .29f, red, 10);
            Tube(sink, new Vector3(0, 1.23f, 0), .29f, new Vector3(0, 1.31f, 0), .21f, red, 10);
            var drape = Quaternion.Euler(-16, 16, 7);
            var hang = new Vector3(.16f, 1.02f, .33f);
            sink.Box(hang, new Vector3(.14f, .4f, .05f), red, drape);
            sink.Box(hang + drape * new Vector3(0, -.11f, .004f), new Vector3(.145f, .05f, .052f), MeshSink.Hex(Cream), drape);
            // Teal hat with a gold band.
            sink.Cone(new Vector3(-.02f, 1.64f, 0), .28f, new Vector3(-.025f, 1.685f, 0), .28f, MeshSink.Hex(Teal, .8f), 10);
            sink.Cone(new Vector3(-.025f, 1.68f, 0), .175f, new Vector3(-.04f, 1.76f, 0), .172f, MeshSink.Hex(Gold), 10);
            sink.Cone(new Vector3(-.04f, 1.76f, 0), .172f, new Vector3(-.075f, 1.98f, 0), .165f, MeshSink.Hex(Teal), 10);
            // Stick arms with fingers.
            Use(sink, MeshSink.Wood, .5f);
            var stick = MeshSink.Hex(Trunk, .75f);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 shoulder = new Vector3(side * .3f, 1.04f, 0), hand = new Vector3(side * .82f, 1.3f, .08f);
                Tube(sink, shoulder, .035f, hand, .022f, stick, 5);
                Tube(sink, hand, .02f, hand + new Vector3(side * .15f, .14f, .02f), .008f, stick, 4);
                Tube(sink, hand, .02f, hand + new Vector3(side * .18f, -.01f, .06f), .008f, stick, 4);
            }
        }

        // ---------------------------------------------------------------- shapes

        static void Use(MeshSink sink, int channel, float strength)
        {
            sink.Channel = channel;
            sink.Strength = strength;
        }

        /// <summary>
        /// Lamp light. The shader has no emission, so the vertex colour goes past 1: it stays warm and bright
        /// in shadow.
        /// </summary>
        static Color Glow() => new Color(2.1f, 1.02f, .22f, .55f);

        static float Range(System.Random random, float low, float high) =>
            low + (high - low) * (float)random.NextDouble();

        /// <summary>A triangle of a roughly convex shape, facing away from the point inside it.</summary>
        static void Face(MeshSink sink, Vector3 inside, Color colour, Vector3 a, Vector3 b, Vector3 c) =>
            sink.Tri(a, b, c, colour, (a + b + c) / 3 - inside);

        /// <summary>A flat upright patch just off a wall, facing yaw.</summary>
        static void Decal(MeshSink sink, Vector3 at, float yaw, float width, float height, Color colour)
        {
            var turn = Quaternion.Euler(0, yaw, 0);
            Vector3 r = turn * Vector3.right * (width * .5f), u = Vector3.up * (height * .5f);
            sink.Quad(at - r - u, at + r - u, at + r + u, at - r + u, colour, turn * Vector3.forward);
        }

        /// <summary>A frustum from a to b without end caps; a radius of 0 makes a point.</summary>
        static void Tube(MeshSink sink, Vector3 a, float ra, Vector3 b, float rb, Color colour, int sides)
        {
            var axis = (b - a).normalized;
            var u = Vector3.Cross(axis, Mathf.Abs(axis.y) < .9f ? Vector3.up : Vector3.right).normalized;
            var v = Vector3.Cross(axis, u);
            for (int i = 0; i < sides; i++)
            {
                float p = i * Mathf.PI * 2 / sides, q = (i + 1) * Mathf.PI * 2 / sides;
                Vector3 d = u * Mathf.Cos(p) + v * Mathf.Sin(p), e = u * Mathf.Cos(q) + v * Mathf.Sin(q);
                if (rb > 0) sink.Quad(a + d * ra, a + e * ra, b + e * rb, b + d * rb, colour, d + e);
                else sink.Tri(a + d * ra, a + e * ra, b, colour, (d + e).normalized + axis * .3f);
            }
        }

        /// <summary>A box with chamfered edges and corners.</summary>
        static void Bevel(MeshSink sink, Vector3 centre, Vector3 size, float cut, Color colour)
        {
            Vector3 h = size * .5f;
            // The three points near the corner with signs (x, y, z), one on each face that meets there.
            Vector3 X(int x, int y, int z) => centre + new Vector3(x * h.x, y * (h.y - cut), z * (h.z - cut));
            Vector3 Y(int x, int y, int z) => centre + new Vector3(x * (h.x - cut), y * h.y, z * (h.z - cut));
            Vector3 Z(int x, int y, int z) => centre + new Vector3(x * (h.x - cut), y * (h.y - cut), z * h.z);
            for (int s = -1; s <= 1; s += 2)
            {
                sink.Quad(X(s, -1, -1), X(s, 1, -1), X(s, 1, 1), X(s, -1, 1), colour, Vector3.right * s);
                sink.Quad(Y(-1, s, -1), Y(1, s, -1), Y(1, s, 1), Y(-1, s, 1), colour, Vector3.up * s);
                sink.Quad(Z(-1, -1, s), Z(1, -1, s), Z(1, 1, s), Z(-1, 1, s), colour, Vector3.forward * s);
                for (int t = -1; t <= 1; t += 2)
                {
                    sink.Quad(X(s, t, -1), X(s, t, 1), Y(s, t, 1), Y(s, t, -1), colour, new Vector3(s, t, 0));
                    sink.Quad(Y(-1, s, t), Y(1, s, t), Z(1, s, t), Z(-1, s, t), colour, new Vector3(0, s, t));
                    sink.Quad(Z(s, -1, t), Z(s, 1, t), X(s, 1, t), X(s, -1, t), colour, new Vector3(s, 0, t));
                    for (int r = -1; r <= 1; r += 2)
                        sink.Tri(X(s, t, r), Y(s, t, r), Z(s, t, r), colour, new Vector3(s, t, r));
                }
            }
        }

        /// <summary>A convex (z, y) outline stretched from x0 to x1; side -1 mirrors it in z.</summary>
        static void Extrude(MeshSink sink, float x0, float x1, Color colour, int side, params Vector2[] outline)
        {
            int n = outline.Length;
            var middle = Vector2.zero;
            foreach (var p in outline) middle += p / n;
            Vector3 At(float x, Vector2 p) => new Vector3(x, p.y, p.x * side);
            for (int i = 0; i < n; i++)
            {
                Vector2 a = outline[i], b = outline[(i + 1) % n];
                var edge = b - a;
                var normal = new Vector2(edge.y, -edge.x);
                if (Vector2.Dot(normal, (a + b) * .5f - middle) < 0) normal = -normal;
                sink.Quad(At(x0, a), At(x1, a), At(x1, b), At(x0, b), colour, new Vector3(0, normal.y, normal.x * side));
            }
            for (int i = 1; i + 1 < n; i++)
            {
                sink.Tri(At(x0, outline[0]), At(x0, outline[i]), At(x0, outline[i + 1]), colour, Vector3.left);
                sink.Tri(At(x1, outline[0]), At(x1, outline[i]), At(x1, outline[i + 1]), colour, Vector3.right);
            }
        }

        /// <summary>A sloping board of a small roof: the edge a-b in x and y, running in z from back to front.</summary>
        static void Plate(MeshSink sink, Vector3 a, Vector3 b, float back, float front, float thick,
            Color colour)
        {
            var middle = (a + b) * .5f + Vector3.forward * ((back + front) * .5f);
            var run = b - a;
            sink.Box(middle, new Vector3(run.magnitude, thick, front - back), colour,
                Quaternion.Euler(0, 0, Mathf.Atan2(run.x < 0 ? -run.y : run.y, Mathf.Abs(run.x)) * Mathf.Rad2Deg));
        }

        /// <summary>A low ellipsoid; the faces are flat, so few sides already read well.</summary>
        static void Ball(MeshSink sink, Vector3 centre, Vector3 radius, int sides, int rings, Color colour)
        {
            Vector3 At(int i, int j)
            {
                float p = Mathf.PI * j / rings, a = (i + j * .5f) * Mathf.PI * 2 / sides;
                return centre + Vector3.Scale(radius,
                    new Vector3(Mathf.Sin(p) * Mathf.Cos(a), -Mathf.Cos(p), Mathf.Sin(p) * Mathf.Sin(a)));
            }
            for (int j = 0; j < rings; j++)
                for (int i = 0; i < sides; i++)
                {
                    if (j > 0) Face(sink, centre, colour, At(i, j), At(i + 1, j), At(i, j + 1));
                    if (j < rings - 1) Face(sink, centre, colour, At(i + 1, j), At(i + 1, j + 1), At(i, j + 1));
                }
        }

        /// <summary>A soft heap of snow, its edge tucked just under the point it sits on.</summary>
        static void Mound(MeshSink sink, Vector3 at, float rx, float rz, float height, int sides, Color colour)
        {
            Vector3 At(int i, float out_, float y)
            {
                float a = i * Mathf.PI * 2 / sides;
                return at + new Vector3(Mathf.Cos(a) * rx * out_, y, Mathf.Sin(a) * rz * out_);
            }
            var top = at + Vector3.up * height;
            var inside = at + Vector3.down * height;
            for (int i = 0; i < sides; i++)
            {
                Vector3 a = At(i, 1, -.05f), b = At(i + 1, 1, -.05f), c = At(i + 1, .66f, height * .75f),
                    d = At(i, .66f, height * .75f);
                Face(sink, inside, colour, a, b, c);
                Face(sink, inside, colour, a, c, d);
                Face(sink, inside, colour, d, c, top);
            }
        }
    }
}
