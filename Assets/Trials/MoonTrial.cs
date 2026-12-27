#if PHYSGAME_TRIALS
using System.Collections.Generic;
using Meadow.Demo;
using Meadow.Movement;
using Meadow.Ui;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Physgame.Trials
{
    // The explorer queues its jump before this component, both before the PhysX step.
    [DefaultExecutionOrder(150)]
    public sealed class MoonTrial : MonoBehaviour
    {
        const float Earth = 9.81f, Moon = 1.62f, Across = 3.2f, Up = 2.4f;
        const float Deck = 12.5f, Radius = 3.05f;
        static readonly Vector3[] Pads = {
            new Vector3(-3.48f, Deck, -10.2f), new Vector3(-3.48f, Deck, -.35f),
            new Vector3(3.48f, Deck, 6.61f), new Vector3(-3.48f, Deck, 13.57f)
        };

        ExplorerRagdoll hero;
        OrbitCamera orbit;
        BoxDemo demo;
        Rigidbody head, torso;
        Rigidbody[] parts;
        GameObject course;
        Material paint;
        readonly List<Mesh> meshes = new List<Mesh>();
        readonly Transform[] ripples = new Transform[4];
        Transform moon, star;
        Vector3 previousGravity;
        bool live, lunar = true, hud = true, airborne;
        int checkpoint;
        float launchTime, earthTime, moonTime, touched;
        float Gravity => lunar ? Moon : Earth;

        void Start()
        {
            hero = FindAnyObjectByType<ExplorerRagdoll>();
            orbit = FindAnyObjectByType<OrbitCamera>();
            demo = FindAnyObjectByType<BoxDemo>();
            paint = GameObject.Find("Pasture")?.GetComponent<MeshRenderer>()?.sharedMaterial;
            if (hero)
            {
                head = hero.transform.Find("Head")?.GetComponent<Rigidbody>();
                torso = hero.transform.Find("Torso")?.GetComponent<Rigidbody>();
            }
            if (!head || !torso || !orbit || !demo || !demo.Box || !paint)
            {
                Debug.LogError("Moon needs Meadow's explorer, camera, pasture and box.");
                enabled = false;
                return;
            }
            parts = hero.GetComponentsInChildren<Rigidbody>();
            course = new GameObject("Moonrise");
            course.transform.SetParent(transform, false);
            for (int i = 0; i < Pads.Length; i++) BuildPad(i);
            BuildPrize();
            Enter();
        }

        void OnEnable()
        {
            if (course) Enter();
        }

        void Enter()
        {
            previousGravity = Physics.gravity;
            float scale = Time.timeScale;
            live = true;
            // Keep the demo reference intact so MeadowMovementTest also hides its panel.
            demo.gameObject.SetActive(false);
            Time.timeScale = scale; // BoxDemo.OnDisable resets this.
            course.SetActive(true);
            ResetCourse();
        }

        void OnDisable()
        {
            if (!live) return;
            live = false;
            Physics.gravity = previousGravity;
            if (course) course.SetActive(false);
            if (demo && demo.Box && hero && orbit && demo.gameObject.scene.isLoaded)
            {
                demo.gameObject.SetActive(true);
                demo.Place(0);
            }
        }

        void OnDestroy()
        {
            if (course) Destroy(course);
            foreach (var mesh in meshes) if (mesh) Destroy(mesh);
        }

        void ResetCourse()
        {
            Physics.gravity = Vector3.down * Gravity;
            checkpoint = 0;
            touched = -10;
            Respawn();
        }

        void Respawn()
        {
            airborne = false;
            hero.Teleport(Pads[checkpoint] + Vector3.up * .025f, 0);
            orbit.Subject = null;
            orbit.AutoFollow = false;
            orbit.Distance = 6.1f;
            orbit.Snap(0, 20);
        }

        void Update()
        {
            if (!live || !hero || !orbit) return;
            var keys = Keyboard.current;
            if (keys != null && keys.hKey.wasPressedThisFrame) hud = !hud;
            if (keys != null && keys.gKey.wasPressedThisFrame)
            {
                lunar = !lunar;
                ResetCourse();
            }
            else if (keys != null && keys.rKey.wasPressedThisFrame)
            {
                earthTime = moonTime = 0;
                ResetCourse();
            }
            // Native resets (including the outer map bounds) point at the hidden crate.
            else if (orbit.Subject || hero.Feet.y < Deck - 1.35f) Respawn();

            float now = Time.time;
            for (int i = 0; i < ripples.Length; i++)
            {
                float pulse = i == checkpoint ? Mathf.Clamp01(1 - (now - touched) * 1.6f) : 0;
                bool next = i == checkpoint + 1;
                ripples[i].gameObject.SetActive(next || i <= checkpoint);
                float scale = next ? .84f + .18f * Mathf.Sin(now * 4) : .53f + .45f * pulse;
                ripples[i].localScale = new Vector3(scale, 1, scale);
            }
            float win = checkpoint == 3 ? Mathf.SmoothStep(0, 1, (now - touched) / .8f) : 0;
            moon.position = Pads[3] + Vector3.up * (2.65f + .15f * Mathf.Sin(now * 2) + win * 1.3f);
            moon.localRotation = Quaternion.Euler(0, -22 + 14 * Mathf.Sin(now) + 360 * win, -16);
            star.localRotation = Quaternion.Euler(0, 0, now * 45 + 180 * win);
        }

        void FixedUpdate()
        {
            if (!live || !hero || !head || !torso) return;
            if (hero.Limp || hero.Rising)
            {
                airborne = false;
                return;
            }

            // ExplorerRagdoll adds the same vertical delta-v to every part on a jump.
            // Only the torso gets support or air steering. Read the head to isolate that kick.
            float kick = head.GetAccumulatedForce(Time.fixedDeltaTime).y * Time.fixedDeltaTime / head.mass;
            if (!hero.Grounded && kick > .01f)
            {
                var velocity = hero.Velocity;
                float native = MovementCore.JumpSpeed(hero.Profile.JumpHeight, Gravity);
                if (Mathf.Abs(velocity.y + kick - native) > .01f) return;
                // A buffered jump can consume the landing in the same physics tick.
                if (airborne) Land();
                // Replace sqrt(2*g*h) and the variable run-up with one 4 m/s launch.
                // Relative limb motion survives. Gravity and native steering act from here.
                Vector3 aim = hero.Wish.sqrMagnitude > .01f ? hero.Wish.normalized :
                    Quaternion.Euler(0, orbit.Yaw, 0) * Vector3.forward;
                var correction = aim * Across + Vector3.up * (Up - kick) - velocity;
                foreach (var part in parts) part.AddForce(correction, ForceMode.VelocityChange);
                launchTime = Time.fixedTime;
                airborne = true;
                return;
            }

            if (airborne && hero.Grounded) Land();
        }

        void Land()
        {
            airborne = false;
            int pad = LandingPad();
            if (pad < 0) return;
            float flight = Time.fixedTime - launchTime;
            if (lunar) moonTime = flight;
            else earthTime = flight;
            if (pad == checkpoint + 1)
            {
                checkpoint = pad;
                touched = Time.time;
            }
        }

        int LandingPad()
        {
            var at = torso.position;
            if (Mathf.Abs(at.y - Deck - .45f) > .35f) return -1;
            at.y = Deck;
            for (int i = 0; i < Pads.Length; i++)
                if ((at - Pads[i]).sqrMagnitude <= Radius * Radius) return i;
            return -1;
        }

        static string Duration(float seconds) => seconds > 0 ? $"{seconds:0.00} s" : "--";

        void OnGUI()
        {
            if (!live || !hud || Event.current.type != EventType.Repaint) return;
            var matrix = GUI.matrix;
            var font = GUI.skin.font;
            float s = Mathf.Min(Screen.width / 1040f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(Vector3.one * s);
            float w = Screen.width / s, h = Screen.height / s;
            var mint = new Color32(108, 248, 218, 255);
            var anchor = TextAnchor.MiddleLeft;
            MeadowUi.Plate(new Rect(20, 20, 290, 79));
            MeadowUi.Head(new Rect(36, 26, 268, 33), lunar ? "MOON    1.62 m/s²" : "EARTH    9.81 m/s²",
                26, lunar ? mint : MeadowUi.Amber, anchor);
            string goal = checkpoint == 3 ? "3 / 3    Moon collected!" : $"{checkpoint} / 3    Land on the pulsing ring";
            MeadowUi.Text(new Rect(36, 59, 266, 28), goal, 18, MeadowUi.Paper, anchor);
            if (earthTime > 0 || moonTime > 0 || airborne)
            {
                MeadowUi.Plate(new Rect(w - 310, 20, 290, 79));
                MeadowUi.Head(new Rect(w - 294, 26, 270, 33), "AIR TIME    /    4 m/s TAKEOFF", 21, MeadowUi.Paper, anchor);
                float elapsed = Time.fixedTime - launchTime;
                var earth = Duration(airborne && !lunar ? elapsed : earthTime);
                var low = Duration(airborne && lunar ? elapsed : moonTime);
                MeadowUi.Text(new Rect(w - 294, 59, 268, 28),
                    $"Earth   {earth}       Moon   {low}", 18, mint, anchor);
            }
            float x = (w - 740) / 2;
            MeadowUi.Plate(new Rect(x, h - 68, 740, 50));
            MeadowUi.Text(new Rect(x, h - 68, 740, 50),
                "Space   jump forward      WASD   aim / steer      G   Earth / Moon      R   reset      H   HUD",
                18, MeadowUi.Paper, TextAnchor.MiddleCenter);
            GUI.skin.font = font;
            GUI.matrix = matrix;
        }

        const int Navy = 0x193759, Blue = 0x327F9D, White = 0xFFF3D3, Mint = 0x37FFD2,
            Gold = 0xFFC12E, Coral = 0xF35F48;
        const int Sides = 32;
        readonly List<Vector3> points = new List<Vector3>();
        readonly List<Color> dyes = new List<Color>();
        readonly List<int> faces = new List<int>();

        // One vertex-painted shell per buoy. The deck collider shares its exact perimeter.
        void BuildPad(int index)
        {
            int trim = index == 3 ? Gold : index == 0 ? White : Mint;
            Band(.36f, -1.55f, .36f, -1.32f, trim);
            Band(.36f, -1.32f, 1.3f, -1.24f, Navy);
            Band(1.3f, -1.24f, 2.74f, -.62f, Blue, Navy, 4);
            Band(2.74f, -.62f, 3, -.48f, White);
            Band(3, -.48f, 3.08f, -.31f, Navy);
            Band(3.08f, -.31f, 3.08f, -.14f, trim, Navy, 4);
            Band(3.08f, -.14f, Radius, 0, White);
            Band(Radius, 0, 2.82f, 0, trim, White, 4);
            Band(2.82f, 0, 2.58f, 0, Navy);
            Band(2.58f, 0, 2.12f, 0, trim);
            Band(2.12f, 0, 2.04f, 0, White);
            Band(2.04f, 0, .71f, 0, Blue, 0x286F90, 2);
            Band(.71f, 0, .63f, 0, White);
            Band(.63f, 0, 0, 0, Navy);
            if (index < 3)
            {
                var forward = (Pads[index + 1] - Pads[index]).normalized;
                var right = Vector3.Cross(Vector3.up, forward);
                for (int i = 0; i < 2; i++)
                {
                    Vector3 nose = forward * (1.42f + i * .46f) + Vector3.up * .012f;
                    foreach (int side in new[] { -1, 1 })
                    {
                        var wing = nose - forward * .36f + side * right * .54f;
                        var tail = forward * .23f;
                        if (side < 0) Quad(nose, nose - tail, wing - tail, wing, White);
                        else Quad(nose, wing, wing - tail, nose - tail, White);
                    }
                }
            }

            var buoy = Finish("Sky buoy " + index, course.transform, Pads[index]);
            var hull = new Vector3[Sides * 2];
            for (int j = 0; j < Sides; j++)
            {
                hull[j] = Radial(j, Radius, 0);
                hull[j + Sides] = Radial(j, Radius, -.48f);
            }
            // Cook a closed convex drum from the top, bottom and side triangles.
            var triangles = new List<int>();
            for (int j = 0; j < Sides; j++)
            {
                int k = (j + 1) % Sides;
                triangles.AddRange(new[] { j, j + Sides, k + Sides, j, k + Sides, k });
                if (j > 0 && k != 0)
                    triangles.AddRange(new[] { 0, j, k, Sides, k + Sides, j + Sides });
            }
            var solid = new Mesh { name = "Buoy deck", vertices = hull, triangles = triangles.ToArray() };
            meshes.Add(solid);
            var collider = buoy.gameObject.AddComponent<MeshCollider>();
            collider.convex = true;
            collider.sharedMesh = solid;

            Band(1.96f, .021f, 1.82f, .021f, index == 3 ? Gold : Mint);
            ripples[index] = Finish("Landing light", buoy, Vector3.zero);
        }

        // A golden crescent and its tumbling four-point star float above the last buoy.
        void BuildPrize()
        {
            Vector3 Arc(int i, bool inside, float z)
            {
                float angle = (60 + i * 10) * Mathf.Deg2Rad;
                float x = Mathf.Cos(angle);
                return new Vector3(inside ? .5f + .65f * (x - .5f) : x, Mathf.Sin(angle), z);
            }
            for (int i = 0; i < 24; i++)
            {
                Vector3 a = Arc(i, false, -.14f), b = Arc(i + 1, false, -.14f);
                Vector3 c = Arc(i + 1, true, -.14f), d = Arc(i, true, -.14f);
                var back = Vector3.forward * .28f;
                Quad(a, d, c, b, Gold);
                Quad(a + back, b + back, c + back, d + back, Gold);
                Quad(a, b, b + back, a + back, i < 10 ? White : Coral);
                Quad(c, d, d + back, c + back, White);
            }
            moon = Finish("Harvest moon", course.transform, Pads[3] + Vector3.up * 2.65f);
            Vector3 Tip(int i)
            {
                float angle = i * Mathf.PI / 4;
                return new Vector3(Mathf.Sin(angle), Mathf.Cos(angle), 0) * (i % 2 == 0 ? .43f : .16f);
            }
            for (int i = 0; i < 8; i++)
            {
                var tip = Tip(i);
                var next = Tip(i + 1);
                Quad(tip, next, Vector3.back * .18f, tip, i % 2 == 0 ? White : Gold);
                Quad(next, tip, Vector3.forward * .18f, next, Gold);
            }
            star = Finish("Pole star", moon, new Vector3(.42f, .02f, 0));
        }

        static Vector3 Radial(int i, float radius, float height)
        {
            float angle = i * 2 * Mathf.PI / Sides;
            return new Vector3(Mathf.Sin(angle) * radius, height, Mathf.Cos(angle) * radius);
        }

        void Band(float from, float bottom, float to, float top, int color, int alternate = 0, int stripe = 1)
        {
            for (int i = 0; i < Sides; i++)
            {
                int tint = alternate != 0 && i / stripe % 2 != 0 ? alternate : color;
                Quad(Radial(i, from, bottom), Radial(i + 1, from, bottom),
                    Radial(i + 1, to, top), Radial(i, to, top), tint);
            }
        }

        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int rgb)
        {
            var tint = new Color((rgb >> 16) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f).linear;
            int n = points.Count;
            points.Add(a); points.Add(b); points.Add(c); points.Add(d);
            for (int i = 0; i < 4; i++) dyes.Add(tint);
            if (a != b && b != c) { faces.Add(n); faces.Add(n + 1); faces.Add(n + 2); }
            if (a != d && c != d) { faces.Add(n); faces.Add(n + 2); faces.Add(n + 3); }
        }

        Transform Finish(string title, Transform parent, Vector3 offset)
        {
            var mesh = new Mesh { name = title };
            meshes.Add(mesh);
            mesh.SetVertices(points);
            mesh.SetColors(dyes);
            mesh.SetTriangles(faces, 0);
            mesh.RecalculateNormals();
            points.Clear();
            dyes.Clear();
            faces.Clear();
            var item = new GameObject(title);
            item.transform.SetParent(parent, false);
            item.transform.localPosition = offset;
            item.AddComponent<MeshFilter>().sharedMesh = mesh;
            item.AddComponent<MeshRenderer>().sharedMaterial = paint;
            return item.transform;
        }
    }
}

#endif
