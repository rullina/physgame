using System.Collections.Generic;
using Meadow.Lesson;
using Meadow.Movement;
using Meadow.Ui;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Meadow.Catapult
{
    /// <summary>
    /// The catapult puzzle, played in third person. Carry stones to the counterweight, climb into the seat,
    /// choose an aim and a release angle and fire. The arm and the launch follow <see cref="CatapultCore"/>;
    /// everything after release is PhysX: the ragdoll, crates, bell, swinging drum and rope bridge.
    /// It starts on Play, over the movement test. Scene and art assets are not edited.
    /// </summary>
    public sealed class CatapultLevel : MonoBehaviour
    {
        const string SceneName = "Meadow";
        const float DrumSwing = 32, AimSpeed = 14, Reach = 1.7f, SeatReach = 1.4f, LoadReach = 2.6f;
        const float TrailStep = .09f, ArrowStep = .36f;

        enum Mode { Walk, Seated, Swing, Flight }

        static readonly string[] Names = { "Land on the dock", "Storm the crate fort", "Ring the bell" };
        static readonly string[] Notes =
        {
            "Your sideways speed never changed. Gravity changed only the up and down speed.",
            "Each extra stone adds less speed. A heavy counterweight has to move itself too.",
            "A heavier explorer leaves the arm more slowly with the same stones and angle."
        };

        MeadowMovementTest movement;
        ExplorerRagdoll explorer;
        OrbitCamera orbit;
        Camera view;
        CatapultSet set;
        CatapultFx fx;
        CatapultSound sound;

        Mode mode;
        float aim, release = 45, armAngle = CatapultCore.RestAngle, clock, launchSpeed, swingAim;
        readonly Stack<Rigidbody> loaded = new Stack<Rigidbody>();
        Rigidbody carried;
        readonly bool[] done = new bool[3];
        int shots;

        // The flight in progress and the last result.
        Vector3 from;
        float flightTime, contactTime, apex, travelled, settle, splashed, lastTrail, lastArrow, lastSpeed, lastRelease;
        bool touched, rang;
        float showResult, showNote, showTitle = 7, warn, shake, slow;
        string note = "";
        bool arrows = true, help = true, hidden;
        readonly List<Transform> trail = new List<Transform>(), oldTrail = new List<Transform>();
        readonly List<GameObject> marks = new List<GameObject>();
        Mesh dot, faintDot, sideArrow, upArrow;
        Material paint;

#if !MEADOW_BENCH // The frame-time capture measures the static scene.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (SceneManager.GetActiveScene().name == SceneName)
                new GameObject("Catapult puzzle").AddComponent<CatapultLevel>();
        }
#endif

        static Vector3 LoadPoint => new Vector3(CatapultCore.Pivot.x, 0, CatapultCore.Pivot.z + .4f);

        // The movement test builds the explorer in its Start, so the level waits for it.
        bool Ready()
        {
            if (set != null) return true;
            movement = Object.FindAnyObjectByType<MeadowMovementTest>();
            if (!movement || !movement.Explorer) return false;
            view = Camera.main;
            var pasture = GameObject.Find("Pasture");
            var terrain = pasture.GetComponent<MeshCollider>();
            paint = pasture.GetComponent<MeshRenderer>().sharedMaterial;
            explorer = movement.Explorer;
            orbit = movement.Orbit;
            movement.Guided = true;
            LessonBase.ListedElsewhere = true;

            set = new CatapultSet(transform, paint, (x, z) =>
                terrain.Raycast(new Ray(new Vector3(x, 20, z), Vector3.down), out var hit, 40) ? hit.point.y : 0);
            movement.Solid.UnionWith(set.Solid);
            fx = new CatapultFx(transform, paint);
            CatapultFx.Grade(view, transform);
            sound = new CatapultSound(view);
            dot = Dot(0xFFF5C8, .1f);
            faintDot = Dot(0x9FB4CC, .065f);
            sideArrow = Pointer(0xFFD21F);
            upArrow = Pointer(0x4FC3FF);
            var drumAway = Quaternion.AngleAxis(DrumSwing, CatapultCore.Forward(CatapultSet.BellAim));
            SwingDrum(drumAway);
            Physics.SyncTransforms();
            Home();
            return true;
        }

        // Starts the pendulum from one side, keeping the hinge at the top.
        void SwingDrum(Quaternion away)
        {
            var body = set.Drum;
            var hinge = body.transform.TransformPoint(body.GetComponent<HingeJoint>().anchor);
            var at = hinge + away * (body.position - hinge);
            var turn = away * body.rotation;
            body.position = at;
            body.rotation = turn;
            body.transform.SetPositionAndRotation(at, turn);
        }

        Mesh Dot(int color, float size)
        {
            var shapes = new LessonShapes();
            shapes.Box(Vector3.zero, Vector3.one * size, LessonShapes.Paint(color, LessonShapes.Flat),
                Quaternion.Euler(45, 45, 0));
            return shapes.Build("Dot");
        }

        // A one meter arrow along local +z.
        Mesh Pointer(int color)
        {
            var shapes = new LessonShapes();
            var paintColor = LessonShapes.Paint(color, LessonShapes.Flat);
            shapes.Box(new Vector3(0, 0, .39f), new Vector3(.06f, .06f, .78f), paintColor, Quaternion.identity);
            var tip = new Vector3(0, 0, 1);
            var corners = new[]
            {
                new Vector3(.13f, 0, .74f), new Vector3(0, .13f, .74f), new Vector3(-.13f, 0, .74f),
                new Vector3(0, -.13f, .74f)
            };
            for (int i = 0; i < 4; i++)
                shapes.Triangle(corners[i], corners[(i + 1) % 4], tip, paintColor, new Vector3(0, 0, .8f));
            shapes.Quad(corners[0], corners[1], corners[2], corners[3], paintColor, new Vector3(0, 0, .8f));
            return shapes.Build("Arrow");
        }

        // ---- Moving between the ground, the seat and the air ------------------------------

        void Home()
        {
            var at = new Vector3(-1.6f, 0, 1.4f);
            at.y = Ground(at.x, at.z);
            explorer.Teleport(at, 12);
            Walk(8, 13);
        }

        float Ground(float x, float z) =>
            GameObject.Find("Pasture").GetComponent<MeshCollider>()
                .Raycast(new Ray(new Vector3(x, 20, z), Vector3.down), out var hit, 40) ? hit.point.y : 0;

        void Walk(float yaw, float pitch)
        {
            mode = Mode.Walk;
            LessonBase.Blocked = false;
            movement.enabled = true;
            orbit.enabled = true;
            orbit.Snap(yaw, pitch);
            view.fieldOfView = 50;
        }

        void Sit()
        {
            mode = Mode.Seated;
            LessonBase.Blocked = true;
            movement.enabled = false;
            orbit.enabled = false;
            explorer.Wish = Vector3.zero;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            showResult = showNote = showTitle = 0;
            sound.Play(sound.Knock);
        }

        void StandUp()
        {
            var side = CatapultCore.Tip(CatapultCore.RestAngle, aim) +
                       Quaternion.Euler(0, aim, 0) * new Vector3(-1.3f, 0, -.4f);
            side.y = Ground(side.x, side.z);
            explorer.Teleport(side, aim);
            Walk(aim, 14);
        }

        void Fire()
        {
            // The arm has to be wound all the way down first.
            if (armAngle != CatapultCore.RestAngle) return;
            launchSpeed = CatapultCore.LaunchSpeed(loaded.Count, release, explorer.Profile.Mass, -Physics.gravity.y);
            if (launchSpeed <= 0)
            {
                warn = 3;
                sound.Play(sound.Creak);
                return;
            }
            mode = Mode.Swing;
            clock = 0;
            swingAim = aim;
            sound.Play(sound.Creak);
        }

        void Loose()
        {
            mode = Mode.Flight;
            shots++;
            var velocity = CatapultCore.LaunchVelocity(release, swingAim, launchSpeed);
            explorer.Launch(velocity);
            from = CatapultCore.ReleasePoint(release, swingAim);
            flightTime = contactTime = travelled = settle = splashed = lastTrail = lastArrow = 0;
            apex = from.y;
            touched = rang = false;
            lastSpeed = launchSpeed;
            lastRelease = release;
            sound.Play(sound.Launch);
            shake = .25f;
            fx.Burst(CatapultCore.ShortEnd(armAngle, swingAim) + Vector3.down * 1.3f, 0xC9B28A, 14, 2.5f, .12f, .8f);

            foreach (var mark in oldTrail) Destroy(mark.gameObject);
            oldTrail.Clear();
            foreach (var mark in trail)
            {
                mark.GetComponent<MeshFilter>().sharedMesh = faintDot;
                oldTrail.Add(mark);
            }
            trail.Clear();
            foreach (var mark in marks) Destroy(mark);
            marks.Clear();
        }

        // ---- Carrying stones --------------------------------------------------------------

        Rigidbody NearestStone()
        {
            Rigidbody best = null;
            float near = Reach;
            foreach (var stone in set.Stones)
            {
                if (!stone.gameObject.activeSelf) continue;
                float d = Vector3.Distance(stone.position, explorer.Feet + Vector3.up * .5f);
                if (d >= near) continue;
                near = d;
                best = stone;
            }
            return best;
        }

        bool Near(Vector3 point, float reach)
        {
            var off = explorer.Feet - point;
            off.y = 0;
            return off.magnitude < reach;
        }

        void PickUp(Rigidbody stone)
        {
            carried = stone;
            stone.isKinematic = true;
            stone.interpolation = RigidbodyInterpolation.None;
            stone.GetComponent<Collider>().enabled = false;
            sound.Play(sound.Knock);
        }

        void PutDown()
        {
            var facing = Quaternion.Euler(0, explorer.Facing, 0);
            var at = explorer.Feet + facing * new Vector3(0, .65f, .9f);
            carried.transform.position = carried.position = at;
            carried.GetComponent<Collider>().enabled = true;
            carried.isKinematic = false;
            carried.interpolation = RigidbodyInterpolation.Interpolate;
            carried = null;
        }

        void LoadStone()
        {
            loaded.Push(carried);
            carried.gameObject.SetActive(false);
            carried = null;
            set.Loaded[loaded.Count - 1].gameObject.SetActive(true);
            sound.Play(sound.Thud);
            fx.Burst(set.Basket.position + Vector3.down, 0xC9B28A, 8, 1.5f, .1f, .6f);
        }

        void UnloadStone()
        {
            set.Loaded[loaded.Count - 1].gameObject.SetActive(false);
            var stone = loaded.Pop();
            stone.gameObject.SetActive(true);
            PickUp(stone);
        }

        /// <summary>What E does right now, or null.</summary>
        string Offer(bool act)
        {
            if (mode != Mode.Walk) return null;
            var seat = CatapultCore.Tip(CatapultCore.RestAngle, aim);
            if (carried)
            {
                if (Near(LoadPoint, LoadReach))
                {
                    if (act) LoadStone();
                    return "Load the 150 kg stone";
                }
                if (act) PutDown();
                return "Put the stone down";
            }
            if (Near(seat, SeatReach) && Mathf.Abs(explorer.Feet.y - seat.y) < 1.2f)
            {
                if (act) Sit();
                return "Climb into the seat";
            }
            var stone = NearestStone();
            if (stone)
            {
                if (act) PickUp(stone);
                return "Pick up the stone";
            }
            if (loaded.Count > 0 && Near(LoadPoint, LoadReach))
            {
                if (act) UnloadStone();
                return "Take a stone back out";
            }
            return null;
        }

        // ---- Each frame -------------------------------------------------------------------

        void Update()
        {
            if (!Ready()) return;
            float dt = Time.deltaTime, real = Time.unscaledDeltaTime;
            var keys = Keyboard.current;
            var pad = Gamepad.current;

            // A lesson opened with G or P takes the screen. The level hides until it closes.
            if (LessonBase.AnyOpen != hidden)
            {
                hidden = LessonBase.AnyOpen;
                foreach (var renderer in GetComponentsInChildren<Renderer>()) renderer.enabled = !hidden;
                // A goal's slow motion must not carry into the lesson: nothing here would end it.
                slow = 0;
                Time.timeScale = 1;
            }
            if (hidden) return;

            showResult -= dt;
            showNote -= dt;
            showTitle -= dt;
            warn -= dt;
            shake = Mathf.MoveTowards(shake, 0, real);
            if (slow > 0)
            {
                slow -= real;
                Time.timeScale = slow > 0 ? .3f : 1;
            }

            if (keys != null)
            {
                if (keys.vKey.wasPressedThisFrame)
                {
                    arrows = !arrows;
                    foreach (var mark in marks) mark.SetActive(arrows);
                }
                if (keys.hKey.wasPressedThisFrame) help = !help;
            }
            bool use = keys != null && keys.eKey.wasPressedThisFrame || pad != null && pad.buttonWest.wasPressedThisFrame;
            bool back = keys != null && keys.rKey.wasPressedThisFrame || pad != null && pad.selectButton.wasPressedThisFrame;

            switch (mode)
            {
                case Mode.Walk:
                    if (use) Offer(true);
                    if (back)
                    {
                        if (carried) PutDown();
                        set.Tidy(carried);
                        Home();
                    }
                    else if (explorer.Feet.y < CatapultSet.Water - .5f)
                    {
                        Splash();
                        if (carried) PutDown();
                        set.Tidy(carried);
                        Home();
                    }
                    break;

                case Mode.Seated:
                    Aim(keys, pad, dt);
                    bool fire = keys != null && keys.spaceKey.wasPressedThisFrame ||
                                pad != null && pad.buttonSouth.wasPressedThisFrame;
                    if (use || back) StandUp();
                    else if (fire) Fire();
                    break;

                case Mode.Swing:
                    clock += dt;
                    armAngle = CatapultCore.SwingAngle(release, launchSpeed, clock);
                    if (clock >= CatapultCore.SwingTime(release, launchSpeed)) Loose();
                    break;

                case Mode.Flight:
                    Fly(dt);
                    if (back) Home();
                    break;
            }

            if (carried)
            {
                var facing = Quaternion.Euler(0, explorer.Facing, 0);
                carried.transform.SetPositionAndRotation(explorer.Feet + facing * new Vector3(0, .75f, .65f), facing);
            }
            // After a shot the arm carries on, then the crew winds it back down.
            if (mode != Mode.Swing)
            {
                clock += dt;
                float target = mode == Mode.Flight && flightTime < 1 ? 95 : CatapultCore.RestAngle;
                armAngle = Mathf.MoveTowards(armAngle, target, (target < armAngle ? 110 : 45) * dt);
            }
            Pose();
            fx.Tick(Time.time, dt);
            sound.Wind(mode == Mode.Flight ? explorer.Velocity.magnitude : 0, real);
            for (int i = 0; i < set.Flags.Length; i++)
                set.Flags[i].localRotation = Quaternion.Euler(0, 14 * Mathf.Sin(Time.time * 3 + i), 0);
        }

        void Aim(Keyboard keys, Gamepad pad, float dt)
        {
            float turn = 0;
            int step = 0;
            if (keys != null)
            {
                if (keys.aKey.isPressed || keys.leftArrowKey.isPressed) turn -= 1;
                if (keys.dKey.isPressed || keys.rightArrowKey.isPressed) turn += 1;
                if (keys.wKey.wasPressedThisFrame || keys.upArrowKey.wasPressedThisFrame) step = 1;
                if (keys.sKey.wasPressedThisFrame || keys.downArrowKey.wasPressedThisFrame) step = -1;
                if (keys.tabKey.wasPressedThisFrame)
                    explorer.Use(explorer.Profile.Name == "Nimble" ? MovementProfile.Heavy() : MovementProfile.Nimble());
            }
            if (pad != null)
            {
                if (Mathf.Abs(pad.leftStick.ReadValue().x) > .2f) turn = pad.leftStick.ReadValue().x;
                if (pad.dpad.up.wasPressedThisFrame) step = 1;
                if (pad.dpad.down.wasPressedThisFrame) step = -1;
            }
            aim = Mathf.Clamp(aim + turn * AimSpeed * dt, -CatapultCore.MaxAim, CatapultCore.MaxAim);
            if (step == 0) return;
            float next = Mathf.Clamp(release + step * CatapultCore.ReleaseStep, CatapultCore.MinRelease,
                CatapultCore.MaxRelease);
            if (next != release) sound.Play(sound.Knock, .5f);
            release = next;
        }

        // Puts the catapult where the current aim and arm angle say.
        void Pose()
        {
            float heading = mode == Mode.Swing ? swingAim : aim;
            var flat = Quaternion.Euler(0, heading, 0);
            set.Turntable.localRotation = flat;
            set.Arm.SetPositionAndRotation(CatapultCore.Pivot, Quaternion.Euler(-armAngle, heading, 0));
            var seat = CatapultCore.Tip(armAngle, heading);
            set.SeatRoot.SetPositionAndRotation(seat, flat);
            set.Basket.SetPositionAndRotation(CatapultCore.ShortEnd(armAngle, heading), flat);
            if (mode == Mode.Seated || mode == Mode.Swing)
                explorer.Hold(seat + Vector3.up * CatapultCore.SeatHeight, flat);
        }

        void Splash()
        {
            var at = explorer.Feet;
            at.y = CatapultSet.Water + .1f;
            fx.Burst(at, 0xE8FBFF, 40, 7, .17f, 1.1f);
            sound.Play(sound.Splash);
            shake = .2f;
        }

        void Fly(float dt)
        {
            flightTime += dt;
            var at = explorer.Center;
            apex = Mathf.Max(apex, at.y);
            if (splashed > 0)
            {
                splashed -= dt;
                if (splashed <= 0)
                {
                    set.Tidy(carried);
                    Home();
                }
                return;
            }
            if (!touched)
            {
                var path = at - from;
                path.y = 0;
                travelled = path.magnitude;
                contactTime = flightTime;
                if (flightTime - lastTrail >= TrailStep)
                {
                    lastTrail = flightTime;
                    var mark = LessonShapes.Show("Trail", dot, paint, transform, false).transform;
                    mark.position = at;
                    trail.Add(mark);
                }
                if (flightTime - lastArrow >= ArrowStep)
                {
                    lastArrow = flightTime;
                    var velocity = explorer.Velocity;
                    Mark(sideArrow, at, new Vector3(velocity.x, 0, velocity.z));
                    Mark(upArrow, at, new Vector3(0, velocity.y, 0));
                }
                if (!explorer.Ballistic || explorer.Grounded)
                {
                    touched = true;
                    showResult = 9;
                    sound.Play(sound.Thud);
                    shake = .35f;
                    fx.Burst(explorer.Feet, 0xC9B28A, 18, 3, .14f, .9f);
                }
            }

            if (!rang && Vector3.Distance(at, set.BellCenter) < CatapultSet.BellReach)
            {
                rang = true;
                sound.Play(sound.Bell);
                set.Bell.AddForce(explorer.Velocity * .3f, ForceMode.VelocityChange);
                Win(2, set.BellCenter);
            }
            if (!explorer.Ballistic || explorer.Grounded)
            {
                if (On(set.DockCenter, CatapultSet.DockAim, CatapultSet.DockHalf)) Win(0, at);
                if (On(set.FortCenter, CatapultSet.FortAim, CatapultSet.FortHalf)) Win(1, at);
            }

            if (at.y < CatapultSet.Water + .2f)
            {
                Splash();
                splashed = 1.6f;
                showResult = 6;
                return;
            }
            settle = touched && explorer.Velocity.magnitude < 1 ? settle + dt : 0;
            if (settle > 1.2f || flightTime > 12)
            {
                // Walk on from wherever the explorer ended up.
                var facing = explorer.Facing;
                Walk(facing, 18);
            }
        }

        bool On(Vector3 deck, float heading, float half)
        {
            var off = Quaternion.Euler(0, -heading, 0) * (explorer.Center - deck);
            return Mathf.Abs(off.x) < half && Mathf.Abs(off.z) < half && off.y > 0 && off.y < 1.8f;
        }

        void Win(int goal, Vector3 at)
        {
            if (done[goal]) return;
            done[goal] = true;
            note = Notes[goal];
            showNote = 10;
            slow = .9f;
            sound.Play(sound.Chime);
            foreach (var color in new[] { 0xFFBF15, 0xE43B22, 0x35D0C0, 0xFFF5C8 })
                fx.Burst(at + Vector3.up * 1.5f, color, 22, 7, .14f, 2.4f, 3);
        }

        void Mark(Mesh mesh, Vector3 at, Vector3 velocity)
        {
            float length = velocity.magnitude * .12f;
            if (length < .12f) return;
            var mark = LessonShapes.Show("Velocity", mesh, paint, transform, false);
            mark.transform.SetPositionAndRotation(at, Quaternion.LookRotation(velocity.normalized,
                Mathf.Abs(velocity.normalized.y) > .99f ? Vector3.forward : Vector3.up));
            mark.transform.localScale = new Vector3(1, 1, length);
            mark.SetActive(arrows);
            marks.Add(mark);
        }

        // The drum is a free pendulum. A gentle push along its motion replaces what friction and hits take away.
        void FixedUpdate()
        {
            if (set == null) return;
            var body = set.Drum;
            var joint = body.GetComponent<HingeJoint>();
            var arm = body.worldCenterOfMass - body.transform.TransformPoint(joint.anchor);
            var velocity = body.linearVelocity;
            float gravity = -Physics.gravity.y, length = arm.magnitude;
            float energy = .5f * velocity.sqrMagnitude + gravity * (length + arm.y);
            float wanted = gravity * length * (1 - Mathf.Cos(DrumSwing * Mathf.Deg2Rad));
            var along = velocity.sqrMagnitude > .01f ? velocity.normalized : set.DrumSideways;
            if (energy < wanted * .97f) body.AddForce(along * .35f, ForceMode.Acceleration);
            else if (energy > wanted * 1.25f) body.AddForce(along * -.35f, ForceMode.Acceleration);
        }

        // ---- Camera -----------------------------------------------------------------------

        void LateUpdate()
        {
            if (set == null || hidden) return;
            float dt = Time.unscaledDeltaTime;
            if (mode == Mode.Seated || mode == Mode.Swing)
            {
                var forward = CatapultCore.Forward(mode == Mode.Swing ? swingAim : aim);
                var right = Vector3.Cross(Vector3.up, forward);
                var seat = CatapultCore.Tip(CatapultCore.RestAngle, mode == Mode.Swing ? swingAim : aim);
                // Over the shoulder, a little to the right so the arm does not hide the water.
                Chase(seat - forward * 4.4f + right * 3.1f + Vector3.up * 4f,
                    seat + forward * 6.5f + right * .2f, 58, 6 * dt);
            }
            else if (mode == Mode.Flight)
            {
                var at = explorer.Center;
                var ahead = CatapultCore.Forward(swingAim);
                var right = Vector3.Cross(Vector3.up, ahead);
                if (splashed > 0) return;
                var eye = at - ahead * (touched ? 6.5f : 5.5f) + right * 1.4f + Vector3.up * (touched ? 3 : 1.9f);
                var look = at + explorer.Velocity * .22f;
                Chase(eye, look, Mathf.Lerp(52, 68, Mathf.InverseLerp(6, 16, explorer.Velocity.magnitude)), 8 * dt);
            }
            if (shake > 0) view.transform.position += Random.insideUnitSphere * (shake * .18f);
        }

        void Chase(Vector3 eye, Vector3 look, float angle, float ease)
        {
            float part = 1 - Mathf.Exp(-ease);
            var at = Vector3.Lerp(view.transform.position, eye, part);
            var turn = Quaternion.Slerp(view.transform.rotation, Quaternion.LookRotation(look - at), part);
            view.transform.SetPositionAndRotation(at, turn);
            view.fieldOfView = Mathf.Lerp(view.fieldOfView, angle, part);
        }

        void OnDisable()
        {
            Time.timeScale = 1;
            // Statics outlive Play Mode here, because domain reload is off.
            LessonBase.Blocked = LessonBase.ListedElsewhere = false;
        }

        // ---- Screen -----------------------------------------------------------------------

        void OnGUI()
        {
            if (set == null || hidden) return;
            float scale = MeadowUi.Begin(out float width, out float height);
            GoalCard();
            if (mode != Mode.Flight && showTitle <= 0) GoalTags(scale);
            if (mode == Mode.Seated || mode == Mode.Swing) SeatPanel(width, height);
            else if (mode == Mode.Walk)
            {
                var offer = Offer(false);
                if (offer != null) MeadowUi.Prompt(width / 2, height - 108, "E", offer);
                if (help) Help(width, height,
                    "WASD move    Shift run    Space jump    Q flop    E use    R back to the catapult    " +
                    "Tab weight    C explorer    X outfit    G sled    P pumpkin    H hide");
            }
            if (showResult > 0 && lastSpeed > 0) Result(width);
            if (showNote > 0) Note(width, height);
            else if (showTitle > 0) Title(width, height);
        }

        void GoalCard()
        {
            int won = 0;
            foreach (bool goal in done)
                if (goal) won++;
            var card = new Rect(24, 24, 318, 168);
            MeadowUi.Plate(card);
            MeadowUi.Head(new Rect(42, 34, 290, 34), "GORGE CROSSING", 27, MeadowUi.Paper);
            MeadowUi.Text(new Rect(42, 66, 290, 22),
                won == 3 ? $"All three, in {shots} shots" : $"Goals {won} of 3     Shots {shots}", 15, MeadowUi.Muted);
            for (int i = 0; i < 3; i++)
            {
                float y = 98 + i * 28;
                MeadowUi.Fill(new Rect(44, y + 4, 14, 14), done[i] ? MeadowUi.Green : new Color(1, 1, 1, .22f));
                MeadowUi.Text(new Rect(68, y, 260, 24), Names[i], 18, done[i] ? MeadowUi.Green : MeadowUi.Paper);
            }
        }

        // Name and range over each goal. The range is what a player needs to reason about a shot.
        void GoalTags(float scale)
        {
            var spots = new[]
            {
                (set.DockCenter + Vector3.up * 2.9f, "DOCK", CatapultSet.DockDistance),
                (set.FortCenter + Vector3.up * 3.6f, "CRATE FORT", CatapultSet.FortDistance),
                (set.BellCenter + Vector3.up * 4.3f, "BELL", CatapultSet.BellDistance)
            };
            for (int i = 0; i < spots.Length; i++)
            {
                var (world, name, range) = spots[i];
                var screen = view.WorldToScreenPoint(world);
                if (screen.z <= 0 || done[i]) continue;
                float x = screen.x / scale, y = Mathf.Max(30, (Screen.height - screen.y) / scale);
                MeadowUi.Fill(new Rect(x - 62, y - 23, 124, 45), new Color(.055f, .075f, .11f, .7f));
                MeadowUi.Head(new Rect(x - 62, y - 23, 124, 24), name, 19, MeadowUi.Amber, TextAnchor.MiddleCenter);
                MeadowUi.Text(new Rect(x - 62, y, 124, 20), $"{range:0} m out", 14, MeadowUi.Paper,
                    TextAnchor.MiddleCenter);
            }
        }

        void SeatPanel(float width, float height)
        {
            float left = width / 2 - 390, top = height - 176;
            MeadowUi.Plate(new Rect(left, top, 780, 152));
            void Dial(int column, string label, string value, string keys)
            {
                float x = left + column * 195;
                MeadowUi.Text(new Rect(x, top + 14, 195, 20), label, 13, MeadowUi.Muted, TextAnchor.MiddleCenter);
                MeadowUi.Head(new Rect(x, top + 34, 195, 46), value, 42, MeadowUi.Paper, TextAnchor.MiddleCenter);
                MeadowUi.Text(new Rect(x, top + 82, 195, 22), keys, 15, MeadowUi.Amber, TextAnchor.MiddleCenter);
            }
            float heading = Mathf.Round(aim);
            Dial(0, "COUNTERWEIGHT", $"{CatapultCore.Counterweight(loaded.Count):0} kg", $"{loaded.Count} of 6 stones");
            Dial(1, "RELEASE ANGLE", $"{release:0}°", "W  S");
            Dial(2, "AIM", heading == 0 ? "0°" : $"{Mathf.Abs(heading):0}° {(heading < 0 ? "left" : "right")}", "A  D");
            Dial(3, "EXPLORER", $"{explorer.Profile.Mass:0} kg", "Tab");
            bool heavy = warn > 0;
            bool winding = mode == Mode.Seated && armAngle != CatapultCore.RestAngle;
            MeadowUi.Text(new Rect(left, top + 118, 780, 24),
                heavy ? "Too light: the arm cannot lift you. Climb out and load more stones."
                    : winding ? "Winding the arm back down..."
                    : "Space fires the catapult.     E climbs out.",
                17, heavy ? MeadowUi.Amber : MeadowUi.Paper, TextAnchor.MiddleCenter);
        }

        void Result(float width)
        {
            float left = width - 352;
            MeadowUi.Plate(new Rect(left, 24, 328, 168));
            MeadowUi.Head(new Rect(left + 18, 34, 300, 30), "LAST SHOT", 22, MeadowUi.Amber);
            void Row(int line, string label, string value)
            {
                MeadowUi.Text(new Rect(left + 18, 68 + line * 23, 200, 22), label, 16, MeadowUi.Muted);
                MeadowUi.Text(new Rect(left + 18, 68 + line * 23, 292, 22), value, 16, MeadowUi.Paper,
                    TextAnchor.UpperRight);
            }
            Row(0, "Left the arm at", $"{lastSpeed:0.0} m/s, {lastRelease:0}°");
            Row(1, "Highest point", $"{apex - CatapultSet.Water:0.0} m over water");
            Row(2, "Flew", $"{travelled:0.0} m in {contactTime:0.0} s");
            MeadowUi.Text(new Rect(left + 18, 146, 300, 36),
                "Yellow: sideways speed. Blue: up or down. V hides them.", 13, MeadowUi.Muted);
        }

        void Note(float width, float height)
        {
            var area = new Rect(width / 2 - 330, 24 + (mode == Mode.Seated ? 0 : height * .14f), 660, 86);
            MeadowUi.Plate(area);
            MeadowUi.Head(new Rect(area.x, area.y + 8, area.width, 30),
                done[0] && done[1] && done[2] ? "GORGE CONQUERED" : "GOAL COMPLETE", 26, MeadowUi.Green,
                TextAnchor.MiddleCenter);
            MeadowUi.Text(new Rect(area.x + 20, area.y + 46, area.width - 40, 30), note, 17, MeadowUi.Paper,
                TextAnchor.MiddleCenter);
        }

        void Title(float width, float height)
        {
            float fade = Mathf.Clamp01(showTitle);
            float top = height * .2f;
            var shade = new Color(0, 0, 0, .55f * fade);
            var paper = MeadowUi.Paper;
            paper.a = fade;
            var amber = MeadowUi.Amber;
            amber.a = fade;
            MeadowUi.Head(new Rect(3, top + 3, width, 90), "GORGE CROSSING", 76, shade, TextAnchor.MiddleCenter);
            MeadowUi.Head(new Rect(0, top, width, 90), "GORGE CROSSING", 76, paper, TextAnchor.MiddleCenter);
            MeadowUi.Fill(new Rect(width / 2 - 90, top + 92, 180, 3), amber);
            MeadowUi.Text(new Rect(2, top + 106, width, 30), "Load the catapult. Be the ammunition.", 22, shade,
                TextAnchor.MiddleCenter);
            MeadowUi.Text(new Rect(0, top + 104, width, 30), "Load the catapult. Be the ammunition.", 22, paper,
                TextAnchor.MiddleCenter);
        }

        static void Help(float width, float height, string text)
        {
            MeadowUi.Fill(new Rect(0, height - 34, width, 34), new Color(.055f, .075f, .11f, .7f));
            MeadowUi.Text(new Rect(0, height - 34, width, 34), text, 14, MeadowUi.Paper, TextAnchor.MiddleCenter);
        }
    }
}
