#if PHYSGAME_TRIALS
using Meadow.Ui;
using Meadow.Vehicle;
using Meadow.Winter;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Physgame.Trials
{
    // Winter owns the driver, suspension, tyres and camera. Sample after TruckController.FixedUpdate.
    [DefaultExecutionOrder(300), DisallowMultipleComponent]
    public sealed class DeliveryTrial : MonoBehaviour
    {
        const float Lane = 146, StartX = 36, Target = 74, HalfLength = 2, HalfWidth = 2;
        static readonly Vector3 Bed = new Vector3(0, 1.18f, -1.47f);
        static readonly Quaternion Backwards = Quaternion.Euler(0, 180, 0);
        static readonly Color Coral = new Color(1, .56f, .43f);
        enum Phase { Waiting, Rolling, Braking, Result }

        TruckController truck;
        Rigidbody cargo;
        FixedJoint belt;
        Material paint;
        PhysicsMaterial grip;
        GameObject harness, gate;
        Transform friend;
        Vector3 perch, last;
        Mesh straps, ribbons;
        readonly GameObject[] tracks = new GameObject[2];
        Phase phase;
        bool secured, fast, wasDriving, delivered;
        float startBrake, entrySpeed, distance, peak, parked, finishedAt, releaseUntil;
        string title, hint, loss;

        void Start()
        {
            truck = FindAnyObjectByType<TruckController>();
            var map = FindAnyObjectByType<WinterMap>();
            if (!truck || !truck.Body || !map || !map.surface)
            {
                Debug.LogWarning("Delivery needs Winter's truck and surface shader.");
                enabled = false;
                return;
            }
            paint = new Material(map.surface);
            paint.SetTexture("_Detail", map.detail);
            BuildGoal();
            BuildPassenger();
            Load();
            wasDriving = !truck.ExternalControl;
        }

        void BuildPassenger()
        {
            var snow = WinterProps.Spawn(WinterProps.Kind.Snowman, 0, null,
                truck.transform.TransformPoint(Bed), 0, .94f, paint);
            snow.name = "Snow passenger";
            // Replace the scenery capsule's rounded foot with a flat patch of packed snow.
            // The lower ball can roll once the patch tips past its edge.
            var body = snow.GetComponent<CapsuleCollider>();
            body.center = Vector3.up * 1.22f;
            body.height = 1.26f;
            body.radius = .32f;
            var baseBall = snow.AddComponent<SphereCollider>();
            baseBall.center = Vector3.up * .405f;
            baseBall.radius = .465f;
            var foot = snow.AddComponent<BoxCollider>();
            foot.center = Vector3.up * .005f;
            foot.size = new Vector3(.71f, .18f, .77f);
            grip = new PhysicsMaterial("Packed snow")
            {
                staticFriction = .68f, dynamicFriction = .36f,
                frictionCombine = PhysicsMaterialCombine.Average
            };
            body.sharedMaterial = baseBall.sharedMaterial = foot.sharedMaterial = grip;
            cargo = snow.AddComponent<Rigidbody>();
            cargo.mass = 62;
            cargo.centerOfMass = Vector3.up * .78f;
            cargo.solverIterations = 14;
            cargo.solverVelocityIterations = 5;
            cargo.maxDepenetrationVelocity = 3;
            cargo.interpolation = RigidbodyInterpolation.Interpolate;
            cargo.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            var web = new MeshSink { Channel = MeshSink.Fibre };
            var gold = MeshSink.Hex(0xFFB224);
            var ink = MeshSink.Hex(0x303944);
            for (int side = -1; side <= 1; side += 2)
            {
                // A shoulder strap wraps the chest, then hooks onto the bed's rear and front posts.
                var a = new Vector3(.96f * side, .5f, .69f);
                var b = new Vector3(.18f * side, 1.12f, .32f);
                var c = new Vector3(.18f * side, 1.21f, 0);
                var d = new Vector3(.18f * side, 1.12f, -.32f);
                var e = new Vector3(.96f * side, .5f, -1.11f);
                Strap(a, b); Strap(b, c); Strap(c, d); Strap(d, e);
                web.Box(Vector3.Lerp(a, b, .56f), new Vector3(.17f, .12f, .1f), ink,
                    Quaternion.LookRotation(b - a));
            }
            void Strap(Vector3 a, Vector3 b) => web.Box((a + b) * .5f,
                new Vector3(.105f, .052f, Vector3.Distance(a, b) + .025f), gold, Quaternion.LookRotation(b - a));
            straps = web.Build("Gold straps");
            harness = Display(straps, snow.transform);
        }

        GameObject Display(Mesh mesh, Transform parent)
        {
            var item = new GameObject(mesh.name);
            item.transform.SetParent(parent, false);
            item.AddComponent<MeshFilter>().sharedMesh = mesh;
            item.AddComponent<MeshRenderer>().sharedMaterial = paint;
            return item;
        }

        void Load()
        {
            var car = truck.Body;
            var at = car.position + car.rotation * Bed;
            cargo.position = at;
            cargo.rotation = car.rotation * Backwards;
            cargo.transform.SetPositionAndRotation(cargo.position, cargo.rotation);
            cargo.linearVelocity = car.GetPointVelocity(at);
            cargo.angularVelocity = car.angularVelocity;
            Physics.SyncTransforms();
            if (secured && !belt)
            {
                belt = cargo.gameObject.AddComponent<FixedJoint>();
                belt.autoConfigureConnectedAnchor = false;
                belt.anchor = Vector3.zero;
                belt.connectedBody = car;
                belt.connectedAnchor = Bed;
                belt.enableCollision = false;
            }
            else if (!secured && belt) Destroy(belt);
            harness.SetActive(secured);
            cargo.WakeUp();
        }

        void BuildGoal()
        {
            gate = new GameObject("Snowman landing");
            gate.transform.position = new Vector3(Target, WinterLayout.Height(Target, Lane), Lane);
            var sink = new MeshSink { Channel = MeshSink.Fibre };
            Color gold = MeshSink.Hex(0xFFBD22, 1.3f), ink = MeshSink.Hex(0x173748);
            void Box(float x, float y, float z, float w, float h, float d, Color c) =>
                sink.Box(new Vector3(x, y, z), new Vector3(w, h, d), c, Quaternion.identity);
            for (int s = -1; s <= 1; s += 2)
            {
                Box(s * HalfLength, .034f, 0, .17f, .025f, 2 * HalfWidth, gold);
                Box(0, .034f, s * HalfWidth, 2 * HalfLength, .025f, .17f, gold);
                Box(0, 1.7f, s * 3.55f, .1f, 3.4f, .1f, ink);
                for (int i = 0; i < 4; i++)
                    Box(0, 3.3f - i * .24f, s * 3.15f, .07f, .24f, .78f, i % 2 == 0 ? gold : ink);
            }
            ribbons = sink.Build("Gold landing flags");
            Display(ribbons, gate.transform);
            perch = gate.transform.position + new Vector3(-1.6f, .02f, 3.1f);
            friend = WinterProps.Spawn(WinterProps.Kind.Snowman, 0, gate.transform,
                perch, 211, 1.15f, paint).transform;
            friend.GetComponent<Collider>().enabled = false;
        }

        // Two render-only strips let the next approach use the previous braking point as a landmark.
        void MarkStop(float end)
        {
            int side = fast ? 1 : 0;
            ClearTrack(side);
            var sink = new MeshSink();
            var color = MeshSink.Hex(fast ? 0xFF6245 : 0x30F1CD, 1.2f);
            float z = Lane + (fast ? -2.54f : 2.54f);
            Vector3 Point(float x) => new Vector3(x, WinterLayout.Height(x, z) + .05f, z);
            var edge = Vector3.forward * .105f;
            for (float x = startBrake; x < end; x += 1)
            {
                var a = Point(x);
                var b = Point(Mathf.Min(x + 1, end));
                sink.Quad(a - edge, a + edge, b + edge, b - edge, color, Vector3.up);
            }
            sink.Box(Point(startBrake), new Vector3(.14f, .04f, .74f), color, Quaternion.identity);
            sink.Box(Point(end), new Vector3(.34f, .04f, .74f), color, Quaternion.identity);
            tracks[side] = Display(sink.Build(fast ? "45 approach" : "30 approach"), null);
        }

        void ClearTrack(int index)
        {
            var track = tracks[index];
            if (!track) return;
            Destroy(track.GetComponent<MeshFilter>().sharedMesh);
            Destroy(track);
            tracks[index] = null;
        }


        void Update()
        {
            if (!truck || !cargo) return;
            var k = Keyboard.current;
            var p = Gamepad.current;
            bool driving = !truck.ExternalControl;
            bool jump = k != null && (k.digit1Key.wasPressedThisFrame || k.digit2Key.wasPressedThisFrame ||
                k.digit3Key.wasPressedThisFrame || k.digit4Key.wasPressedThisFrame || k.digit5Key.wasPressedThisFrame);
            bool reset = (k != null && k.rKey.wasPressedThisFrame) || (p != null && p.selectButton.wasPressedThisFrame);
            bool exited = wasDriving && !driving;
            wasDriving = driving;
            if ((driving || exited) && (jump || reset))
            {
                // Relocate both ends of a belt before the solver sees a native teleport.
                Load();
                Cancel("Trip reset");
                return;
            }
            if (!driving)
            {
                if (exited) Cancel(null);
                return;
            }

            if (delivered)
            {
                float t = Mathf.Clamp01((Time.time - finishedAt) / 1.2f);
                friend.position = perch + Vector3.up * (.45f * Mathf.Abs(Mathf.Sin(3 * Mathf.PI * t)) * (1 - t));
            }
            bool slow = (k != null && k.jKey.wasPressedThisFrame) || (p != null && p.leftShoulder.wasPressedThisFrame);
            bool quick = (k != null && k.kKey.wasPressedThisFrame) || (p != null && p.rightShoulder.wasPressedThisFrame);
            bool swap = (k != null && k.bKey.wasPressedThisFrame) || (p != null && p.buttonNorth.wasPressedThisFrame);
            bool retry = (k != null && k.tKey.wasPressedThisFrame) || (p != null && p.buttonEast.wasPressedThisFrame);
            if (!slow && !quick && !swap && !retry) return;
            if (truck.Handbrake || Mathf.Abs(truck.Throttle) > .05f)
            {
                releaseUntil = Time.time + 1.4f;
                return;
            }
            if (slow || quick) fast = quick;
            if (swap) secured = !secured;
            Launch();
        }

        void Cancel(string message)
        {
            phase = Phase.Waiting;
            hint = message;
            delivered = false;
            friend.position = perch;
        }

        void Launch()
        {
            truck.Teleport(new Vector3(StartX, WinterLayout.Height(StartX, Lane) + .01f, Lane), 90);
            truck.Body.linearVelocity = Vector3.right * ((fast ? 45 : 30) / 3.6f);
            Load();
            if (Camera.main) TruckCamera.Attach(truck);
            phase = Phase.Rolling;
            last = truck.Body.worldCenterOfMass;
            friend.position = perch;
            delivered = false;
            releaseUntil = entrySpeed = peak = parked = distance = 0;
            title = hint = loss = null;
        }

        // Latch the first spill even if the snowman bounces upright before the truck stops.
        bool CheckPassenger(Rigidbody car)
        {
            var local = Quaternion.Inverse(car.rotation);
            Vector3 offset = local * (cargo.position - car.position) - Bed;
            float lean = Vector3.Angle(local * (cargo.rotation * Vector3.up), Vector3.up);
            peak = Mathf.Max(peak, lean);
            if (loss == null)
            {
                if (Mathf.Abs(offset.x) > .86f || Mathf.Abs(offset.z) > 1.1f || offset.y < -.5f)
                    loss = "OVERBOARD!";
                else if (lean >= 35) loss = "SNOWMAN DOWN!";
                else if (offset.z >= .57f) loss = "SNOWMAN SLID!";
            }
            return lean < 20 && Mathf.Abs(offset.y) < .23f && Mathf.Abs(offset.x) < .65f &&
                   offset.z > -.58f && cargo.angularVelocity.sqrMagnitude < .25f &&
                   cargo.linearVelocity.sqrMagnitude < .16f;
        }


        void FixedUpdate()
        {
            if (!truck || !cargo || phase == Phase.Waiting || phase == Phase.Result) return;
            if (truck.ExternalControl) { Cancel(null); return; }
            var car = truck.Body;
            var here = car.worldCenterOfMass;
            var delta = here - last;
            last = here;
            var velocity = car.linearVelocity;
            float speed = Mathf.Sqrt(velocity.x * velocity.x + velocity.z * velocity.z);
            if (delta.sqrMagnitude > 1 || here.x > 99 || Mathf.Abs(here.z - Lane) > HalfWidth ||
                truck.GroundedWheels != 4 || truck.Tipped)
            {
                Cancel("Stay on the bridge between the rails");
                return;
            }
            if (truck.Throttle > .05f || truck.Speed < -.25f || velocity.x < -.25f)
            {
                Cancel("Coast in without gas or reverse");
                return;
            }

            bool safe = CheckPassenger(car);
            if (phase == Phase.Rolling)
            {
                if (speed < 1)
                {
                    Cancel("No brake applied while moving");
                    return;
                }
                // Match the native service brake cutoff. Handbrake acts on the rear wheels.
                if (!truck.Handbrake && !(truck.Throttle < -.05f && truck.Speed > .6f)) return;
                phase = Phase.Braking;
                startBrake = here.x;
                entrySpeed = speed * 3.6f;
                return;
            }

            // Includes coasting between brake inputs. Never count the frame before the first brake.
            distance += Mathf.Sqrt(delta.x * delta.x + delta.z * delta.z);
            bool still = truck.Holding && speed < .15f && Mathf.Abs(velocity.y) < .15f;
            parked = still ? parked + Time.fixedDeltaTime : 0;
            if (parked < .55f || (!safe && loss == null && parked < 1.5f)) return;

            if (!safe && loss == null) loss = "WOBBLY LANDING";
            float error = here.x - Target;
            bool inside = Mathf.Abs(error) <= HalfLength && Mathf.Abs(car.position.y - gate.transform.position.y) < .5f;
            delivered = inside && loss == null;
            title = loss ?? (inside ? "REUNITED!" : error < 0 ? "TOO SOON" : "SAILED PAST");
            hint = (inside ? "In gold" : $"{Mathf.Abs(error):0.0} m " + (error < 0 ? "short of center" : "past center"))
                + (loss == null ? "    Passenger safe" : "    Passenger lost");
            MarkStop(here.x);
            phase = Phase.Result;
            finishedAt = Time.time;
            Debug.Log($"Delivery {title}  strapped={secured}  brakeX={startBrake:F2}  entry={entrySpeed:F1} km/h  " +
                      $"travel={distance:F2} m  peak={peak:F1} deg  stopX={here.x:F2}");
        }


        void OnGUI()
        {
            if (!truck || !cargo || Event.current.type != EventType.Repaint) return;
            var old = GUI.matrix;
            MeadowUi.Begin(out float width, out _);
            float x = width - 318, y = width < 820 ? 116 : 14;
            bool driving = !truck.ExternalControl;
            bool waiting = phase == Phase.Waiting;
            bool done = phase == Phase.Result;
            Color tint = delivered ? MeadowUi.Green : done || (!waiting && loss != null) ? Coral : MeadowUi.Amber;
            string headline = done ? title : waiting ? "SNOWMAN EXPRESS" : loss ?? "BRIDGE DELIVERY";
            string action = !driving ? "E   Get in beside the truck" :
                waiting ? "Stop in gold with your snowman upright" :
                phase == Phase.Rolling ? (last.x > Target + HalfLength ? "Past the flags    T   Retry" :
                    $"Gold center   {Target - last.x:0.0} m     Space   Brake") :
                "Settle in gold with your passenger";
            if (driving && Time.time < releaseUntil) action = "Release pedals and brake, then retry";
            else if (driving && hint != null) action = hint;
            string ride = secured ? "Strapped" : "Loose";
            string stats = waiting ? $"{ride}     Space   Handbrake     S   Foot brake" :
                entrySpeed > 0 ? $"{ride}    {entrySpeed:0.0} km/h    {distance:0.0} m    Peak {peak:0}°" :
                $"{ride}    Peak lean {peak:0}°    S   Brake, then reverse";
            MeadowUi.Fill(new Rect(x, y, 304, driving ? 133 : 64), MeadowUi.Ink);
            MeadowUi.Fill(new Rect(x, y, 304, 3), tint);
            MeadowUi.Head(new Rect(x + 13, y + 6, 280, 28), headline, 23, tint);
            MeadowUi.Text(new Rect(x + 13, y + 35, 280, 22), action, 16, MeadowUi.Paper);
            if (driving)
            {
                MeadowUi.Text(new Rect(x + 13, y + 59, 280, 21), stats, 15, MeadowUi.Muted);
                MeadowUi.Text(new Rect(x + 13, y + 83, 280, 21), "J   30 km/h       K   45 km/h       T   Retry", 16, MeadowUi.Paper);
                MeadowUi.Text(new Rect(x + 13, y + 106, 280, 21),
                    secured ? "B   Retry loose" : "B   Retry with straps", 15, MeadowUi.Paper);
            }
            GUI.matrix = old;
        }

        void OnDisable()
        {
            if (friend) Cancel(null);
            if (cargo) cargo.gameObject.SetActive(false);
            if (gate) gate.SetActive(false);
            ClearTrack(0);
            ClearTrack(1);
        }

        void OnEnable()
        {
            if (!cargo || !truck) return;
            gate.SetActive(true);
            cargo.gameObject.SetActive(true);
            Load();
        }

        void OnDestroy()
        {
            if (cargo) Destroy(cargo.gameObject);
            if (gate) Destroy(gate);
            if (ribbons) Destroy(ribbons);
            if (straps) Destroy(straps);
            if (paint) Destroy(paint);
            if (grip) Destroy(grip);
        }
    }
}

#endif
