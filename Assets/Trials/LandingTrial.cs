#if PHYSGAME_TRIALS
using System.Collections.Generic;
using Meadow.Movement;
using Meadow.Ui;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Physgame.Trials
{
    // Bounce runs at 150. It owns the rubber, kick, controls, recall and bottom HUD.
    [DefaultExecutionOrder(170), DisallowMultipleComponent]
    public sealed class LandingTrial : MonoBehaviour
    {
        const float Rim = .68f, Bull = .27f;
        static readonly Color Coral = new Color32(255, 110, 75, 255);
        static readonly Color Blue = new Color32(77, 212, 255, 255);
        static readonly Color Shell = new Color32(255, 246, 209, 255);
        static readonly Color Ink = new Color32(32, 45, 68, 255);

        sealed class Nest
        {
            public Vector3 center, perch;
            public Transform hen, stamp;
            public float reaction;
            public int points;
            public string label;
        }

        readonly Nest[] nests = { new Nest(), new Nest() };
        readonly List<Mesh> meshes = new List<Mesh>();
        BounceTrial bounce;
        Collider ground;
        Material paint;
        OrbitCamera orbit;
        ExplorerRagdoll hero;
        Rigidbody ball;
        ContactListener listener;
        Transform course;
        float radius, release, elapsed, previousY;
        bool airborne, kicked, contacted, ownBounce;
        int landed, best;
        string message;

        void Awake()
        {
            if (!TryGetComponent(out bounce))
            {
                bounce = gameObject.AddComponent<BounceTrial>();
                ownBounce = true;
            }
        }

        void Start()
        {
            ground = GameObject.Find("Pasture")?.GetComponent<Collider>();
            hero = FindAnyObjectByType<ExplorerRagdoll>();
            orbit = FindAnyObjectByType<OrbitCamera>();
            if (!ground || !hero || !orbit || !bounce || !bounce.enabled)
            {
                Debug.LogError("LandingTrial needs Bounce and a running Meadow movement test.");
                enabled = false;
                return;
            }

            paint = ground.GetComponent<MeshRenderer>().sharedMaterial;
            course = new GameObject("Chicken run").transform;
            course.SetParent(transform, false);
            BuildNest(0, 2.45f, Coral);
            BuildNest(1, 3.92f, Blue);
            ResetShot();
            Bind();
        }

        void Bind()
        {
            var item = GameObject.Find("Meadow ball");
            if (!item) return; // A blocked recall can leave the ball inactive for several frames.
            ball = item.GetComponent<Rigidbody>();
            radius = item.GetComponent<SphereCollider>().radius;
            listener = item.AddComponent<ContactListener>();
            listener.owner = this;
        }

        sealed class ContactListener : MonoBehaviour
        {
            public LandingTrial owner;
            // Bounce disables and re-enables the same object even on a same-frame recall.
            void OnDisable() { if (owner && owner.isActiveAndEnabled) owner.ResetShot(); }
            void OnCollisionEnter(Collision hit)
            {
                if (owner && owner.isActiveAndEnabled) owner.Contact(hit);
            }
        }

        void ResetShot()
        {
            release = elapsed = previousY = 0;
            kicked = contacted = airborne = false;
            landed = 0;
            message = "Land in order";
            for (int i = 0; i < 2; i++)
            {
                var nest = nests[i];
                nest.reaction = 0;
                nest.points = 0;
                nest.label = i == 0 ? "1st   +1" : "2nd   +2";
                if (nest.stamp) nest.stamp.gameObject.SetActive(false);
            }
        }

        void Update()
        {
            if (!bounce || !bounce.isActiveAndEnabled || !hero || !orbit)
            {
                enabled = false;
                return;
            }
            if (!ball) Bind();
            if (!ball) return;
            if (orbit.Subject == ball.transform)
            {
                // Frame the two nests at the tee, including after a stock reset.
                orbit.Subject = course;
                orbit.Distance = 5.65f;
                orbit.Snap(24, 25);
            }
            if (ball.gameObject.activeSelf &&
                (Keyboard.current?.gKey.wasReleasedThisFrame == true ||
                 Gamepad.current?.rightShoulder.wasReleasedThisFrame == true))
                release = .22f;
            for (int i = 0; i < 2; i++) React(nests[i], i);
        }

        void FixedUpdate()
        {
            if (!ball || !ball.gameObject.activeSelf || !hero) return;
            var v = ball.linearVelocity;
            // Require a velocity gain after release. Ignore a falling ball rebounding on recall.
            if (release > 0 && (!contacted || previousY >= -.4f) && v.y > .7f && v.y - previousY > .95f &&
                (ball.position - hero.Feet).sqrMagnitude < 4.5f)
            {
                ResetShot();
                kicked = true;
                message = "First bounce";
            }
            release = Mathf.Max(0, release - Time.fixedDeltaTime);
            previousY = v.y;
            contacted = false;
            if (!kicked) return;

            elapsed += Time.fixedDeltaTime;
            // Demand a new flight between contacts. Mesh seams and rolling cannot score twice.
            if (!airborne && ground.Raycast(new Ray(ball.position, Vector3.down), out var turf, 32))
                airborne = turf.distance * turf.normal.y > radius + .012f &&
                    Vector3.Dot(v, turf.normal) > .12f;
            if (elapsed > 4f || (!airborne && elapsed > .35f))
            {
                message = landed == 1 ? "No second hop" : "Try again";
                kicked = false;
            }
        }

        void Contact(Collision hit)
        {
            contacted = true;
            if (!kicked || !airborne || hit.collider != ground) return;
            for (int i = 0; i < hit.contactCount; i++)
            {
                var c = hit.GetContact(i);
                if (c.normal.y < .65f || Mathf.Abs(Vector3.Dot(hit.relativeVelocity, c.normal)) < .18f) continue;
                Score(c.point, c.normal);
                return;
            }
        }

        static int Points(int index, float dx, float dz)
        {
            float squared = dx * dx + dz * dz;
            if (squared > Rim * Rim) return 0;
            return index + 1 + (squared <= Bull * Bull ? 1 : 0);
        }

        void Score(Vector3 point, Vector3 normal)
        {
            int index = landed++;
            airborne = false;
            elapsed = 0;
            var nest = nests[index];
            var delta = point - nest.center;
            nest.points = Points(index, delta.x, delta.z);
            string which = index == 0 ? "1st" : "2nd";
            if (nest.points > 0)
                nest.label = which + (nest.points > index + 1 ? " bull +" : " hit +") + nest.points;
            else
                nest.label = which + (Mathf.Abs(delta.z) > Mathf.Abs(delta.x)
                    ? " wide" : delta.x < 0 ? " short" : " long");
            nest.stamp.SetPositionAndRotation(point + normal * .049f,
                Quaternion.FromToRotation(Vector3.up, normal));
            nest.stamp.gameObject.SetActive(true);
            nest.reaction = 1;

            int total = nests[0].points + nests[1].points;
            best = Mathf.Max(best, total);
            kicked = landed == 1;
            message = kicked ? "Second bounce" : total == 5 ? "Double yolk!" :
                nests[0].points * nests[1].points > 0 ? "Both nests!" :
                total > 0 ? "One nest" : "Both missed";
#if TRIAL_CHECK
            Debug.Log($"[Landing] #{landed} grass {point:F3} {nest.label} total={total} best={best}");
#endif
        }

        static void React(Nest nest, int i)
        {
            float t = 1 - nest.reaction;
            float hop = Mathf.Max(0, 4 * t * (1 - t));
            bool scored = nest.points > 0;
            float height = scored ? (i + 1 == nest.points ? .68f : 1.08f) : 0;
            float roll = scored ? (i == 0 ? -360 : 360) * Mathf.SmoothStep(0, 1, t) : -17 * hop;
            nest.hen.SetPositionAndRotation(nest.perch + Vector3.up * (height * hop),
                Quaternion.Euler(0, 24, roll));
            float stretch = 1 + (scored ? .13f * Mathf.Sin(4 * Mathf.PI * t) : -.34f * hop);
            nest.hen.localScale = new Vector3(1 / Mathf.Sqrt(stretch), stretch, 1);
            nest.reaction = Mathf.Max(0, nest.reaction - Time.deltaTime / (scored ? .74f : .38f));
        }

        void OnGUI()
        {
            if (!course || !hero || Event.current.type != EventType.Repaint) return;
            MeadowUi.Begin(out float w, out _);
            float x = (w - 498) * .5f;
            MeadowUi.Plate(new Rect(x, 14, 498, 67));
            var align = TextAnchor.MiddleCenter;
            MeadowUi.Head(new Rect(x, 15, 136, 36), nests[0].label, 24, Coral, align);
            MeadowUi.Head(new Rect(x + 136, 15, 154, 36), nests[1].label, 24, Blue, align);
            int total = nests[0].points + nests[1].points;
            MeadowUi.Head(new Rect(x + 290, 15, 208, 36),
                $"SCORE  {total}/5      BEST  {best}", 22, MeadowUi.Paper, align);
            MeadowUi.Text(new Rect(x, 48, 498, 26),
                message + "      Center +1      1  Restart at the tee", 17, MeadowUi.Paper, align);
        }

        void OnDestroy()
        {
            if (listener) Destroy(listener);
            if (orbit && course && orbit.Subject == course && ball) orbit.Subject = ball.transform;
            if (course) Destroy(course.gameObject);
            foreach (var mesh in meshes) Destroy(mesh);
            if (ownBounce && bounce) Destroy(bounce);
        }

        Vector3 Turf(float x, float z)
        {
            var ray = new Ray(new Vector3(x, 20, z), Vector3.down);
            return ground.Raycast(ray, out var hit, 40) ? hit.point : new Vector3(x, 0, z);
        }

        // All visuals share Meadow's vertex-color shader. No trigger or solid shapes.
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<int> indices = new List<int>();
        readonly List<Color> colors = new List<Color>();

        void Triangle(Vector3 a, Vector3 b, Vector3 c, Color tint)
        {
            int k = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c);
            indices.Add(k); indices.Add(k + 1); indices.Add(k + 2);
            var dye = tint.linear;
            colors.Add(dye); colors.Add(dye); colors.Add(dye);
        }

        Transform Finish(string label, Vector3 position, bool shadow = false)
        {
            var mesh = new Mesh { name = label };
            meshes.Add(mesh);
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            vertices.Clear(); colors.Clear(); indices.Clear();
            var obj = new GameObject(label);
            obj.transform.SetParent(course, false);
            obj.transform.position = position;
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = paint;
            if (!shadow) renderer.shadowCastingMode = ShadowCastingMode.Off;
            return obj.transform;
        }

        void BuildNest(int i, float x, Color tint)
        {
            var nest = nests[i];
            nest.center = Turf(x, .2f);
            if (i == 0) course.position = nest.center;

            // Sample both edges of each stripe against the uneven grass.
            const int count = 40;
            Vector3 Edge(int step, float distance)
            {
                float a = step * (Mathf.PI * 2 / count);
                float dx = Mathf.Sin(a) * distance, dz = Mathf.Cos(a) * distance;
                return Turf(x + dx, .2f + dz) - nest.center + Vector3.up * .021f;
            }
            void Stripe(float inner, float outer, Color color, bool striped = false)
            {
                var a = Edge(0, inner);
                var b = Edge(0, outer);
                for (int j = 1; j <= count; j++)
                {
                    var c = Edge(j, inner);
                    var d = Edge(j, outer);
                    var dye = striped && j % 4 == 0 ? Shell : color;
                    Triangle(a, b, d, dye);
                    if (inner > 0) Triangle(a, d, c, dye);
                    a = c;
                    b = d;
                }
            }
            Stripe(.64f, Rim, Ink);
            Stripe(.51f, .64f, tint, true);
            Stripe(.48f, .51f, Shell);
            Stripe(.21f, Bull, Shell);
            Stripe(0, .21f, tint);
            Finish("Nest " + (i + 1), nest.center);

            // Match the HUD colors. One or two white dots identify the actual impact.
            Egg(new Vector3(0, 0, 0), .154f, .018f, .154f, Ink);
            for (int j = 0; j <= i; j++)
                Egg(new Vector3((j - i * .5f) * .122f, .019f, 0), .054f, .012f, .054f, Shell);
            nest.stamp = Finish("Landing " + (i + 1), nest.center);
            nest.perch = Turf(x, 1.16f) + Vector3.up * .27f;
            Hen(tint, i);
            nest.hen = Finish("Nest guard " + (i + 1), nest.perch, true);
            React(nest, i);
        }

        // Faceted egg, with a plump belly and a slightly narrower crown.
        void Egg(Vector3 center, float width, float height, float depth, Color color)
        {
            Vector3 P(int j, int k)
            {
                float a = j * Mathf.PI / 4, b = k * Mathf.PI / 4;
                float r = Mathf.Cos(b) * (1 - .13f * Mathf.Sin(b));
                return center + new Vector3(width * r * Mathf.Sin(a), height * Mathf.Sin(b),
                    depth * r * Mathf.Cos(a));
            }
            for (int j = 0; j < 8; j++)
            for (int k = -2; k < 2; k++)
            {
                var a = P(j, k);
                var b = P(j + 1, k);
                var c = P(j + 1, k + 1);
                var d = P(j, k + 1);
                if (k > -2) Triangle(a, b, c, color);
                if (k < 1) Triangle(a, c, d, color);
            }
        }

        void Hen(Color tint, int i)
        {
            Color gold = new Color32(255, 164, 23, 255);
            Egg(Vector3.zero, .23f, .27f, .215f, Shell);
            Egg(new Vector3(0, .066f, -.205f), .076f, .047f, .11f, gold);
            for (int side = -1; side <= 1; side += 2)
            {
                Egg(new Vector3(side * .218f, -.05f, .02f), .08f, .126f, .133f, tint);
                Egg(new Vector3(side * .092f, .115f, -.161f), .031f, .042f, .024f, Ink);
                Egg(new Vector3(side * .102f, -.227f, -.084f), .071f, .041f, .102f, gold);
            }
            for (int j = 0; j <= i; j++)
                Egg(new Vector3((j - i * .5f) * .131f, .263f, 0), .077f, .108f, .074f, tint);
        }
    }
}

#endif
