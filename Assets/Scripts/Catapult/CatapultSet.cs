using System.Collections.Generic;
using Meadow.Lesson;
using UnityEngine;

namespace Meadow.Catapult
{
    /// <summary>
    /// Builds the level in code: the catapult yard on the shore, rock islands and timber towers in the
    /// reservoir, a swinging drum and a rope bridge. Scene and art assets are not edited.
    /// </summary>
    public sealed class CatapultSet
    {
        public const float Water = -2.5f;
        /// <summary>Distance from the catapult and aim angle of each goal.</summary>
        public const float DockDistance = 10.5f, DockAim = -22, FortDistance = 16.5f, FortAim = 16,
            BellDistance = 20, BellAim = -5, DrumDistance = 13;
        public const float DockHeight = -1.2f, FortHeight = .4f, TowerHeight = 2.6f, BellHeight = 4.8f;
        public const float DockHalf = 2, FortHalf = 2.5f, BellReach = 1.2f, DrumHeight = 8.8f;

        public readonly Transform Root;
        public Transform Turntable, Arm, Basket;
        public readonly Transform[] Loaded = new Transform[CatapultCore.MaxStones];
        public readonly List<Rigidbody> Stones = new List<Rigidbody>();
        public readonly HashSet<Collider> Solid = new HashSet<Collider>();
        public Rigidbody Bell, Drum;
        public Vector3 DrumSideways => Quaternion.Euler(0, BellAim, 0) * Vector3.right;
        public Vector3 DockCenter, FortCenter, BellCenter;
        public readonly Transform[] Flags = new Transform[3];

        /// <summary>Loose things that can be put back where they started.</summary>
        readonly List<(Rigidbody body, Vector3 at, Quaternion turn)> loose =
            new List<(Rigidbody, Vector3, Quaternion)>();

        readonly Material paint;
        readonly System.Func<float, float, float> ground;
        System.Random random = new System.Random(2538);

        // Palette, matched to the meadow.
        const int Stone = 0x9299A0, Cliff = 0x667789, Turf = 0x629337, Timber = 0x8A5A34, Plank = 0xC9955A,
            Pale = 0xE3BD84, Iron = 0x383444, Red = 0xE43B22, Cream = 0xFFE4AD, Gold = 0xFFBF15, Teal = 0x14627B,
            Rope = 0xD9A441;

        public CatapultSet(Transform parent, Material material, System.Func<float, float, float> groundHeight)
        {
            paint = material;
            ground = groundHeight;
            Root = new GameObject("Catapult level").transform;
            Root.SetParent(parent, false);
            var pivot = CatapultCore.Pivot;
            DockCenter = At(DockDistance, DockAim, DockHeight);
            FortCenter = At(FortDistance, FortAim, FortHeight);
            BellCenter = At(BellDistance, BellAim, BellHeight);
            Catapult();
            Yard();
            Dock();
            Fort();
            Tower();
            Gantry();
            Backdrop();
        }

        static Vector3 At(float distance, float aim, float height)
        {
            var at = CatapultCore.Pivot + CatapultCore.Forward(aim) * distance;
            at.y = height;
            return at;
        }

        // ---- Helpers ----------------------------------------------------------------------

        /// <summary>The highest ground under a flat area.</summary>
        float Highest(float x, float z, float halfWidth, float halfDepth)
        {
            float high = float.MinValue;
            for (int i = -2; i <= 2; i++)
                for (int j = -2; j <= 2; j++)
                    high = Mathf.Max(high, ground(x + i * halfWidth / 2, z + j * halfDepth / 2));
            return high;
        }

        float Rand(float low, float high) => low + (float)random.NextDouble() * (high - low);

        static Color Paint(int rgb, float shade = 1)
        {
            var color = LessonShapes.Paint(rgb);
            return new Color(color.r * shade, color.g * shade, color.b * shade, color.a);
        }

        Color Grain(int rgb) => Paint(rgb, Rand(.86f, 1.12f));

        Transform Group(string name, Transform parent, Vector3 at, Quaternion turn)
        {
            var item = new GameObject(name).transform;
            item.SetParent(parent, false);
            item.localPosition = at;
            item.localRotation = turn;
            return item;
        }

        Transform Show(LessonShapes shapes, string name, Transform parent, bool shadow = true) =>
            LessonShapes.Show(name, shapes.Build(name), paint, parent, shadow).transform;

        static void Box(LessonShapes shapes, float x, float y, float z, float w, float h, float d, Color color) =>
            shapes.Box(new Vector3(x, y, z), new Vector3(w, h, d), color, Quaternion.identity);

        /// <summary>A square beam from a to b.</summary>
        static void Beam(LessonShapes shapes, Vector3 a, Vector3 b, float thick, Color color)
        {
            var along = b - a;
            shapes.Box((a + b) * .5f, new Vector3(thick, along.magnitude, thick), color,
                Quaternion.FromToRotation(Vector3.up, along));
        }

        /// <summary>A many-sided log or barrel from a to b, with radius ra at a and rb at b.</summary>
        static void Round(LessonShapes shapes, Vector3 a, Vector3 b, float ra, float rb, int sides, Color color)
        {
            var turn = Quaternion.FromToRotation(Vector3.up, b - a);
            var middle = (a + b) * .5f;
            for (int i = 0; i < sides; i++)
            {
                float s = i * 2 * Mathf.PI / sides, t = (i + 1) * 2 * Mathf.PI / sides;
                var p = turn * new Vector3(Mathf.Cos(s), 0, Mathf.Sin(s));
                var q = turn * new Vector3(Mathf.Cos(t), 0, Mathf.Sin(t));
                shapes.Quad(a + p * ra, a + q * ra, b + q * rb, b + p * rb, color, middle);
                if (ra > 0) shapes.Triangle(a, a + p * ra, a + q * ra, color, middle);
                if (rb > 0) shapes.Triangle(b, b + p * rb, b + q * rb, color, middle);
            }
        }

        /// <summary>The same faceted boulder the meadow generator makes.</summary>
        void Rock(LessonShapes shapes, Vector3 p, Vector3 size, int tint = Stone)
        {
            const int n = 7;
            var low = new Vector3[n];
            var mid = new Vector3[n];
            var top = new Vector3[n];
            float shift = Rand(-.3f, .3f);
            for (int k = 0; k < n; k++)
            {
                float t = k * Mathf.PI * 2 / n + shift;
                var v = new Vector3(Mathf.Cos(t) * size.x, 0, Mathf.Sin(t) * size.z) * Rand(.83f, 1.12f);
                low[k] = p + v - Vector3.up * (size.y * .53f);
                mid[k] = p + v * .92f + Vector3.up * (size.y * Rand(.36f, .83f));
                top[k] = p + v * Rand(.6f, .82f) + Vector3.up * (size.y * (1 + shift * .3f * Mathf.Cos(t)));
            }
            for (int k = 0; k < n; k++)
            {
                int j = (k + 1) % n;
                shapes.Quad(low[k], mid[k], mid[j], low[j], Paint(tint, Rand(.65f, .93f)), p);
                shapes.Quad(mid[k], top[k], top[j], mid[j], Paint(tint, Rand(.92f, 1.25f)), p);
                shapes.Triangle(top[k], top[j], p + Vector3.up * size.y, Paint(tint, 1.2f), p);
            }
        }

        void Fir(LessonShapes shapes, Vector3 p, float h)
        {
            Round(shapes, p - Vector3.up * (.1f * h), p + Vector3.up * (.5f * h), .045f * h, .03f * h, 7,
                Paint(0x66412D));
            float angle = Rand(0, 3), wide = h * Rand(.18f, .24f);
            var tint = Rand(0, 1) < .5f ? 0x2F6B45 : 0x4E8440;
            for (int k = 0; k < 3; k++)
            {
                float height = h * (.225f + .196f * k);
                var peak = p + Vector3.up * (h * (.67f + .174f * k));
                for (int j = 0; j < 8; j++)
                {
                    Vector3 Rim(int i)
                    {
                        float a = i * .785398f + angle;
                        return p + Vector3.up * (height + .046f * h * Mathf.Sin(a * 3)) +
                               new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (wide * (1 - .18f * k));
                    }
                    shapes.Triangle(Rim(j), Rim(j + 1), peak, Paint(tint, .75f + k * .25f), p + Vector3.up * height);
                    shapes.Triangle(Rim(j), Rim(j + 1), p + Vector3.up * (height - .03f * h), Paint(tint, .8f), peak);
                }
                angle += .6f;
            }
        }

        void Planks(LessonShapes shapes, float half, float depth, float top)
        {
            int count = Mathf.RoundToInt(depth / .34f);
            float step = depth / count;
            for (int i = 0; i < count; i++)
                Box(shapes, Rand(-.05f, .05f), top - .08f, -depth / 2 + (i + .5f) * step, 2 * half, .16f, step - .035f,
                    Grain(i % 5 == 2 ? Pale : Plank));
        }

        BoxCollider Block(Transform parent, Vector3 center, Vector3 size, bool hidesCamera = true)
        {
            var box = Group("Block", parent, center, Quaternion.identity).gameObject.AddComponent<BoxCollider>();
            box.size = size;
            if (hidesCamera) Solid.Add(box);
            return box;
        }

        Rigidbody Loose(Transform item, float mass)
        {
            var body = item.gameObject.AddComponent<Rigidbody>();
            body.mass = mass;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            loose.Add((body, item.position, item.rotation));
            return body;
        }

        /// <summary>Puts crates, barrels and unheld stones back.</summary>
        public void Tidy(Rigidbody except)
        {
            foreach (var (body, at, turn) in loose)
            {
                if (!body || body == except || body.isKinematic || !body.gameObject.activeSelf) continue;
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.position = at;
                body.rotation = turn;
                body.transform.SetPositionAndRotation(at, turn);
            }
        }

        Rigidbody Crate(Transform parent, Vector3 at, float size, float mass)
        {
            var item = Group("Crate", parent, at, Quaternion.Euler(0, Rand(-4, 4), 0));
            var shapes = new LessonShapes();
            float h = size / 2;
            Box(shapes, 0, 0, 0, size * .94f, size * .94f, size * .94f, Grain(Plank));
            for (int a = -1; a <= 1; a += 2)
                for (int b = -1; b <= 1; b += 2)
                {
                    var frame = Paint(Timber, 1.05f);
                    Box(shapes, a * h * .9f, b * h * .9f, 0, size * .11f, size * .11f, size, frame);
                    Box(shapes, a * h * .9f, 0, b * h * .9f, size * .11f, size, size * .11f, frame);
                    Box(shapes, 0, a * h * .9f, b * h * .9f, size, size * .11f, size * .11f, frame);
                }
            Show(shapes, "Crate mesh", item);
            item.gameObject.AddComponent<BoxCollider>().size = Vector3.one * size;
            return Loose(item, mass);
        }

        void Barrel(Transform parent, Vector3 at)
        {
            var item = Group("Barrel", parent, at, Quaternion.identity);
            var shapes = new LessonShapes();
            Vector3 Up(float y) => new Vector3(0, y, 0);
            Round(shapes, Up(-.45f), Up(0), .27f, .34f, 10, Grain(Timber));
            Round(shapes, Up(0), Up(.45f), .34f, .27f, 10, Grain(Timber));
            foreach (float y in new[] { -.28f, .28f })
                Round(shapes, Up(y - .035f), Up(y + .035f), .325f, .325f, 10, Paint(Iron));
            Show(shapes, "Barrel mesh", item);
            item.gameObject.AddComponent<BoxCollider>().size = new Vector3(.56f, .9f, .56f);
            Loose(item, 14);
        }

        // ---- Catapult ---------------------------------------------------------------------

        void Catapult()
        {
            var pivot = CatapultCore.Pivot;
            float floor = ground(pivot.x, pivot.z);
            Turntable = Group("Turntable", Root, new Vector3(pivot.x, floor, pivot.z), Quaternion.identity);
            float tall = pivot.y - floor;

            var frame = new LessonShapes();
            Round(frame, new Vector3(0, -.3f, 0), new Vector3(0, .12f, 0), 1.9f, 1.75f, 16, Paint(Stone, .9f));
            Round(frame, new Vector3(0, .12f, 0), new Vector3(0, .24f, 0), 1.55f, 1.5f, 16, Paint(Timber));
            for (int side = -1; side <= 1; side += 2)
            {
                float x = .92f * side;
                Box(frame, x, .32f, 0, .26f, .22f, 3.6f, Grain(Timber));
                Beam(frame, new Vector3(x, .3f, -1.5f), new Vector3(x, tall + .25f, 0), .24f, Grain(Plank));
                Beam(frame, new Vector3(x, .3f, 1.6f), new Vector3(x, tall + .25f, 0), .24f, Grain(Plank));
                Beam(frame, new Vector3(x, tall * .48f, -.8f), new Vector3(x, tall * .48f, .85f), .17f, Grain(Timber));
                Beam(frame, new Vector3(x, .35f, 0), new Vector3(x, tall, 0), .18f, Grain(Timber));
                Box(frame, x, tall, 0, .34f, .34f, .42f, Paint(Iron));
                // Iron shoes.
                for (int end = -1; end <= 1; end += 2)
                    Box(frame, x, .36f, end * 1.52f, .32f, .26f, .34f, Paint(Iron));
            }
            Round(frame, new Vector3(-1.22f, tall, 0), new Vector3(1.22f, tall, 0), .1f, .1f, 10, Paint(Iron, 1.2f));
            // A winch with spokes on the right side.
            var hub = new Vector3(1.22f, 1.1f, -.7f);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4, b = (i + 1) * Mathf.PI / 4;
                var rim = hub + new Vector3(0, Mathf.Sin(a), Mathf.Cos(a)) * .5f;
                var next = hub + new Vector3(0, Mathf.Sin(b), Mathf.Cos(b)) * .5f;
                Beam(frame, rim, next, .09f, Paint(Timber, 1.2f));
                Beam(frame, hub, rim, .055f, Paint(Plank));
            }
            Round(frame, hub + new Vector3(-.35f, 0, 0), hub + new Vector3(.12f, 0, 0), .11f, .11f, 8, Paint(Iron));
            Show(frame, "Frame", Turntable);
            for (int side = -1; side <= 1; side += 2)
                Block(Turntable, new Vector3(.95f * side, tall * .35f, 0), new Vector3(.3f, tall * .7f, 1.9f), false);

            // The arm, drawn along its local +z from the axle: the long end forward, the short end behind.
            Arm = Group("Arm", Root, pivot, Quaternion.Euler(-CatapultCore.RestAngle, 0, 0));
            var arm = new LessonShapes();
            float length = CatapultCore.LongArm, rear = CatapultCore.ShortArm;
            Round(arm, new Vector3(0, 0, -rear - .2f), Vector3.zero, .2f, .23f, 8, Paint(Plank, .9f));
            Round(arm, Vector3.zero, new Vector3(0, 0, length - .5f), .23f, .13f, 8, Paint(Plank));
            foreach (float z in new[] { -rear, -.35f, .35f, 1.5f, 3f, length - .6f })
                Round(arm, new Vector3(0, 0, z - .07f), new Vector3(0, 0, z + .07f), .255f - z * .022f,
                    .255f - z * .022f, 8, Paint(Iron));
            Show(arm, "Arm beam", Arm);

            // The seat hangs level at the long end and the basket hangs level from the short end.
            Seat();
            Basket = Group("Counterweight", Root, CatapultCore.ShortEnd(CatapultCore.RestAngle, 0), Quaternion.identity);
            var basket = new LessonShapes();
            for (int side = -1; side <= 1; side += 2)
            {
                Beam(basket, new Vector3(.3f * side, 0, 0), new Vector3(.62f * side, -.75f, 0), .09f, Paint(Iron));
                Box(basket, .66f * side, -1.05f, 0, .09f, .62f, 1.05f, Grain(Timber));
                Box(basket, 0, -1.05f, .5f * side, 1.4f, .62f, .09f, Grain(Timber));
                Box(basket, 0, -.78f, .53f * side, 1.46f, .09f, .09f, Paint(Iron));
                Box(basket, 0, -1.3f, .53f * side, 1.46f, .09f, .09f, Paint(Iron));
            }
            Box(basket, 0, -1.38f, 0, 1.4f, .1f, 1.1f, Paint(Timber, .8f));
            Show(basket, "Basket mesh", Basket);
            for (int i = 0; i < CatapultCore.MaxStones; i++)
            {
                var rock = new LessonShapes();
                Rock(rock, Vector3.zero, new Vector3(.27f, .24f, .27f), 0xA6A299);
                Loaded[i] = Show(rock, "Loaded stone", Basket);
                Loaded[i].localPosition = new Vector3((i % 3 - 1) * .4f, -1.18f + .36f * (i / 3), (i / 3 - .5f) * .22f);
                Loaded[i].gameObject.SetActive(false);
            }
        }

        public Transform SeatRoot;

        void Seat()
        {
            SeatRoot = Group("Seat", Root, CatapultCore.Tip(CatapultCore.RestAngle, 0), Quaternion.identity);
            var seat = new LessonShapes();
            Box(seat, 0, -.09f, 0, 1.05f, .14f, .95f, Paint(Timber));
            Box(seat, 0, -.005f, 0, .86f, .06f, .76f, Paint(Red));
            for (int side = -1; side <= 1; side += 2)
            {
                Box(seat, .52f * side, .09f, 0, .09f, .28f, .95f, Grain(Plank));
                Box(seat, .52f * side, .26f, -.42f, .12f, .1f, .12f, Paint(Gold));
            }
            Box(seat, 0, .09f, .46f, 1.05f, .28f, .09f, Grain(Plank));
            Show(seat, "Seat mesh", SeatRoot);
        }

        // ---- Shore ------------------------------------------------------------------------

        void Yard()
        {
            var shapes = new LessonShapes();
            // Fence along the shore, open in front of the catapult.
            for (float x = -5.2f; x <= 5.3f; x += 1.3f)
            {
                if (Mathf.Abs(x) < 2.3f) continue;
                float z = 12.4f, y = ground(x, z);
                Round(shapes, new Vector3(x, y - .2f, z), new Vector3(x, y + .85f, z), .09f, .075f, 7, Grain(Timber));
                if (x + 1.3f <= 5.3f && Mathf.Abs(x + 1.3f) >= 2.3f)
                    for (int rail = 0; rail < 2; rail++)
                        Beam(shapes, new Vector3(x, y + .38f + .34f * rail, z),
                            new Vector3(x + 1.3f, ground(x + 1.3f, z) + .38f + .34f * rail, z), .08f, Grain(Plank));
            }
            // Lantern posts with banners mark the launch lane.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = 2.45f * side, z = 11.6f, y = ground(x, z);
                Round(shapes, new Vector3(x, y - .2f, z), new Vector3(x, y + 3.4f, z), .14f, .09f, 8, Paint(Timber));
                Beam(shapes, new Vector3(x, y + 3.15f, z), new Vector3(x - .75f * side, y + 3.15f, z), .1f,
                    Paint(Timber));
                var top = new Vector3(x - .66f * side, y + 3.1f, z);
                shapes.Quad(top + new Vector3(-.3f, 0, 0), top + new Vector3(.3f, 0, 0),
                    top + new Vector3(.3f, -1.15f, 0), top + new Vector3(-.3f, -1.15f, 0),
                    Paint(side < 0 ? Teal : Red), top + Vector3.forward);
                shapes.Triangle(top + new Vector3(-.3f, -1.15f, 0), top + new Vector3(.3f, -1.15f, 0),
                    top + new Vector3(0, -1.42f, 0), Paint(side < 0 ? Teal : Red), top + Vector3.forward);
                shapes.Box(top + new Vector3(0, -.55f, -.02f), new Vector3(.26f, .26f, .02f), Paint(Cream),
                    Quaternion.Euler(0, 0, 45));
                Box(shapes, x, y + 3.55f, z, .2f, .26f, .2f, LessonShapes.Paint(0xFFD66B, LessonShapes.Flat));
                Box(shapes, x, y + 3.72f, z, .3f, .07f, .3f, Paint(Iron));
                Block(Root, new Vector3(x, y + 1.7f, z), new Vector3(.25f, 3.4f, .25f), false);
            }
            // A pallet for the stones and a plank path to the seat.
            float px = -3.7f, pz = 6.4f, py = ground(px, pz);
            for (int i = 0; i < 6; i++)
                Box(shapes, px, py + .02f, pz - .85f + i * .34f, 1.9f, .09f, .29f, Grain(Plank));
            for (int i = 0; i < 8; i++)
            {
                float z = .9f + i * .36f;
                Box(shapes, Rand(-.05f, .05f), ground(0, z) + .02f, z, 1.2f, .07f, .3f, Grain(Pale));
            }
            // The ground slopes here, so the crate pyramid stands on a level deck.
            float deckTop = Highest(4.12f, 6.5f, 1.05f, .4f) + .03f;
            for (int i = 0; i < 6; i++)
                Box(shapes, 3.245f + i * .35f, deckTop - .05f, 6.5f, .33f, .1f, .84f, Grain(Plank));
            for (int side = -1; side <= 1; side += 2)
                Box(shapes, 4.12f, deckTop - .3f, 6.5f + side * .34f, 2.06f, .42f, .1f, Grain(Timber));
            Show(shapes, "Yard", Root);
            Block(Root, new Vector3(4.12f, deckTop - .25f, 6.5f), new Vector3(2.1f, .5f, .84f), false);
            Block(Root, new Vector3(-3.9f, ground(-3.9f, 12.4f) + .45f, 12.4f), new Vector3(2.8f, .9f, .16f), false);
            Block(Root, new Vector3(3.9f, ground(3.9f, 12.4f) + .45f, 12.4f), new Vector3(2.8f, .9f, .16f), false);

            for (int i = 0; i < CatapultCore.MaxStones; i++)
            {
                float x = px + (i % 2) * .8f - .4f, z = pz + (i / 2) * .68f - .68f;
                var item = Group("Counter stone", Root, new Vector3(x, py + .36f, z),
                    Quaternion.Euler(0, Rand(0, 360), 0));
                var rock = new LessonShapes();
                Rock(rock, new Vector3(0, -.08f, 0), new Vector3(.31f, .27f, .31f), 0xA6A299);
                // An iron strap around each stone says that it is a weight.
                Round(rock, new Vector3(0, -.08f, 0), new Vector3(0, .03f, 0), .33f, .32f, 10, Paint(Iron));
                Show(rock, "Stone mesh", item);
                // A box, so the stones stay where they are put on sloping ground.
                item.gameObject.AddComponent<BoxCollider>().size = new Vector3(.58f, .54f, .58f);
                Stones.Add(Loose(item, CatapultCore.StoneMass));
            }

            // Things to knock over.
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 3 - row; i++)
                    Crate(Root, new Vector3(3.5f + .62f * i + .31f * row, deckTop + .305f + .605f * row, 6.5f), .6f, 8);
            Barrel(Root, new Vector3(3.4f, ground(3.4f, 4.6f) + .46f, 4.6f));
            Barrel(Root, new Vector3(4.15f, ground(4.15f, 4.9f) + .46f, 4.9f));
            Barrel(Root, new Vector3(3.9f, ground(3.9f, 4.1f) + .46f, 4.1f));
        }

        // ---- Islands ----------------------------------------------------------------------

        /// <summary>A rock stack rising out of the reservoir up to the given height.</summary>
        void Stack(LessonShapes shapes, float radius, float top)
        {
            float low = Water - 1.2f;
            Rock(shapes, new Vector3(0, low + .9f, 0), new Vector3(radius * 1.25f, 1.2f, radius * 1.2f), Cliff);
            float height = top - low - .5f;
            if (height > 1.2f)
                Rock(shapes, new Vector3(.15f, low + .53f * height * .8f + .5f, -.1f),
                    new Vector3(radius * .9f, height * .6f, radius * .9f), Cliff);
            Rock(shapes, new Vector3(0, top - .5f, 0), new Vector3(radius, .34f, radius), Turf);
            for (int i = 0; i < 7; i++)
            {
                float a = i * .9f + Rand(0, .4f);
                Rock(shapes, new Vector3(Mathf.Cos(a) * radius * 1.3f, Water, Mathf.Sin(a) * radius * 1.3f),
                    Vector3.one * Rand(.25f, .65f), Stone);
            }
        }

        Transform Flag(Transform parent, Vector3 foot, int color)
        {
            var shapes = new LessonShapes();
            Round(shapes, foot, foot + Vector3.up * 2.2f, .05f, .04f, 6, Paint(Iron));
            Round(shapes, foot + Vector3.up * 2.2f, foot + Vector3.up * 2.34f, .09f, 0, 6, Paint(Gold));
            Show(shapes, "Flag pole", parent);
            var cloth = new LessonShapes();
            cloth.Triangle(Vector3.zero, new Vector3(1.05f, -.28f, 0), new Vector3(0, -.62f, 0), Paint(color),
                Vector3.forward);
            var flag = Show(cloth, "Flag cloth", parent);
            flag.localPosition = foot + Vector3.up * 2.14f;
            return flag;
        }

        void Dock()
        {
            var island = Group("Dock", Root, new Vector3(DockCenter.x, 0, DockCenter.z),
                Quaternion.Euler(0, DockAim, 0));
            var shapes = new LessonShapes();
            Stack(shapes, 1.5f, DockHeight - .35f);
            Planks(shapes, DockHalf, 2 * DockHalf, DockHeight);
            for (int a = -1; a <= 1; a += 2)
                for (int b = -1; b <= 1; b += 2)
                {
                    var foot = new Vector3(a * (DockHalf - .15f), Water - 1, b * (DockHalf - .15f));
                    Round(shapes, foot, new Vector3(foot.x, DockHeight + .38f, foot.z), .14f, .13f, 8, Grain(Timber));
                }
            // A bale wall at the back.
            for (int i = -1; i <= 1; i++)
                Box(shapes, i * 1.05f, DockHeight + .3f, DockHalf - .3f, 1f, .6f, .5f, Paint(0xD8B24A, Rand(.9f, 1.1f)));
            Show(shapes, "Dock mesh", island);
            var deck = Block(island, new Vector3(0, DockHeight - .25f, 0), new Vector3(2 * DockHalf, .5f, 2 * DockHalf));
            Block(island, new Vector3(0, DockHeight + .3f, DockHalf - .3f), new Vector3(3.1f, .6f, .5f));
            Flags[0] = Flag(island, new Vector3(1.55f, DockHeight, 1.2f), Teal);
            Bridge(deck);
        }

        // A plank bridge on hinges from the dock to a lookout rock. It sags and sways under the explorer.
        // It runs out over open water: on the dock's other side the meadow's boulders reach into the planks.
        void Bridge(Collider dockDeck)
        {
            var turn = Quaternion.Euler(0, DockAim, 0);
            var from = DockCenter + turn * new Vector3(DockHalf, -.06f, .3f);
            var to = from + turn * new Vector3(3.6f, 0, -.6f);
            var lookout = Group("Lookout", Root, to + turn * new Vector3(1f, 0, -.15f), turn);
            var rock = new LessonShapes();
            Stack(rock, 1f, lookout.position.y - .15f - .0f);
            var rocks = Show(rock, "Lookout rock", lookout);
            rocks.localPosition = new Vector3(0, -lookout.position.y, 0);
            var deck = new LessonShapes();
            Planks(deck, 1f, 2f, 0);
            Fir(deck, new Vector3(.65f, 0, .6f), 2.6f);
            Round(deck, new Vector3(-.4f, 0, .7f), new Vector3(-.4f, 1.5f, .7f), .07f, .06f, 6, Paint(Iron));
            Box(deck, -.4f, 1.66f, .7f, .24f, .3f, .24f, LessonShapes.Paint(0xFFD66B, LessonShapes.Flat));
            Show(deck, "Lookout deck", lookout);
            var floor = Block(lookout, new Vector3(0, -.2f, 0), new Vector3(2, .4f, 2));

            const int planks = 9;
            var along = (to - from) / planks;
            var face = Quaternion.FromToRotation(Vector3.right, along);
            Rigidbody last = null;
            for (int i = 0; i < planks; i++)
            {
                float middle = (i + .5f) / planks;
                var at = from + along * (i + .5f) + Vector3.down * (.3f * Mathf.Sin(Mathf.PI * middle));
                var plank = Group("Bridge plank", Root, at, face);
                var shapes = new LessonShapes();
                float wide = along.magnitude - .05f;
                Box(shapes, 0, 0, 0, wide, .09f, 1.15f, Grain(Plank));
                for (int side = -1; side <= 1; side += 2)
                {
                    Box(shapes, 0, .02f, .6f * side, wide + .08f, .05f, .05f, Paint(Rope));
                    Box(shapes, 0, .68f, .66f * side, wide + .08f, .05f, .05f, Paint(Rope));
                    Box(shapes, 0, .34f, .63f * side, .035f, .68f, .035f, Paint(Rope, .8f));
                }
                Show(shapes, "Plank mesh", plank);
                var box = plank.gameObject.AddComponent<BoxCollider>();
                box.size = new Vector3(wide, .09f, 1.15f);
                Solid.Add(box);
                var body = plank.gameObject.AddComponent<Rigidbody>();
                body.mass = 12;
                body.linearDamping = .4f;
                body.angularDamping = .8f;
                body.solverIterations = 20;
                Hinge(body, last, new Vector3(-along.magnitude / 2, 0, 0), Vector3.forward);
                if (i == planks - 1) Hinge(body, null, new Vector3(along.magnitude / 2, 0, 0), Vector3.forward);
                // The end planks dip into the decks they hang from. Without this the contact fights the hinge
                // and the bridge never stops shaking.
                if (i == 0) Physics.IgnoreCollision(box, dockDeck);
                if (i == planks - 1) Physics.IgnoreCollision(box, floor);
                last = body;
            }
        }

        static void Hinge(Rigidbody body, Rigidbody to, Vector3 anchor, Vector3 axis)
        {
            var joint = body.gameObject.AddComponent<HingeJoint>();
            joint.connectedBody = to;
            joint.anchor = anchor;
            joint.axis = axis;
        }

        void Fort()
        {
            var island = Group("Crate fort", Root, new Vector3(FortCenter.x, 0, FortCenter.z),
                Quaternion.Euler(0, FortAim, 0));
            var shapes = new LessonShapes();
            Stack(shapes, 2.3f, FortHeight - .3f);
            Planks(shapes, FortHalf, 2 * FortHalf, FortHeight);
            for (int a = -1; a <= 1; a += 2)
            {
                Vector3 Corner(float z, float y) => new Vector3(a * (FortHalf - .12f), y, z);
                Round(shapes, Corner(FortHalf - .12f, Water), Corner(FortHalf - .12f, FortHeight + 2.6f), .15f, .12f, 8,
                    Paint(Timber));
                Beam(shapes, Corner(-FortHalf + .2f, FortHeight - .1f), Corner(0, Water + .4f), .14f, Grain(Timber));
                Round(shapes, Corner(-FortHalf + .12f, Water), Corner(-FortHalf + .12f, FortHeight), .15f, .14f, 8,
                    Paint(Timber));
                Fir(shapes, new Vector3(a * (FortHalf + .25f), FortHeight - 1.4f, FortHalf - .2f), Rand(3, 4.2f));
            }
            Beam(shapes, new Vector3(-FortHalf, FortHeight + 2.45f, FortHalf - .12f),
                new Vector3(FortHalf, FortHeight + 2.45f, FortHalf - .12f), .18f, Paint(Timber));
            for (int i = 0; i < 9; i++)
            {
                float x = -2.1f + i * .525f;
                var top = new Vector3(x, FortHeight + 2.36f, FortHalf - .12f);
                shapes.Triangle(top + new Vector3(-.2f, 0, 0), top + new Vector3(.2f, 0, 0),
                    top + new Vector3(0, -.4f, 0), Paint(i % 2 == 0 ? Red : Cream), top + Vector3.forward);
            }
            Show(shapes, "Fort mesh", island);
            Block(island, new Vector3(0, FortHeight - .25f, 0), new Vector3(2 * FortHalf, .5f, 2 * FortHalf));
            Flags[1] = Flag(island, new Vector3(0, FortHeight, 1.5f), Red);
            // The wall to smash: light crates on the edge that faces the catapult.
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 6 - row; i++)
                    Crate(island, new Vector3((i - (5 - row) * .5f) * .66f, FortHeight + .32f + .63f * row, -1.3f),
                        .62f, 6);
        }

        void Tower()
        {
            var island = Group("Bell tower", Root, new Vector3(BellCenter.x, 0, BellCenter.z),
                Quaternion.Euler(0, BellAim, 0));
            var shapes = new LessonShapes();
            Stack(shapes, 2.1f, -.6f);
            const float half = 1.5f, foot = -.7f;
            for (int a = -1; a <= 1; a += 2)
                for (int b = -1; b <= 1; b += 2)
                    Round(shapes, new Vector3(a * 1.7f, foot, b * 1.7f), new Vector3(a * 1.35f, TowerHeight, b * 1.35f),
                        .16f, .13f, 8, Grain(Timber));
            for (int a = -1; a <= 1; a += 2)
            {
                Beam(shapes, new Vector3(-1.65f, foot + .2f, a * 1.65f), new Vector3(1.4f, TowerHeight - .2f, a * 1.4f),
                    .1f, Grain(Plank));
                Beam(shapes, new Vector3(a * 1.65f, foot + .2f, -1.65f), new Vector3(a * 1.4f, TowerHeight - .2f, 1.4f),
                    .1f, Grain(Plank));
                // The bell frame.
                Round(shapes, new Vector3(a * 1.35f, TowerHeight, .25f), new Vector3(a * 1.35f, BellHeight + 1.55f, .25f),
                    .13f, .11f, 8, Paint(Timber));
                Beam(shapes, new Vector3(a * 1.3f, BellHeight + .5f, .25f), new Vector3(a * .7f, BellHeight + 1.35f, .25f),
                    .09f, Grain(Plank));
            }
            Planks(shapes, half, 2 * half, TowerHeight);
            Beam(shapes, new Vector3(-1.6f, BellHeight + 1.45f, .25f), new Vector3(1.6f, BellHeight + 1.45f, .25f), .2f,
                Paint(Timber));
            // A pointed roof.
            var peak = new Vector3(0, BellHeight + 3.2f, .25f);
            var eaves = new[]
            {
                new Vector3(-1.9f, BellHeight + 1.6f, -.75f), new Vector3(1.9f, BellHeight + 1.6f, -.75f),
                new Vector3(1.9f, BellHeight + 1.6f, 1.25f), new Vector3(-1.9f, BellHeight + 1.6f, 1.25f)
            };
            for (int i = 0; i < 4; i++)
                shapes.Triangle(eaves[i], eaves[(i + 1) % 4], peak, Paint(Red, .8f + .1f * i),
                    new Vector3(0, BellHeight + 1.8f, .25f));
            Round(shapes, peak, peak + Vector3.up * .5f, .06f, 0, 6, Paint(Gold));
            Show(shapes, "Tower mesh", island);
            Block(island, new Vector3(0, TowerHeight - .25f, 0), new Vector3(2 * half, .5f, 2 * half));
            Block(island, new Vector3(0, .4f, 0), new Vector3(2.6f, 3, 2.6f));
            // The bell frame and roof can be hit. The camera may look through them.
            for (int a = -1; a <= 1; a += 2)
                Block(island, new Vector3(a * 1.35f, (TowerHeight + BellHeight + 1.55f) / 2, .25f),
                    new Vector3(.24f, BellHeight + 1.55f - TowerHeight, .24f), false);
            Block(island, new Vector3(0, BellHeight + 2.1f, .25f), new Vector3(2.6f, 1f, 1.5f), false);
            Flags[2] = Flag(island, new Vector3(-1.2f, TowerHeight, 1.1f), Gold);

            var bell = Group("Bell", island, new Vector3(0, BellHeight, .25f), Quaternion.identity);
            var metal = new LessonShapes();
            Vector3 Up(float y) => new Vector3(0, y, 0);
            Round(metal, Up(-.62f), Up(-.45f), .78f, .6f, 14, Paint(Gold, .85f));
            Round(metal, Up(-.45f), Up(.25f), .6f, .42f, 14, Paint(Gold));
            Round(metal, Up(.25f), Up(.5f), .42f, .16f, 14, Paint(Gold, 1.1f));
            Round(metal, Up(.5f), Up(1.4f), .05f, .05f, 6, Paint(Iron));
            Round(metal, Up(-.9f), Up(-.62f), .14f, .1f, 8, Paint(Iron));
            Show(metal, "Bell mesh", bell);
            var capsule = bell.gameObject.AddComponent<CapsuleCollider>();
            capsule.radius = .55f;
            capsule.height = 1.25f;
            Bell = bell.gameObject.AddComponent<Rigidbody>();
            Bell.mass = 90;
            Bell.angularDamping = .25f;
            Hinge(Bell, null, new Vector3(0, 1.4f, 0), Vector3.right);
        }

        // A heavy drum swinging across the flight path to the bell. A real pendulum on a hinge.
        void Gantry()
        {
            var center = At(DrumDistance, BellAim, DrumHeight);
            var frame = Group("Gantry", Root, new Vector3(center.x, 0, center.z), Quaternion.Euler(0, BellAim, 0));
            const float rope = 6, span = 5.6f;
            float axle = DrumHeight + rope;
            var shapes = new LessonShapes();
            for (int side = -1; side <= 1; side += 2)
            {
                float x = span * side;
                Rock(shapes, new Vector3(x, Water - .2f, 0), new Vector3(1.3f, .9f, 1.3f), Cliff);
                Round(shapes, new Vector3(x, Water, 0), new Vector3(x, axle + .4f, 0), .3f, .2f, 8, Paint(Timber));
                Beam(shapes, new Vector3(x, Water + .3f, -2.2f), new Vector3(x, 5, 0), .2f, Grain(Timber));
                Beam(shapes, new Vector3(x, Water + .3f, 2.2f), new Vector3(x, 5, 0), .2f, Grain(Timber));
                Beam(shapes, new Vector3(x, axle - 1.8f, 0), new Vector3(x - 1.8f * side, axle, 0), .16f, Grain(Plank));
                Flag(frame, new Vector3(x, axle + .4f, 0), Red);
                Block(frame, new Vector3(x, (axle + Water) / 2, 0), new Vector3(.55f, axle - Water, .55f));
            }
            Beam(shapes, new Vector3(-span - .3f, axle, 0), new Vector3(span + .3f, axle, 0), .34f, Paint(Timber));
            Show(shapes, "Gantry mesh", frame);

            var drum = Group("Swinging drum", frame, new Vector3(0, DrumHeight, 0), Quaternion.identity);
            var body = new LessonShapes();
            Vector3 Along(float z) => new Vector3(0, 0, z);
            Round(body, Along(-1.1f), Along(1.1f), .62f, .62f, 12, Paint(Timber, 1.15f));
            foreach (float z in new[] { -.95f, 0, .95f })
                Round(body, Along(z - .09f), Along(z + .09f), .66f, .66f, 12, Paint(Iron));
            for (int end = -1; end <= 1; end += 2)
            {
                Round(body, Along(1.1f * end), Along(1.14f * end), .4f, .4f, 12, Paint(Red));
                Beam(body, new Vector3(0, .5f, .8f * end), new Vector3(0, rope, .15f * end), .06f, Paint(Rope));
            }
            Show(body, "Drum mesh", drum);
            var box = drum.gameObject.AddComponent<BoxCollider>();
            box.size = new Vector3(1.15f, 1.15f, 2.25f);
            Drum = drum.gameObject.AddComponent<Rigidbody>();
            Drum.mass = 260;
            Drum.linearDamping = 0;
            Drum.angularDamping = 0;
            Drum.sleepThreshold = 0;
            Hinge(Drum, null, new Vector3(0, rope, 0), Vector3.forward);
        }

        // ---- Depth ------------------------------------------------------------------------

        void Backdrop()
        {
            var shapes = new LessonShapes();
            var stacks = new[]
            {
                new Vector4(-9.5f, 25, 1.6f, 1.6f), new Vector4(10.5f, 31, 2.2f, 4.5f), new Vector4(-10, 36, 2.6f, 6),
                new Vector4(8.5f, 43, 1.8f, 1), new Vector4(-7, 47, 2.4f, 2.5f), new Vector4(12.5f, 22, 1.4f, .2f)
            };
            foreach (var s in stacks)
            {
                var item = Group("Rock stack", Root, new Vector3(s.x, 0, s.y), Quaternion.identity);
                var rock = new LessonShapes();
                Stack(rock, s.z, s.w);
                for (int i = 0; i < 4; i++)
                    Fir(rock, new Vector3(Rand(-.7f, .7f) * s.z, s.w - .2f, Rand(-.7f, .7f) * s.z), Rand(1.8f, 4.2f));
                Show(rock, "Stack mesh", item);
            }
            // Driftwood and a line of buoys.
            for (int i = 0; i < 16; i++)
            {
                var at = new Vector3(Rand(-9, 9), Water + .03f, Rand(17, 44));
                var reach = new Vector3(Rand(-.8f, .8f), 0, Rand(-.4f, .4f));
                Round(shapes, at - reach, at + reach, .13f, .11f, 7, Grain(Timber));
            }
            for (int i = 0; i < 9; i++)
            {
                var at = new Vector3(-8 + i * 2, Water + .1f, 52);
                Round(shapes, at, at + Vector3.up * .5f, .3f, .08f, 8, Paint(i % 2 == 0 ? Red : Cream));
            }
            Show(shapes, "Water details", Root);
        }
    }
}
