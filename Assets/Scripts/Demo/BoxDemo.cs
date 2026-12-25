using System.Collections.Generic;
using Meadow.Movement;
using Meadow.Ui;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Meadow.Demo
{
    /// <summary>
    /// A crate on the meadow with live arrows: velocity and acceleration (how it moves), and weight,
    /// ground, friction and push (why). Walk into it, hold E to push harder, G to kick it.
    /// Created by the movement test on Play. The saved scene is not edited.
    /// </summary>
    [DefaultExecutionOrder(100)] // Arrows are laid out after the camera has moved.
    public sealed class BoxDemo : MonoBehaviour
    {
        const float Size = .7f, Mass = 10;
        // Against the meadow (Unity's default material, friction .6). The crate's material multiplies it.
        const float StaticFriction = .8f, SlidingFriction = .5f, GroundFriction = .6f;
        const float Reach = 1.7f, PushLimit = 100, PushRamp = 35; // m, N, N/s
        const float KickForward = 3.5f, KickUp = 5, IceShove = 4; // m/s
        const float Smoothing = .09f, SlowScale = .25f;          // s, share of real time
        // Arrow length in meters per unit.
        const float PerSpeed = .28f, PerAcceleration = .09f, PerNewton = .0095f, LongestArrow = 2.2f;
        const float DotEvery = .15f, DotLife = 6;
        const int Dots = 40, Samples = 120;
        const float SampleEvery = .05f;

        // Box and explorer positions for keys 1 to 3. The push starts uphill on the slopes.
        static readonly float[] BoxX = { .15f, 7.3f, -5.4f }, HeroX = { -1.35f, 5.9f, -4f };
        static readonly float[] LineZ = { .2f, -.5f, 0 }, Facing = { 90, 90, -90 };
        static readonly string[] Views = { "motion and forces", "motion", "forces", "off" };

        static readonly Color VelocityColor = Hex(0x65FFEB), AccelerationColor = Hex(0xFF8B71),
            PushColor = Hex(0xFFC93D), FrictionColor = Hex(0xFF5FA8), SupportColor = Hex(0x9BE564),
            WeightColor = Hex(0xB99BFF), TotalColor = Hex(0xFFF6DF);

        static Color Hex(int code) =>
            new Color((code >> 16) / 255f, ((code >> 8) & 255) / 255f, (code & 255) / 255f);

        sealed class Tag
        {
            public string Text;
            public Color Color;
            public Vector3 At;
        }

        ExplorerRagdoll explorer;
        OrbitCamera orbit;
        Collider terrain;
        Camera view;
        Rigidbody box;
        PhysicsMaterial surface;
        MeshFilter skin;
        Mesh wood, ice;
        VectorArrow velocity, acceleration, push, friction, support, weight, total, sideways, upward;
        readonly List<Tag> tags = new List<Tag>();
        readonly GameObject[] dots = new GameObject[Dots];
        readonly float[] dotAge = new float[Dots];
        readonly float[] speeds = new float[Samples];
        int nextDot, newest, mode;
        float dotClock, sampleClock, applied;
        Vector3 before, appliedForce, fromBodies, surfaceNormal, lastSurface, kick;
        int spotNow;
        BoxForces forces;
        bool slippery, slow, help = true, pushing, fresh = true;

        public Rigidbody Box => box;
        public BoxForces Forces => forces;
        public bool Slippery => slippery;

        public void Begin(ExplorerRagdoll body, OrbitCamera camera, Collider ground)
        {
            explorer = body;
            orbit = camera;
            terrain = ground;
            view = Camera.main;

            var crate = new GameObject("Crate");
            crate.transform.SetParent(transform, false);
            wood = CrateMesh.Build(Size, false);
            ice = CrateMesh.Build(Size, true);
            skin = crate.AddComponent<MeshFilter>();
            skin.sharedMesh = wood;
            // The meadow's own material, so the crate takes the same sun, shadow and haze.
            crate.AddComponent<MeshRenderer>().sharedMaterial =
                terrain.GetComponent<MeshRenderer>().sharedMaterial;

            surface = new PhysicsMaterial("Crate")
            {
                staticFriction = StaticFriction / GroundFriction, dynamicFriction = SlidingFriction / GroundFriction,
                // Multiply also keeps the explorer's frictionless body from dragging the crate.
                bounciness = 0, frictionCombine = PhysicsMaterialCombine.Multiply,
                bounceCombine = PhysicsMaterialCombine.Minimum
            };
            var shape = crate.AddComponent<BoxCollider>();
            shape.size = Vector3.one * Size;
            shape.material = surface;
            box = crate.AddComponent<Rigidbody>();
            box.mass = Mass;
            box.interpolation = RigidbodyInterpolation.Interpolate;
            box.collisionDetectionMode = CollisionDetectionMode.Continuous;
            box.solverIterations = 16;
            box.solverVelocityIterations = 8;
            box.sleepThreshold = 0; // A sleeping box reports no contacts, and its arrows would vanish.
            box.angularDamping = 4; // Slides more than it tumbles, so the arrows stay readable.
            crate.AddComponent<Contacts>().Owner = this;

            velocity = new VectorArrow("Velocity", transform, VelocityColor);
            acceleration = new VectorArrow("Acceleration", transform, AccelerationColor);
            push = new VectorArrow("Push", transform, PushColor);
            friction = new VectorArrow("Friction", transform, FrictionColor);
            support = new VectorArrow("Ground", transform, SupportColor);
            weight = new VectorArrow("Weight", transform, WeightColor);
            total = new VectorArrow("Total force", transform, TotalColor);
            var faint = new Color(VelocityColor.r, VelocityColor.g, VelocityColor.b, .65f);
            sideways = new VectorArrow("Sideways velocity", transform, faint);
            upward = new VectorArrow("Vertical velocity", transform, faint);
            BuildDots();
        }

        // Path dots at equal time steps: wide gaps mean fast, close gaps mean slow.
        void BuildDots()
        {
            for (int i = 0; i < Dots; i++)
            {
                dots[i] = VectorArrow.Layer("Path dot", transform, VelocityColor, 3999, out var mesh);
                const float r = .032f;
                mesh.vertices = new[]
                {
                    Vector3.up * r, Vector3.down * r, Vector3.left * r, Vector3.right * r,
                    Vector3.forward * r, Vector3.back * r
                };
                mesh.triangles = new[] { 0, 4, 3, 0, 2, 4, 0, 5, 2, 0, 3, 5, 1, 3, 4, 1, 4, 2, 1, 2, 5, 1, 5, 3 };
                mesh.RecalculateBounds();
                dots[i].SetActive(false);
            }
        }

        /// <summary>Puts the box and the explorer at one of the three test spots, side on to the camera.</summary>
        public void Place(int spot)
        {
            spotNow = spot;
            explorer.Teleport(Ground(HeroX[spot], LineZ[spot]), Facing[spot]);
            PlaceBox();
            orbit.AutoFollow = false;
            orbit.Distance = 5.2f;
            orbit.Subject = box.transform;
            orbit.Snap(0, 13);
        }

        void PlaceBox()
        {
            // Rest the crate on the four points under its corners, so no corner digs in and jolts it.
            float x = BoxX[spotNow], z = LineZ[spotNow], h = Size / 2;
            Vector3 a = Ground(x - h, z - h), b = Ground(x + h, z + h), c = Ground(x - h, z + h), e = Ground(x + h, z - h);
            var normal = Vector3.Cross(b - a, e - c).normalized;
            if (normal.y < 0) normal = -normal;
            var middle = Ground(x, z);
            float lift = 0; // How far the ground rises above the fitted plane under the crate.
            var mean = (a + b + c + e) * .25f;
            foreach (var point in new[] { a, b, c, e, middle })
                lift = Mathf.Max(lift, Vector3.Dot(point - mean, normal));
            var turn = Quaternion.FromToRotation(Vector3.up, normal);
            var position = mean + normal * (h + lift + .002f);
            box.position = position;
            box.rotation = turn;
            box.transform.SetPositionAndRotation(position, turn);
            box.linearVelocity = Vector3.zero;
            box.angularVelocity = Vector3.zero;
            Physics.SyncTransforms();

            before = appliedForce = fromBodies = surfaceNormal = kick = Vector3.zero;
            applied = 0;
            forces = new BoxForces { Weight = Physics.gravity * Mass, Support = -Physics.gravity * Mass };
            fresh = true;
            foreach (var dot in dots) dot.SetActive(false);
            System.Array.Clear(speeds, 0, Samples);
        }

        Vector3 Ground(float x, float z) =>
            terrain.Raycast(new Ray(new Vector3(x, 20, z), Vector3.down), out var hit, 40)
                ? hit.point
                : new Vector3(x, 0, z);

        bool InReach
        {
            get
            {
                var gap = box.position - explorer.Feet;
                return new Vector2(gap.x, gap.z).magnitude < Reach && Mathf.Abs(gap.y - Size / 2) < 1.1f &&
                       !explorer.Limp;
            }
        }

        // Flat away from the explorer, then along the surface the box rests on.
        Vector3 Away()
        {
            var direction = box.position - explorer.Feet;
            direction.y = 0;
            if (lastSurface.sqrMagnitude > .0001f)
                direction = Vector3.ProjectOnPlane(direction, lastSurface.normalized);
            return direction.sqrMagnitude > .0001f ? direction.normalized : Vector3.right;
        }

        public void SetPushing(bool on) => pushing = on;

        public void Kick()
        {
            if (!InReach) return;
            var direction = box.position - explorer.Feet;
            direction.y = 0;
            // Given at the next physics step. On ice it is a flat shove along the ground, so that on
            // a slope you can watch it climb, stop and come back while the acceleration stays downhill.
            kick = slippery ? Away() * IceShove : direction.normalized * KickForward + Vector3.up * KickUp;
        }

        public void SetSlippery(bool on)
        {
            slippery = on;
            surface.staticFriction = on ? 0 : StaticFriction / GroundFriction;
            surface.dynamicFriction = on ? 0 : SlidingFriction / GroundFriction;
            skin.sharedMesh = on ? ice : wood;
        }

        void FixedUpdate()
        {
            if (!box) return;
            float dt = Time.fixedDeltaTime;
            var now = box.linearVelocity;
            if (!fresh)
            {
                var raw = BoxForces.Split(Mass, Physics.gravity, before, now, dt,
                    appliedForce, fromBodies / dt, surfaceNormal);
                forces = BoxForces.Blend(forces, raw, 1 - Mathf.Exp(-dt / Smoothing));
            }
            fresh = false;
            lastSurface = surfaceNormal;
            before = now;
            fromBodies = surfaceNormal = Vector3.zero;

            // A kick is over in an instant. The arrows start from the velocity it gives.
            if (kick != Vector3.zero)
            {
                box.AddForce(kick, ForceMode.VelocityChange);
                before += kick;
                if (kick.y > 0) // Off the ground at once, so drop the ground's arrows now.
                {
                    forces.Support = forces.Friction = Vector3.zero;
                    forces.Acceleration = Physics.gravity;
                }
                kick = Vector3.zero;
            }

            // The push builds up while held, so static friction can be seen matching it.
            applied = pushing && InReach ? Mathf.MoveTowards(applied, PushLimit, PushRamp * dt) : 0;
            appliedForce = applied > 0 ? Away() * applied : Vector3.zero;
            if (applied > 0) box.AddForce(appliedForce, ForceMode.Force);

            Record(now, dt);
        }

        void Record(Vector3 now, float dt)
        {
            float speed = now.magnitude;
            sampleClock += dt;
            if (sampleClock >= SampleEvery)
            {
                sampleClock -= SampleEvery;
                newest = (newest + 1) % Samples;
                speeds[newest] = speed;
            }
            for (int i = 0; i < Dots; i++)
            {
                dotAge[i] += dt;
                if (dotAge[i] > DotLife) dots[i].SetActive(false);
            }
            dotClock += dt;
            if (dotClock < DotEvery) return;
            dotClock -= DotEvery;
            if (speed < .35f || mode >= 2) return;
            dots[nextDot].transform.position = box.position;
            dots[nextDot].SetActive(true);
            dotAge[nextDot] = 0;
            nextDot = (nextDot + 1) % Dots;
        }

        void Collect(Collision collision)
        {
            var normal = Vector3.zero;
            for (int i = 0; i < collision.contactCount; i++) normal += collision.GetContact(i).normal;
            if (normal.sqrMagnitude < .0001f) return;
            normal.Normalize();
            // Only the part along the normal: friction is what is left of the total.
            float impulse = Mathf.Abs(Vector3.Dot(collision.impulse, normal));
            if (collision.rigidbody) fromBodies += normal * impulse;
            else surfaceNormal += normal * Mathf.Max(impulse, .001f);
        }

        sealed class Contacts : MonoBehaviour
        {
            public BoxDemo Owner;
            void OnCollisionEnter(Collision collision) => Owner.Collect(collision);
            void OnCollisionStay(Collision collision) => Owner.Collect(collision);
        }

        void Update()
        {
            // In the water, or past the edge of the terrain.
            var at = box.position;
            if (at.y < -2.8f || Mathf.Abs(at.x) > 18.5f || at.z < -13.5f || at.z > 17) PlaceBox();

            var keys = Keyboard.current;
            var pad = Gamepad.current;
            bool hold = false, kick = false, slide = false, slowly = false, views = false;
            if (keys != null)
            {
                hold = keys.eKey.isPressed;
                kick = keys.gKey.wasPressedThisFrame;
                slide = keys.iKey.wasPressedThisFrame;
                slowly = keys.tKey.wasPressedThisFrame;
                views = keys.vKey.wasPressedThisFrame;
                if (keys.hKey.wasPressedThisFrame) help = !help;
            }
            if (pad != null)
            {
                hold |= pad.buttonWest.isPressed;
                kick |= pad.rightShoulder.wasPressedThisFrame;
                views |= pad.leftShoulder.wasPressedThisFrame;
                slide |= pad.dpad.up.wasPressedThisFrame;
                slowly |= pad.dpad.down.wasPressedThisFrame;
            }
            SetPushing(hold);
            if (kick) Kick();
            if (slide) SetSlippery(!slippery);
            if (slowly)
            {
                slow = !slow;
                Time.timeScale = slow ? SlowScale : 1;
            }
            if (views) mode = (mode + 1) % Views.Length;
            if (mode >= 2)
                foreach (var dot in dots) dot.SetActive(false);
        }

        // After the camera has moved, so the arrows face it in this frame.
        void LateUpdate()
        {
            if (!box) return;
            tags.Clear();
            var eye = view.transform.position;
            var side = view.transform.rotation * Vector3.right;
            var center = box.transform.position;
            var floor = lastSurface.sqrMagnitude > .0001f ? lastSurface.normalized : Vector3.up;
            var motion = mode == 0 || mode == 1;
            var causes = mode == 0 || mode == 2;

            var now = box.linearVelocity;
            var origin = center + Vector3.up * (Size / 2 + .55f); // Clear of the ground's arrow.
            Arrow(velocity, motion && now.magnitude > .15f, origin, now * PerSpeed, .065f, eye,
                $"velocity {now.magnitude:0.0} m/s", VelocityColor);
            var change = forces.Acceleration;
            Arrow(acceleration, motion && change.magnitude > .3f, origin + Vector3.up * .2f,
                change * PerAcceleration, .065f, eye,
                $"acceleration {change.magnitude:0.0} m/s²", AccelerationColor);

            // In the air, split the velocity: the sideways part holds, the vertical part changes.
            bool flying = motion && lastSurface == Vector3.zero && Mathf.Abs(now.y) > .3f;
            var flat = new Vector3(now.x, 0, now.z);
            Arrow(sideways, flying && flat.magnitude > .3f, origin, flat * PerSpeed, .035f, eye,
                $"sideways {flat.magnitude:0.0}", VelocityColor);
            Arrow(upward, flying, origin, Vector3.up * (now.y * PerSpeed), .035f, eye,
                $"{(now.y > 0 ? "up" : "down")} {Mathf.Abs(now.y):0.0}", VelocityColor);

            var heavy = forces.Weight;
            Arrow(weight, causes, center - side * .13f, heavy * PerNewton, .06f, eye,
                $"weight {heavy.magnitude:0} N", WeightColor);
            var held = forces.Support;
            Arrow(support, causes && held.magnitude > 3, center + side * .13f - floor * (Size / 2),
                held * PerNewton, .06f, eye, $"ground {held.magnitude:0} N", SupportColor);
            var drag = forces.Friction;
            Arrow(friction, causes && drag.magnitude > 3, center - floor * (Size / 2 - .03f),
                drag * PerNewton, .06f, eye, $"friction {drag.magnitude:0} N", FrictionColor);

            // The push ends on the face it acts on.
            var shove = forces.Push;
            bool shoving = causes && shove.magnitude > 3;
            var reach = Vector3.ClampMagnitude(shove * PerNewton, LongestArrow);
            var face = shoving ? center - shove.normalized * (Size / 2) : center;
            push.Show(shoving);
            if (shoving)
            {
                push.Set(face - reach, face, .075f, eye);
                tags.Add(new Tag { Text = $"push {shove.magnitude:0} N", Color = PushColor, At = face - reach });
            }

            var sum = forces.Total;
            // With the weight alone, the total would only draw the same arrow twice.
            bool several = shoving || held.magnitude > 3 || drag.magnitude > 3;
            Arrow(total, causes && several && sum.magnitude > 3, center, sum * PerNewton, .045f, eye,
                $"total {sum.magnitude:0} N", TotalColor);
        }

        void Arrow(VectorArrow arrow, bool on, Vector3 from, Vector3 span, float width, Vector3 eye,
            string label, Color color)
        {
            arrow.Show(on);
            if (!on) return;
            var to = from + Vector3.ClampMagnitude(span, LongestArrow);
            arrow.Set(from, to, width, eye);
            tags.Add(new Tag { Text = label, Color = color, At = to });
        }

        void OnGUI()
        {
            if (!box) return;
            float scale = MeadowUi.Begin(out float width, out float height);
            DrawTags(scale);
            if (help) DrawHelp();
            DrawGraph(width, height);
            if (InReach && !pushing)
                MeadowUi.Prompt(width / 2, height - 70, "E", "hold to push      G  kick");
        }

        void DrawTags(float scale)
        {
            var placed = new List<Rect>();
            var style = MeadowUi.Style(MeadowUi.Title, 19, Color.white, TextAnchor.MiddleCenter);
            style.wordWrap = false;
            foreach (var tag in tags)
            {
                var screen = view.WorldToScreenPoint(tag.At);
                if (screen.z <= 0) continue;
                var content = new GUIContent(tag.Text);
                float wide = style.CalcSize(content).x + 14;
                var area = new Rect(screen.x / scale - wide / 2, (Screen.height - screen.y) / scale - 30, wide, 23);
                // Stack labels that would cover each other.
                for (int pass = 0; pass < placed.Count; pass++)
                    foreach (var other in placed)
                        if (area.Overlaps(other)) area.y = other.y - area.height - 2;
                placed.Add(area);
                MeadowUi.Fill(area, MeadowUi.Ink);
                style.normal.textColor = tag.Color;
                GUI.Label(area, content, style);
            }
        }

        void DrawHelp()
        {
            var plate = new Rect(14, 14, 430, 156);
            MeadowUi.Plate(plate);
            MeadowUi.Head(new Rect(28, 22, 400, 30), $"BOX  {Mass:0} kg", 26, MeadowUi.Paper);
            MeadowUi.Text(new Rect(28, 56, 410, 112),
                "Walk into it, or hold E to push harder.  G kick\n" +
                $"I slippery ({(slippery ? "on" : "off")}),  T slow motion ({(slow ? "on" : "off")})\n" +
                $"V arrows: {Views[mode]}\n" +
                "WASD move, mouse look, R reset, H hide this\n" +
                "1 flat,  2 gentle slope,  3 steep slope",
                16, MeadowUi.Muted);
        }

        // Speed against time for the last six seconds.
        void DrawGraph(float width, float height)
        {
            var plate = new Rect(width - 274, height - 134, 260, 120);
            MeadowUi.Plate(plate);
            float peak = 4;
            foreach (var value in speeds) peak = Mathf.Max(peak, value);
            MeadowUi.Head(new Rect(plate.x + 12, plate.y + 8, 240, 24),
                $"SPEED  {box.linearVelocity.magnitude:0.0} m/s", 19, VelocityColor);
            MeadowUi.Text(new Rect(plate.x + 12, plate.y + 10, 236, 20), $"{peak:0} m/s · 6 s", 13,
                MeadowUi.Muted, TextAnchor.UpperRight);
            var graph = new Rect(plate.x + 10, plate.y + 36, 240, 74);
            MeadowUi.Fill(new Rect(graph.x, graph.yMax, graph.width, 1), MeadowUi.Muted);
            for (int i = 0; i < Samples; i++)
            {
                float value = speeds[(newest + 1 + i) % Samples];
                if (value < .05f) continue;
                float tall = value / peak * graph.height;
                MeadowUi.Fill(new Rect(graph.x + i * 2, graph.yMax - tall, 2, 2.5f), VelocityColor);
            }
        }

        void OnDisable() => Time.timeScale = 1;
    }
}
