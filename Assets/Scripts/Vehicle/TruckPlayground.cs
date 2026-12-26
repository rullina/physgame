using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Meadow.Vehicle
{
    /// <summary>
    /// A snowy test ground built at runtime: gentle hills, a test hill, a ramp, crates, posts and trees.
    /// Used by Physgame > Test drive the truck. Also works when added to an empty scene by hand.
    /// </summary>
    public sealed class TruckPlayground : MonoBehaviour
    {
        const float Half = 100, Cell = 2;

        static readonly Color Snow = new Color(.87f, .89f, .97f), Rut = new Color(.55f, .6f, .78f),
            Drift = new Color(.95f, .9f, .93f), Peak = new Color(.8f, .83f, .96f),
            Pine = new Color(.12f, .42f, .27f), Larch = new Color(.93f, .55f, .15f), Trunk = new Color(.45f, .24f, .14f),
            Crate = new Color(.85f, .55f, .16f), Band = new Color(.55f, .3f, .1f), Post = new Color(.55f, .23f, .12f),
            Teal = new Color(.1f, .56f, .55f), Sky = new Color(.7f, .77f, .95f);

        TruckController truck;
        System.Random random;

        /// <summary>Ground height. Flat around the start and along the lane to the ramp.</summary>
        public static float Height(float x, float z)
        {
            float hills = 1.3f * Mathf.Sin(x * .07f + 1.3f) * Mathf.Cos(z * .055f) +
                          .6f * Mathf.Sin(x * .13f + z * .11f) + .3f * Mathf.Sin(z * .19f - x * .05f);
            float pad = Ease(12, 28, Mathf.Sqrt(x * x + z * z));
            var lane = new Vector2(x, z - Mathf.Clamp(z, 0, 65));
            float height = hills * pad * Ease(7, 18, lane.magnitude);
            // A round test hill to the left, about 21 degrees at its steepest.
            float away = Mathf.Sqrt((x + 40) * (x + 40) + (z - 25) * (z - 25));
            if (away < 20) height += 2.5f * (1 + Mathf.Cos(Mathf.PI * away / 20));
            // Raised edge of the world.
            return height + 22 * Ease(76, 100, Mathf.Sqrt(x * x + z * z));
        }

        static float Ease(float from, float to, float value)
        {
            float t = Mathf.Clamp01((value - from) / (to - from));
            return t * t * (3 - 2 * t);
        }

        void Awake()
        {
            random = new System.Random(7);
            Light();
            Ground();
            Ramp(new Vector3(0, 0, 28), 6, 8, 1.6f);
            Props();
            Forest();
        }

        void Start()
        {
            truck = FindAnyObjectByType<TruckController>();
            if (!truck) truck = new GameObject("Truck").AddComponent<TruckController>();
            var car = truck.transform;
            // Cargo that slides when braking.
            foreach (var spot in new[] { new Vector3(-.4f, 1.36f, -1.1f), new Vector3(.4f, 1.36f, -1.3f),
                         new Vector3(-.1f, 1.36f, -1.75f) })
                Box("Cargo", car.TransformPoint(spot), car.rotation, .48f, 18);
        }

        void Light()
        {
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.transform.SetParent(transform, false);
            sun.transform.rotation = Quaternion.Euler(28, -38, 0);
            sun.type = LightType.Directional;
            sun.color = new Color(1, .87f, .7f);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.5f, .6f, .9f);
            RenderSettings.ambientEquatorColor = new Color(.55f, .55f, .75f);
            RenderSettings.ambientGroundColor = new Color(.4f, .36f, .5f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Sky;
            RenderSettings.fogStartDistance = 70;
            RenderSettings.fogEndDistance = 260;

            var eye = Camera.main;
            if (!eye)
            {
                var item = new GameObject("Main Camera") { tag = "MainCamera" };
                eye = item.AddComponent<Camera>();
                item.AddComponent<AudioListener>();
                item.transform.position = new Vector3(0, 4, -9);
            }
            eye.clearFlags = CameraClearFlags.SolidColor;
            eye.backgroundColor = Sky;
        }

        void Ground()
        {
            int cells = Mathf.RoundToInt(2 * Half / Cell);
            var shared = new List<Vector3>();
            var solid = new List<int>();
            for (int j = 0; j <= cells; j++)
                for (int i = 0; i <= cells; i++)
                {
                    float x = -Half + i * Cell, z = -Half + j * Cell;
                    shared.Add(new Vector3(x, Height(x, z), z));
                }
            var points = new[] { new List<Vector3>(), new List<Vector3>() };
            var faces = new[] { new List<int>(), new List<int>() };
            for (int j = 0; j < cells; j++)
                for (int i = 0; i < cells; i++)
                {
                    int a = j * (cells + 1) + i, b = a + cells + 1, c = b + 1, d = a + 1;
                    solid.AddRange(new[] { a, b, c, a, c, d });
                    int tone = Mathf.PerlinNoise(i * .11f + 3, j * .11f + 9) > .56f ? 1 : 0;
                    TruckShapes.Triangle(points[tone], faces[tone], shared[a], shared[b], shared[c]);
                    TruckShapes.Triangle(points[tone], faces[tone], shared[a], shared[c], shared[d]);
                }
            var ground = TruckShapes.Part(transform, "Ground", TruckShapes.Finish("Snow", points[0], faces[0]), Snow,
                Vector3.zero);
            TruckShapes.Part(transform, "Drifts", TruckShapes.Finish("Drifts", points[1], faces[1]), Drift, Vector3.zero);
            var shape = new Mesh { name = "Ground shape", indexFormat = IndexFormat.UInt32 };
            shape.SetVertices(shared);
            shape.SetTriangles(solid, 0);
            ground.AddComponent<MeshCollider>().sharedMesh = shape;

            // Two old tracks along the flat lane.
            for (int side = -1; side <= 1; side += 2)
                for (int z = -10; z < 64; z += 2)
                    TruckShapes.Part(transform, "Track", TruckShapes.Box(new Vector3(.42f, .02f, 2.05f)), Rut,
                        new Vector3(.88f * side, .006f, z));
        }

        void Ramp(Vector3 foot, float width, float length, float height)
        {
            var points = new List<Vector3>();
            var faces = new List<int>();
            Vector3 a = new Vector3(-width / 2, 0, 0), b = new Vector3(width / 2, 0, 0);
            Vector3 c = new Vector3(-width / 2, height, length), d = new Vector3(width / 2, height, length);
            Vector3 e = new Vector3(-width / 2, 0, length), f = new Vector3(width / 2, 0, length);
            TruckShapes.Quad(points, faces, a, c, d, b); // Deck.
            TruckShapes.Quad(points, faces, e, f, d, c); // Back.
            TruckShapes.Triangle(points, faces, a, e, c);
            TruckShapes.Triangle(points, faces, b, d, f);
            var mesh = TruckShapes.Finish("Ramp", points, faces);
            var ramp = TruckShapes.Part(transform, "Ramp", mesh, new Color(.68f, .38f, .15f), foot);
            ramp.AddComponent<MeshCollider>().sharedMesh = mesh;
            var tilt = Quaternion.Euler(-Mathf.Atan2(height, length) * Mathf.Rad2Deg, 0, 0);
            for (float z = .8f; z < length; z += 1.2f)
                TruckShapes.Part(ramp.transform, "Plank line", TruckShapes.Box(new Vector3(width, .03f, .12f)), Band,
                    new Vector3(0, height * z / length, z), tilt);
        }

        void Props()
        {
            // A stack and a few loose crates beside the lane.
            for (int i = 0; i < 3; i++)
                Box("Crate", new Vector3(-5 + i * .9f, .42f, 14), Quaternion.identity, .8f, 25);
            for (int i = 0; i < 2; i++)
                Box("Crate", new Vector3(-4.55f + i * .9f, 1.24f, 14), Quaternion.identity, .8f, 25);
            Box("Crate", new Vector3(5, .42f, 9), Quaternion.Euler(0, 24, 0), .8f, 25);
            Box("Crate", new Vector3(1.5f, .42f, 52), Quaternion.Euler(0, 40, 0), .8f, 25);

            for (int z = -6; z <= 60; z += 6)
                foreach (float x in new[] { -8f, 8f })
                {
                    var post = Body("Post", new Vector3(x, Height(x, z) + .56f, z), Quaternion.identity, 9);
                    TruckShapes.Part(post.transform, "Wood", TruckShapes.Box(new Vector3(.16f, 1.1f, .16f)), Post,
                        Vector3.zero);
                    TruckShapes.Part(post.transform, "Cap", TruckShapes.Box(new Vector3(.2f, .08f, .2f)), Snow,
                        Vector3.up * .58f);
                    post.AddComponent<BoxCollider>().size = new Vector3(.16f, 1.1f, .16f);
                }

            var mail = Body("Mailbox", new Vector3(4.5f, .56f, 17), Quaternion.identity, 14);
            TruckShapes.Part(mail.transform, "Stem", TruckShapes.Box(new Vector3(.14f, 1.1f, .14f)), Post, Vector3.zero);
            TruckShapes.Part(mail.transform, "Box", TruckShapes.Box(new Vector3(.7f, .42f, .46f)), Teal, Vector3.up * .76f);
            TruckShapes.Part(mail.transform, "Lid", TruckShapes.Box(new Vector3(.8f, .1f, .56f)), Snow, Vector3.up * 1.02f);
            mail.AddComponent<BoxCollider>().size = new Vector3(.14f, 1.1f, .14f);
            var bin = mail.AddComponent<BoxCollider>();
            bin.center = Vector3.up * .76f;
            bin.size = new Vector3(.7f, .42f, .46f);
        }

        GameObject Body(string name, Vector3 position, Quaternion rotation, float mass)
        {
            var item = new GameObject(name);
            item.transform.SetPositionAndRotation(position, rotation);
            var body = item.AddComponent<Rigidbody>();
            body.mass = mass;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            return item;
        }

        void Box(string name, Vector3 position, Quaternion rotation, float size, float mass)
        {
            var crate = Body(name, position, rotation, mass);
            TruckShapes.Part(crate.transform, "Wood", TruckShapes.Box(Vector3.one * size), Crate, Vector3.zero);
            for (int side = -1; side <= 1; side += 2)
                TruckShapes.Part(crate.transform, "Band", TruckShapes.Box(new Vector3(size * 1.02f, size * .12f, size * 1.02f)),
                    Band, Vector3.up * (size * .32f * side));
            crate.AddComponent<BoxCollider>().size = Vector3.one * size;
        }

        void Forest()
        {
            var trees = new GameObject("Trees").transform;
            trees.SetParent(transform, false);
            var cone = TruckShapes.Cone(1, 1, 8);
            var stem = TruckShapes.Box(new Vector3(.3f, 1.2f, .3f));
            int planted = 0;
            for (int tries = 0; tries < 2000 && planted < 150; tries++)
            {
                float x = Between(-90, 90), z = Between(-90, 90);
                if (Mathf.Sqrt(x * x + z * z) < 22 || (Mathf.Abs(x) < 16 && z > -10 && z < 75)) continue;
                if ((x + 40) * (x + 40) + (z - 25) * (z - 25) < 26 * 26) continue;
                planted++;
                var tree = new GameObject("Tree").transform;
                tree.SetParent(trees, false);
                tree.localPosition = new Vector3(x, Height(x, z) - .1f, z);
                float size = Between(.7f, 1.5f);
                tree.localScale = Vector3.one * size;
                var leaves = planted % 4 == 0 ? Larch : Pine;
                TruckShapes.Part(tree, "Trunk", stem, Trunk, Vector3.up * .5f);
                for (int tier = 0; tier < 3; tier++)
                {
                    var layer = TruckShapes.Part(tree, "Needles", cone, leaves, Vector3.up * (.8f + tier * .85f));
                    layer.transform.localScale = new Vector3(1.5f - tier * .36f, 1.5f, 1.5f - tier * .36f);
                }
                var cap = TruckShapes.Part(tree, "Snow", cone, Snow, Vector3.up * 3.35f);
                cap.transform.localScale = new Vector3(.34f, .7f, .34f);
                var trunk = tree.gameObject.AddComponent<CapsuleCollider>();
                trunk.center = Vector3.up * 1.2f;
                trunk.radius = .35f;
                trunk.height = 3;
            }

            var mountain = TruckShapes.Cone(1, 1, 7);
            for (int i = 0; i < 18; i++)
            {
                float angle = i * 20 + Between(-6, 6), far = Between(150, 200);
                var peak = TruckShapes.Part(transform, "Mountain", mountain, i % 3 == 0 ? Peak : Snow,
                    Quaternion.Euler(0, angle, 0) * Vector3.forward * far, Quaternion.Euler(0, Between(0, 50), 0));
                peak.transform.localScale = new Vector3(Between(35, 60), Between(30, 70), Between(35, 60));
            }
        }

        float Between(float low, float high) => low + (float)random.NextDouble() * (high - low);
    }
}
