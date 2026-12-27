#if PHYSGAME_TRIALS
using System.Collections.Generic;
using System.Reflection;
using Meadow.Demo;
using Meadow.Movement;
using Meadow.Ui;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Physgame.Trials
{
    // Run after BoxDemo.Update (100), before it draws arrows in LateUpdate.
    [DefaultExecutionOrder(250), DisallowMultipleComponent]
    public sealed class WindTrial : MonoBehaviour
    {
        const float Entry = .5f, Exit = 2.5f, Gate = 3.15f, Center = -1.11f, Half = .88f;
        const float WindNewtons = 100f;
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly FieldInfo View = typeof(BoxDemo).GetField("mode", Private);
        static readonly FieldInfo Help = typeof(BoxDemo).GetField("help", Private);
        static readonly FieldInfo Spot = typeof(BoxDemo).GetField("spotNow", Private);
        const int Motion = 1, Off = 3;

        BoxDemo demo;
        Rigidbody crate;
        OrbitCamera orbit;
        Collider pasture;
        Material paint;
        GameObject course;
        readonly Transform[] socks = new Transform[2], flowers = new Transform[2];
        readonly List<Mesh> meshes = new List<Mesh>();
        Vector3 previous;
        int oldView;
        bool oldHelp, wind, won, playing;
        float lift, spin;
        string result;

        void OnEnable()
        {
            demo = FindAnyObjectByType<BoxDemo>();
            orbit = FindAnyObjectByType<OrbitCamera>();
            var grass = GameObject.Find("Pasture");
            if (!demo || !demo.isActiveAndEnabled || !demo.Box || !orbit || !grass ||
                !grass.TryGetComponent(out pasture) || View == null || Help == null || Spot == null)
            {
                Debug.LogError("WindTrial needs the stock Meadow crate, camera, pasture and view controls.");
                enabled = false;
                return;
            }
            crate = demo.Box;
            paint = crate.GetComponent<MeshRenderer>().sharedMaterial;
            BuildCourse();
            demo.Place(0);
            Restart();
        }

        void Restart()
        {
            if (!playing)
            {
                oldView = (int)View.GetValue(demo);
                oldHelp = (bool)Help.GetValue(demo);
                View.SetValue(demo, Off);
                Help.SetValue(demo, false);
                playing = true;
                course.SetActive(true);
            }
            previous = crate.position;
            wind = true;
            won = false;
            result = null;
            lift = 1;
            spin = 0;
            orbit.Distance = 5.7f;
            orbit.Snap(72, 22);
        }

        void Leave()
        {
            if (!playing) return;
            playing = false;
            if (course) course.SetActive(false);
            if (!demo) return;
            View.SetValue(demo, oldView);
            Help.SetValue(demo, oldHelp);
        }

        void OnDisable()
        {
            Leave();
            if (course) Destroy(course);
            foreach (var mesh in meshes) Destroy(mesh);
            meshes.Clear();
        }

        void Update()
        {
            if (!demo || !crate || !orbit) { enabled = false; return; }
            var k = Keyboard.current;
            var pad = Gamepad.current;
            // MovementTest has already placed both bodies. Keep the two slope demos intact.
            if ((k != null && (k.digit1Key.wasPressedThisFrame || k.digit2Key.wasPressedThisFrame ||
                 k.digit3Key.wasPressedThisFrame || k.rKey.wasPressedThisFrame)) ||
                (pad != null && pad.selectButton.wasPressedThisFrame))
            {
                if ((int)Spot.GetValue(demo) != 0) { Leave(); return; }
                Restart();
            }
            if (!playing) return;
            // A stock out-of-bounds return can happen without the reset key.
            if ((crate.position - previous).sqrMagnitude > 4f &&
                Mathf.Abs(crate.position.x - .15f) < .02f && Mathf.Abs(crate.position.z - .2f) < .02f)
                Restart();

            // Split() attributes unregistered wind to friction. Skip both force views
            // after the stock V / left bumper cycle, before any labels are generated.
            if ((k != null && k.vKey.wasPressedThisFrame) || (pad != null && pad.leftShoulder.wasPressedThisFrame))
                View.SetValue(demo, (int)View.GetValue(demo) == 0 ? Motion : Off);

            if ((k != null && k.bKey.wasPressedThisFrame) || (pad != null && pad.leftTrigger.wasPressedThisFrame))
                wind = !wind;
            lift = Mathf.MoveTowards(lift, wind ? 1f : 0f, Time.deltaTime * 6);
            if (won) spin += Time.deltaTime * 280;
            for (int i = 0; i < 2; i++)
            {
                float wave = Mathf.Sin(Time.time * 10 + i);
                socks[i].localRotation = Quaternion.Euler(Mathf.Lerp(-77, -7 + wave * 4, lift), 0, 0);
                flowers[i].localRotation = Quaternion.Euler(i == 0 ? spin : -spin, 0, 0);
            }
        }

        void FixedUpdate()
        {
            if (!playing || !crate) return;
            var p = crate.position;
            if (wind && p.x >= Entry && p.x < Exit && p.z > -3.8f && p.z < 1.7f)
                crate.AddForce(Vector3.back * WindNewtons, ForceMode.Force);

            // Cross the flower line forward. Use the center at the crossing, even on a fast kick.
            if (!won && previous.x < Gate && p.x >= Gate)
            {
                float z = Mathf.Lerp(previous.z, p.z, (Gate - previous.x) / (p.x - previous.x));
                won = Mathf.Abs(z - Center) <= Half;
                result = won ? "Through!   R  go again" : z < Center ? "Downwind miss   ·   R  retry" : "Upwind miss   ·   R  retry";
            }
            if (!won && p.x < Entry) result = null;
            previous = p;
        }

        void OnGUI()
        {
            if (!playing || !crate) return;
            MeadowUi.Begin(out float width, out _);
            float x = width - 354;
            MeadowUi.Plate(new Rect(x, 14, 340, 110));
            MeadowUi.Head(new Rect(x + 13, 20, 320, 28), result ?? "Send the crate between the flowers",
                23, won ? MeadowUi.Green : MeadowUi.Paper);
            float drift = -crate.linearVelocity.z;
            string motion = Mathf.Abs(drift) < .05f ? "No sideways drift" :
                $"{Mathf.Abs(drift):0.0} m/s {(drift > 0 ? "downwind" : "upwind")}";
            MeadowUi.Text(new Rect(x + 13, 50, 320, 22),
                (wind ? "Wind ON    ·    " : "Wind OFF    ·    ") + motion, 17, MeadowUi.Amber);
            MeadowUi.Text(new Rect(x + 13, 74, 320, 21), "B   Switch wind       G   Kick       E   Push", 16, MeadowUi.Paper);
            MeadowUi.Text(new Rect(x + 13, 96, 320, 21), "R   Reset       T   Slow motion       V   Motion", 15, MeadowUi.Muted);
        }

        Vector3 Ground(float x, float z) =>
            pasture.Raycast(new Ray(new Vector3(x, 20, z), Vector3.down), out var hit, 40)
                ? hit.point : new Vector3(x, 0, z);

        // All markers use Meadow's sunlit vertex colors. No colliders or imported assets.
        void BuildCourse()
        {
            course = new GameObject("Crosswind");
            var gold = new Color(1, .74f, .06f).linear;
            var coral = new Color(1, .26f, .09f).linear;
            var leaf = new Color(.16f, .42f, .25f).linear;
            var wood = new Color(.38f, .21f, .13f).linear;
            var cream = new Color(1, .97f, .81f).linear;
            var up = Vector3.up;
            var back = Vector3.back;
            for (int i = 0; i < 2; i++)
            {
                var foot = Ground(i == 0 ? Entry : Exit, 1.7f);
                Rod(-up * .07f, up * 1.84f, .045f, .03f, wood);
                Rod(up * 1.75f, up * 1.94f, .065f, .065f, coral);
                Finish("Wind post", foot);
                for (int j = 0; j < 5; j++)
                    Rod(back * (.18f * j), back * (.18f * (j + 1)), .18f - j * .02f,
                        .16f - j * .02f, j % 2 == 0 ? coral : cream);
                socks[i] = Finish("Windsock", foot + up * 1.8f);

                var basePoint = Ground(Gate, Center + (i == 0 ? -Half : Half));
                Rod(-up * .06f, up * 1.55f, .055f, .035f, leaf);
                Rod(up * .08f, up * .32f, .08f, .08f, gold);
                Finish("Stem", basePoint);
                for (int j = 0; j < 9; j++)
                {
                    var ray = Quaternion.AngleAxis(j * 40, Vector3.right) * up;
                    Rod(ray * .11f, ray * .33f, .084f, .05f, gold);
                }
                Rod(Vector3.left * .11f, Vector3.right * .07f, .16f, .15f, wood);
                flowers[i] = Finish("Sunflower", basePoint + up * 1.55f);
            }
            var a = Ground(Gate, Center - Half);
            var b = Ground(Gate, Center + Half);
            Rod(up * .035f, b - a + up * .035f, .036f, .036f, gold);
            Finish("Finish line", a);
        }

        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Color> colors = new List<Color>();
        readonly List<int> indices = new List<int>();

        void Rod(Vector3 a, Vector3 b, float start, float end, Color tint)
        {
            var axis = (b - a).normalized;
            var u = Vector3.Cross(axis, Mathf.Abs(axis.y) > .9f ? Vector3.right : Vector3.up).normalized;
            var v = Vector3.Cross(axis, u);
            Vector3 Rim(int i) => Mathf.Cos(i * Mathf.PI / 4) * u + Mathf.Sin(i * Mathf.PI / 4) * v;
            void Triangle(Vector3 p, Vector3 q, Vector3 r)
            {
                int first = vertices.Count;
                vertices.Add(p); vertices.Add(q); vertices.Add(r);
                colors.Add(tint); colors.Add(tint); colors.Add(tint);
                indices.Add(first); indices.Add(first + 1); indices.Add(first + 2);
            }
            for (int i = 0; i < 8; i++)
            {
                var p = Rim(i);
                var q = Rim(i + 1);
                Triangle(a + start * p, a + start * q, b + end * q);
                Triangle(a + start * p, b + end * q, b + end * p);
                Triangle(a, a + start * q, a + start * p);
                Triangle(b, b + end * p, b + end * q);
            }
        }

        Transform Finish(string label, Vector3 position)
        {
            var obj = new GameObject(label);
            obj.transform.SetParent(course.transform, false);
            obj.transform.position = position;
            var mesh = new Mesh { name = label };
            meshes.Add(mesh);
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial = paint;
            vertices.Clear(); indices.Clear(); colors.Clear();
            return obj.transform;
        }
    }
}

#endif
