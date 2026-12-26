#if PHYSGAME_TRIALS
using System.Collections.Generic;
using Meadow.Demo;
using Meadow.Movement;
using Meadow.Ui;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Physgame.Trials
{
    [DefaultExecutionOrder(160)]
    public sealed class TetherTrial : MonoBehaviour
    {
        const float Spring = 146f, Damper = 24f, Cap = 190f;
        const float Short = 1.15f, Long = 4.5f, ReelSpeed = 2.85f;
        const int Sides = 8, Links = 36;
        const int Ink = 0x173852, White = 0xFFF2CC, Gold = 0xFFB424, Red = 0xEF5523;
        const int Mint = 0x3CE3C1, Blue = 0x368ACA;
        static readonly Color Aqua = new Color(.36f, 1f, .86f);

        sealed class Gate
        {
            public readonly float left, right, z;
            public readonly Mesh[] stripes = new Mesh[3];
            public MeshFilter stripe;
            public Gate(float a, float b, float depth) { left = a; right = b; z = depth; }
        }
        readonly Gate[] gates =
        {
            new Gate(-1.55f, 1.55f, 0),
            new Gate(.04f, 2.31f, 4.25f),
            new Gate(-2.95f, -.35f, 9.1f)
        };
        readonly Rigidbody[] ducks = new Rigidbody[6];
        readonly Vector3[] starts = new Vector3[6];
        readonly Quaternion[] rotations = new Quaternion[6];
        readonly bool[] down = new bool[6];
        readonly List<Mesh> meshes = new List<Mesh>();
        readonly List<GameObject> hidden = new List<GameObject>();
        readonly Vector3[] cable = new Vector3[(Links + 1) * Sides];
        readonly Color[] dyes = new Color[(Links + 1) * Sides];
        readonly Vector3[] normals = new Vector3[(Links + 1) * Sides];
        BoxDemo demo;
        ExplorerRagdoll hero;
        OrbitCamera orbit;
        Rigidbody box, torso;
        Collider ground;
        Material daylight;
        Transform course, focus;
        Mesh line;
        Mesh[] birds;
        Vector3 previous;
        bool help = true, running, active;
        float reel, rest, elapsed, best, missedUntil;
        int cleared, standing;

        public float Extension { get; private set; }
        public float Tension { get; private set; }
        public float PeakExtension { get; private set; }
        public float PeakTension { get; private set; }
        public int GatesCleared => cleared;

        void Start()
        {
            hero = FindAnyObjectByType<ExplorerRagdoll>();
            orbit = FindAnyObjectByType<OrbitCamera>();
            demo = FindAnyObjectByType<BoxDemo>();
            if (hero) torso = hero.transform.Find("Torso")?.GetComponent<Rigidbody>();
            ground = GameObject.Find("Pasture")?.GetComponent<Collider>();
            if (!torso || !orbit || !ground || !demo || !demo.Box)
            {
                Debug.LogError("Tether needs Meadow's explorer, pasture, orbit camera and crate.");
                enabled = false;
                return;
            }
            box = demo.Box;
            daylight = ground.GetComponent<MeshRenderer>().sharedMaterial;
            course = new GameObject("Duck run").transform;
            focus = new GameObject("Tow camera anchor").transform;
            focus.SetParent(box.transform, false);
            BuildCourse();
            Begin();
        }

        void OnEnable() { if (course) Begin(); }

        void Begin()
        {
            course.gameObject.SetActive(true);
            // Native arrows assume every external force is known to BoxDemo.
            demo.enabled = false;
            foreach (Transform child in demo.transform)
                if (child != box.transform && child.gameObject.activeSelf)
                {
                    child.gameObject.SetActive(false);
                    hidden.Add(child.gameObject);
                }
            active = true;
            ResetRun();
        }

        Vector3 Floor(float x, float z)
        {
            return ground.Raycast(new Ray(new Vector3(x, 20, z), Vector3.down), out var hit, 40)
                ? hit.point : new Vector3(x, 0, z);
        }

        static void Place(Rigidbody body, Vector3 p, Quaternion rotation)
        {
            body.position = p;
            body.rotation = rotation;
            body.transform.SetPositionAndRotation(p, rotation);
            body.linearVelocity = body.angularVelocity = Vector3.zero;
            body.WakeUp();
        }

        void ResetRun()
        {
            demo.Place(0);
            hero.Teleport(Floor(.91f, -2.92f), 0);
            var spawn = Floor(-1.32f, -4.85f);
            float top = spawn.y;
            for (int a = -1; a <= 1; a++)
            for (int b = -1; b <= 1; b++)
                top = Mathf.Max(top, Floor(spawn.x + a * .35f, spawn.z + b * .35f).y);
            spawn.y = top + .36f;
            Place(box, spawn, Quaternion.identity);
            previous = spawn;
            for (int i = 0; i < ducks.Length; i++)
            {
                Place(ducks[i], starts[i], rotations[i]);
                down[i] = false;
            }
            Physics.SyncTransforms();
            orbit.Subject = focus;
            orbit.Snap(0, 22);
            orbit.Distance = 5.55f;
            hero.Wish = Vector3.zero;
            standing = ducks.Length;
            running = false;
            rest = 3.12f;
            cleared = 0;
            elapsed = missedUntil = reel = 0;
            Extension = Tension = PeakExtension = PeakTension = 0;
            PaintGates();
        }

        void Update()
        {
            if (!active) return;
            var k = Keyboard.current;
            var pad = Gamepad.current;
            if (k != null && k.hKey.wasPressedThisFrame) help = !help;
            var p = box.position;
            // Native R, spot selection, controller reset and a fall all call BoxDemo.Place.
            if (orbit.Subject == box.transform || p.y < -2.8f || Mathf.Abs(p.x) > 18.5f ||
                p.z < -13.5f || p.z > 17 || (box.position - torso.position).sqrMagnitude > 121)
            {
                ResetRun();
                return;
            }
            bool shorten = (k != null && k.jKey.isPressed) || (pad != null && pad.rightShoulder.isPressed);
            bool lengthen = (k != null && k.kKey.isPressed) || (pad != null && pad.leftShoulder.isPressed);
            reel = (lengthen ? 1 : 0) - (shorten ? 1 : 0);
        }

        void OnApplicationFocus(bool focused) { if (!focused) reel = 0; }

        void FixedUpdate()
        {
            if (!active || !box || !torso) return;
            float dt = Time.fixedDeltaTime;
            var pos = box.worldCenterOfMass;
            var span = torso.worldCenterOfMass - pos;
            float length = span.magnitude;
            var axis = span.normalized;
            float old = rest;
            rest = Mathf.Clamp(rest + reel * ReelSpeed * dt, Short, Long);
            float stretchRate = Vector3.Dot(torso.linearVelocity - box.linearVelocity, axis) - (rest - old) / dt;
            Extension = Mathf.Max(0, length - rest);
            // Ease in damping over the first 12 cm to avoid an impulse when slack runs out.
            float damping = Damper * stretchRate * Mathf.Clamp01(Extension / .12f);
            Tension = Mathf.Clamp(Spring * Extension + damping, 0, Cap);
            box.AddForce(axis * Tension, ForceMode.Force);
            torso.AddForce(-axis * Tension, ForceMode.Force);

            if (cleared == gates.Length) return;
            PeakExtension = Mathf.Max(PeakExtension, Extension);
            PeakTension = Mathf.Max(PeakTension, Tension);
            running |= hero.Wish.sqrMagnitude > .01f || old != rest || Tension > 1 ||
                       (pos - new Vector3(-1.32f, pos.y, -4.85f)).sqrMagnitude > .01f;
            if (running) elapsed += dt;
            for (int i = 0; i < ducks.Length; i++)
                if (!down[i] && Vector3.Dot(ducks[i].rotation * Vector3.up, Vector3.up) < .52f)
                {
                    down[i] = true;
                    standing--;
                }

            // Interpolate the swept crossing. Either direction lets players fix a missed turn.
            var gate = gates[cleared];
            if ((pos.z >= gate.z) != (previous.z >= gate.z))
            {
                float fraction = (gate.z - previous.z) / (pos.z - previous.z);
                float x = Mathf.Lerp(previous.x, pos.x, fraction);
                if (x >= gate.left && x <= gate.right)
                {
                    cleared++;
                    missedUntil = 0;
                    PaintGates();
                    if (cleared == gates.Length && (best == 0 || elapsed < best)) best = elapsed;
                }
                else missedUntil = Time.time + 2.4f;
            }
            previous = pos;
        }

        void PaintGates()
        {
            for (int i = 0; i < gates.Length; i++)
            {
                int state = i < cleared ? 2 : i == cleared ? 1 : 0;
                gates[i].stripe.sharedMesh = gates[i].stripes[state];
                for (int d = i * 2; d < i * 2 + 2; d++)
                    ducks[d].GetComponent<MeshFilter>().sharedMesh = birds[state];
            }
        }

        void OnDisable()
        {
            if (!active) return;
            active = false;
            if (course) course.gameObject.SetActive(false);
            foreach (var obj in hidden) if (obj) obj.SetActive(true);
            hidden.Clear();
            if (gameObject.scene.isLoaded && demo && box && hero && orbit && ground)
            {
                demo.Place(0);
                demo.enabled = true;
            }
        }

        void OnDestroy()
        {
            if (course) Destroy(course.gameObject);
            if (focus) Destroy(focus.gameObject);
            foreach (var mesh in meshes) if (mesh) Destroy(mesh);
        }

        Mesh NewMesh(string label)
        {
            var mesh = new Mesh { name = label };
            meshes.Add(mesh);
            return mesh;
        }

        MeshFilter Part(string label, Mesh mesh)
        {
            var go = new GameObject(label);
            go.transform.SetParent(course, false);
            var filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = daylight;
            return filter;
        }

        static Color Dye(int rgb) => new Color((rgb >> 16) / 255f,
            ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f).linear;

        // Turned wooden pins, with a broad foot, scarf and carved bill.
        sealed class Wood
        {
            readonly List<Vector3> points = new List<Vector3>();
            readonly List<Color> colors = new List<Color>();
            readonly List<int> indices = new List<int>();

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int rgb)
            {
                int n = points.Count;
                points.Add(a); points.Add(b); points.Add(c); points.Add(d);
                var color = Dye(rgb);
                for (int i = 0; i < 4; i++) colors.Add(color);
                indices.Add(n); indices.Add(n + 1); indices.Add(n + 2);
                indices.Add(n); indices.Add(n + 2); indices.Add(n + 3);
            }

            public void Turn(float y, float r, float h, float end, int rgb, Vector3 at = default,
                float depth = 1)
            {
                Vector3 Point(int i, float top, float radius)
                {
                    float a = i * Mathf.PI / 6;
                    return at + new Vector3(Mathf.Sin(a) * radius, top, Mathf.Cos(a) * radius * depth);
                }
                for (int i = 0; i < 12; i++)
                    Quad(Point(i, y, r), Point(i + 1, y, r), Point(i + 1, h, end), Point(i, h, end), rgb);
            }

            public void Finish(Mesh mesh)
            {
                mesh.SetVertices(points);
                mesh.SetColors(colors);
                mesh.SetTriangles(indices, 0);
                mesh.RecalculateNormals();
            }
        }

        Mesh Duck(int paint)
        {
            var bird = new Wood();
            bird.Turn(0, .001f, 0, .182f, Ink);
            bird.Turn(0, .182f, .08f, .202f, Ink);
            bird.Turn(.08f, .202f, .13f, .195f, White);
            bird.Turn(.13f, .195f, .30f, .23f, paint);
            bird.Turn(.30f, .23f, .42f, .214f, paint);
            bird.Turn(.42f, .214f, .59f, .116f, paint);
            bird.Turn(.59f, .116f, .65f, .116f, White);
            bird.Turn(.65f, .116f, .68f, .16f, Ink);
            bird.Turn(.68f, .16f, .75f, .15f, Red);
            bird.Turn(.75f, .15f, .81f, .205f, Gold);
            bird.Turn(.81f, .205f, .96f, .217f, Gold);
            bird.Turn(.96f, .217f, 1.06f, .17f, Gold);
            bird.Turn(1.06f, .17f, 1.10f, .11f, Gold);
            bird.Turn(1.10f, .11f, 1.12f, .001f, Gold);
            var bill = Vector3.forward * .212f;
            bird.Turn(.813f, .001f, .841f, .119f, 0xCE411C, bill, 1.21f);
            bird.Turn(.841f, .119f, .873f, .124f, Red, bill, 1.21f);
            bird.Turn(.873f, .124f, .91f, .002f, 0xFF7830, bill, 1.21f);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                var eye = new Vector3(sign * .129f, 0, .157f);
                bird.Turn(.899f, .001f, .951f, .039f, Ink, eye);
                bird.Turn(.951f, .039f, .996f, .001f, Ink, eye);
                var glint = eye + new Vector3(sign * .014f, 0, .026f);
                bird.Turn(.947f, .011f, .968f, .009f, White, glint);
            }
            var mesh = NewMesh("Painted duck");
            bird.Finish(mesh);
            return mesh;
        }

        Mesh Stripe(Gate gate, int color)
        {
            var wood = new Wood();
            Vector3 At(int i, int row)
            {
                float x = Mathf.Lerp(gate.left, gate.right, i / 14f);
                return Floor(x, gate.z + (row - 1) * .145f) + Vector3.up * .019f;
            }
            for (int i = 0; i < 14; i++)
            for (int row = 0; row < 2; row++)
                wood.Quad(At(i, row), At(i, row + 1), At(i + 1, row + 1), At(i + 1, row),
                    (i + row) % 2 == 0 ? color : color == Gold ? White : Ink);
            var mesh = NewMesh("Race stripe");
            wood.Finish(mesh);
            return mesh;
        }

        void BuildCourse()
        {
            birds = new[] { Duck(Blue), Duck(Gold), Duck(Mint) };
            for (int i = 0; i < gates.Length; i++)
            {
                var gate = gates[i];
                gate.stripes[0] = Stripe(gate, Blue);
                gate.stripes[1] = Stripe(gate, Gold);
                gate.stripes[2] = Stripe(gate, Mint);
                gate.stripe = Part("Crossing " + (i + 1), gate.stripes[0]);
                for (int side = 0; side < 2; side++)
                {
                    int d = 2 * i + side;
                    var go = Part("Duck " + (d + 1), birds[0]).gameObject;
                    float x = side == 0 ? gate.left : gate.right;
                    float z = gate.z;
                    var across = Floor(x + .19f, z) - Floor(x - .19f, z);
                    var along = Floor(x, z + .19f) - Floor(x, z - .19f);
                    var normal = Vector3.Cross(along, across).normalized;
                    starts[d] = Floor(x, z) + Vector3.up * .012f;
                    rotations[d] = Quaternion.FromToRotation(Vector3.up, normal) *
                                   Quaternion.Euler(0, side == 0 ? 152 : 208, 0);
                    var foot = go.AddComponent<BoxCollider>();
                    foot.center = Vector3.up * .07f;
                    foot.size = new Vector3(.30f, .14f, .30f);
                    var body = go.AddComponent<CapsuleCollider>();
                    body.center = Vector3.up * .59f;
                    body.radius = .205f;
                    body.height = 1.05f;
                    var rb = ducks[d] = go.AddComponent<Rigidbody>();
                    rb.mass = 1.4f;
                    rb.centerOfMass = Vector3.up * .39f;
                    rb.angularDamping = 1.4f;
                    rb.interpolation = RigidbodyInterpolation.Interpolate;
                    rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                }
            }
            line = NewMesh("Braided tow cord");
            line.MarkDynamic();
            line.vertices = cable;
            var indices = new int[Links * Sides * 6];
            int at = 0;
            for (int i = 0; i < Links; i++)
            for (int s = 0; s < Sides; s++)
            {
                int a = i * Sides + s, b = i * Sides + (s + 1) % Sides;
                indices[at++] = a; indices[at++] = b; indices[at++] = b + Sides;
                indices[at++] = a; indices[at++] = b + Sides; indices[at++] = a + Sides;
            }
            line.triangles = indices;
            Part("Elastic tow", line);
        }

        void LateUpdate()
        {
            if (!active) return;
            var start = box.transform.TransformPoint(box.centerOfMass);
            var end = torso.transform.TransformPoint(torso.centerOfMass);
            var span = end - start;
            float sag = Mathf.Min(.235f, .48f * Mathf.Sqrt(Mathf.Max(0, rest * rest - span.sqrMagnitude)));
            var lateral = Vector3.Cross(Vector3.up, span);
            if (lateral.sqrMagnitude < .0001f) lateral = Vector3.right;
            lateral.Normalize();
            var bend = (Vector3.down + lateral * 1.5f) * sag;
            Color main = Color.Lerp(Dye(0xFFF03A), Dye(0xFF4821), Tension / Cap);
            Color edge = Dye(Ink), light = Dye(White);
            for (int i = 0; i <= Links; i++)
            {
                float t = (float)i / Links;
                var center = start + span * t + bend * (4 * t * (1 - t));
                var tangent = (span + bend * (4 - 8 * t)).normalized;
                var up = Vector3.Cross(tangent, lateral).normalized;
                var right = Vector3.Cross(up, tangent);
                for (int s = 0; s < Sides; s++)
                {
                    float a = 2 * Mathf.PI * (s + t * 16) / Sides;
                    int n = i * Sides + s;
                    normals[n] = right * Mathf.Cos(a) + up * Mathf.Sin(a);
                    cable[n] = center + normals[n] * .038f;
                    dyes[n] = s % 4 == 0 ? edge : s % 4 == 1 ? light : main;
                }
            }
            line.vertices = cable;
            line.normals = normals;
            line.colors = dyes;
            line.RecalculateBounds();
        }

        void OnGUI()
        {
            if (!active || !help || Event.current.type != EventType.Repaint) return;
            var matrix = GUI.matrix;
            var font = GUI.skin.font;
            MeadowUi.Begin(out _, out float h);
            bool done = cleared == gates.Length;
            string goal = done ? $"Finish   {elapsed:0.00} s     Best   {best:0.00} s" :
                Time.time < missedUntil || box.position.z > gates[cleared].z ?
                "Missed! Cross the gold stripe from either side" :
                cleared == 0 ? "Tow the crate across the gold stripe" :
                cleared == 1 ? "Next stripe on the right" : "Finish on the left";
            MeadowUi.Plate(new Rect(16, 16, 403, 78));
            MeadowUi.Head(new Rect(30, 23, 220, 30), $"DUCK RUN     {cleared} / 3", 25,
                done ? Aqua : MeadowUi.Amber);
            MeadowUi.Text(new Rect(207, 28, 196, 23), $"{standing} / 6 ducks safe", 17,
                MeadowUi.Paper, TextAnchor.UpperRight);
            MeadowUi.Text(new Rect(30, 58, 380, 24), goal, 17, MeadowUi.Paper);

            var panel = new Rect(16, h - 105, 518, 89);
            MeadowUi.Plate(panel);
            float y = panel.y + 9;
            MeadowUi.Head(new Rect(30, y, 475, 27), done ?
                $"PEAK STRETCH   {PeakExtension:0.00} m        PEAK TENSION   {PeakTension:0} N" :
                $"LINE   {rest:0.00} m       STRETCH   {Extension:0.00} m       TENSION   {Tension:0} N",
                21, Aqua);
            MeadowUi.Fill(new Rect(30, y + 29, 488, 4), new Color(.18f, .29f, .36f));
            MeadowUi.Fill(new Rect(30, y + 29, 488 * (done ? PeakTension : Tension) / Cap, 4),
                MeadowUi.Amber);
            MeadowUi.Text(new Rect(30, y + 43, 496, 24),
                "WASD move    Shift sprint    J reel in    K let out    R reset    H hide", 16, MeadowUi.Paper);
            GUI.matrix = matrix;
            GUI.skin.font = font;
        }
    }
}


#endif
