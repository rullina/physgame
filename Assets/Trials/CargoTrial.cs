#if PHYSGAME_TRIALS
using Meadow.Ui;
using Meadow.Vehicle;
using Meadow.Winter;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Physgame.Trials
{
    // WinterExplore still owns entering, leaving, controls and cameras.
    [DefaultExecutionOrder(250)]
    public sealed class CargoTrial : MonoBehaviour
    {
        static readonly Vector3 Bed = new Vector3(0, 1.18f, -1.275f);
        static readonly Quaternion Backwards = Quaternion.Euler(0, 180, 0);
        static readonly Color Coral = new Color(1f, .55f, .44f);
        const float HalfWidth = 3.35f, HalfLength = 6f;

        TruckController truck;
        Rigidbody cargo;
        FixedJoint belt;
        Transform stop;
        GameObject harness;
        Material paint;
        PhysicsMaterial grip;
        Mesh ribbons, straps;
        Camera eye;
        bool secured, arrived, wasDriving, lastSecured;
        float peak, previous = -1, failure, parked, fallen, distance;
        string reason;

        void Start()
        {
            truck = FindAnyObjectByType<TruckController>();
            var map = FindAnyObjectByType<WinterMap>();
            if (!truck || !truck.Body || !map || !map.surface)
            {
                Debug.LogError("Cargo needs Winter's parked truck and surface shader.");
                enabled = false;
                return;
            }
            eye = Camera.main;
            paint = new Material(map.surface);
            paint.SetTexture("_Detail", map.detail);
            BuildStop();
            BuildPassenger();
            Load();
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
            foot.size = new Vector3(.71f, .18f, .91f);
            grip = new PhysicsMaterial("Packed snow")
            {
                staticFriction = .56f, dynamicFriction = .21f,
                frictionCombine = PhysicsMaterialCombine.Average
            };
            body.sharedMaterial = baseBall.sharedMaterial = foot.sharedMaterial = grip;
            cargo = snow.AddComponent<Rigidbody>();
            cargo.mass = 62;
            cargo.centerOfMass = Vector3.up * .72f;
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
                var a = new Vector3(.96f * side, .5f, .91f);
                var b = new Vector3(.18f * side, 1.12f, .32f);
                var c = new Vector3(.18f * side, 1.21f, 0);
                var d = new Vector3(.18f * side, 1.12f, -.32f);
                var e = new Vector3(.96f * side, .5f, -.91f);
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

        void BuildStop()
        {
            var forest = WinterLayout.Places[1];
            stop = new GameObject("Forest reunion").transform;
            stop.SetPositionAndRotation(forest.Position, Quaternion.Euler(0, forest.Facing, 0));
            var flags = new MeshSink { Channel = MeshSink.Fibre };
            var red = MeshSink.Hex(0xF04F30);
            var yellow = MeshSink.Hex(0xFFBE29, 1.45f);
            var dark = MeshSink.Hex(0x23505C);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * (HalfWidth + .3f);
                Vector3 post = new Vector3(x, 0, HalfLength);
                flags.Cone(post - Vector3.up * .5f, .105f, post + Vector3.up * 5.4f, .075f, dark);
                for (int i = 0; i < 5; i++)
                {
                    var edge = post + Vector3.up * (2.45f + i * .56f);
                    flags.Box(edge + Vector3.right * side * .46f, new Vector3(.92f, .56f, .06f),
                        i % 2 == 0 ? red : yellow, Quaternion.identity);
                }
                // Ground markings follow the actual road height.
                for (int i = 0; i < 12; i++)
                {
                    var point = new Vector3(side * HalfWidth, 0, i - HalfLength + .5f);
                    var world = stop.TransformPoint(point);
                    point.y = WinterLayout.Height(world.x, world.z) - stop.position.y + .02f;
                    flags.Box(point, new Vector3(.24f, .048f, .98f), i % 2 == 0 ? red : yellow,
                        Quaternion.identity);
                }
            }
            for (int i = -4; i <= 4; i++)
            {
                var a = new Vector3(i * .8f, 4.7f + .025f * i * i, HalfLength);
                flags.Tri(a + Vector3.left * .4f, a + Vector3.right * .4f, a + Vector3.down * .76f,
                    i % 2 == 0 ? yellow : red, Vector3.back);
                flags.Cone(a + Vector3.left * .41f, .024f, a + Vector3.right * .41f, .024f, dark, 5);
            }
            ribbons = flags.Build("Forest flags");
            Display(ribbons, stop);
            var friend = stop.TransformPoint(new Vector3(4.25f, 0, 2));
            friend.y = WinterLayout.Height(friend.x, friend.z);
            WinterProps.Spawn(WinterProps.Kind.Snowman, 0, stop, friend, forest.Facing - 125, 1.18f, paint);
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
            arrived = false;
            reason = null;
            peak = parked = failure = fallen = 0;
            distance = Vector3.Distance(stop.position, car.position);
        }

        void Retry(bool compare)
        {
            if (peak > .5f || arrived || failure > 0 || distance < 108)
            {
                previous = peak;
                lastSecured = secured;
            }
            if (compare) secured = !secured;
            var camp = WinterLayout.Places[0];
            truck.Teleport(camp.Position + Vector3.up * .1f, camp.Facing);
            Load();
            if (eye && eye.GetComponent<TruckCamera>()) TruckCamera.Attach(truck);
        }

        void LateUpdate()
        {
            if (!cargo || !truck) return;
            bool driving = !truck.ExternalControl;
            var keys = Keyboard.current;
            bool compare = keys != null && keys.bKey.wasPressedThisFrame;
            bool retry = keys != null && keys.tKey.wasPressedThisFrame;
            // Handle native teleports before the next physics step can stretch a joint.
            bool jumped = (driving || wasDriving) && keys != null &&
                (keys.digit1Key.wasPressedThisFrame || keys.digit2Key.wasPressedThisFrame ||
                 keys.digit3Key.wasPressedThisFrame || keys.digit4Key.wasPressedThisFrame ||
                 keys.digit5Key.wasPressedThisFrame);
            bool righted = driving && ((keys != null && keys.rKey.wasPressedThisFrame) ||
                (Gamepad.current != null && Gamepad.current.selectButton.wasPressedThisFrame));
            wasDriving = driving;
            if (driving && (compare || retry || jumped || (failure > 0 && Time.time >= failure)))
            {
                Retry(compare);
                return;
            }
            if (righted || jumped)
            {
                // Righting in place must not count as a successful delivery.
                Load();
                reason = "Back on wheels";
                failure = Time.time + .75f;
                return;
            }
            if (!driving || arrived || failure > 0) return;

            var car = truck.Body;
            var local = Quaternion.Inverse(car.rotation);
            var offset = local * (cargo.position - car.position) - Bed;
            float lean = Vector3.Angle(cargo.rotation * Vector3.up, car.rotation * Vector3.up);
            peak = Mathf.Max(peak, lean);
            var target = stop.InverseTransformPoint(car.position);
            distance = target.magnitude;
            bool spilled = Mathf.Abs(offset.x) > 1.15f || Mathf.Abs(offset.z) > 1.15f || offset.y < -.55f;
            fallen = lean > 54 || truck.Tipped ? fallen + Time.deltaTime : 0;
            if (spilled || fallen > .7f || car.position.y < -12)
            {
                reason = truck.Tipped ? "Truck tipped" : spilled ? "Overboard!" : "Snowman down!";
                failure = Time.time + 1.75f;
                return;
            }
            bool inside = Mathf.Abs(target.x) < HalfWidth && Mathf.Abs(target.z) < HalfLength &&
                Mathf.Abs(target.y) < 1;
            bool upright = lean < 44 && !truck.Tipped && Mathf.Abs(offset.y) < .45f;
            parked = inside && upright && car.linearVelocity.sqrMagnitude < .64f && truck.GroundedWheels >= 3
                ? parked + Time.deltaTime : 0;
            arrived = parked >= .55f;
        }

        void OnGUI()
        {
            if (!cargo || !truck || Event.current.type != EventType.Repaint) return;
            var before = GUI.matrix;
            float scale = MeadowUi.Begin(out float width, out float height);
            bool driving = !truck.ExternalControl;
            float x = width - 294, y = width < 790 ? 118 : 16;
            var tint = arrived ? MeadowUi.Green : failure > 0 ? Coral : MeadowUi.Amber;
            string title = arrived ? "REUNITED!" : failure > 0 ? reason :
                distance < 10 ? "STOP BY YOUR FRIEND" : "SNOWMAN EXPRESS";
            string action = !driving ? "E   Get in beside the truck" :
                $"B   Retry { (secured ? "loose" : "strapped") }       T   Retry same";
            string status = failure > 0 ? "Returning to camp..." : arrived ? "Two friends back together" :
                $"Stop inside the forest flags    {distance:0} m";
            string score = $"{(secured ? "Strapped" : "Loose")}   Peak lean {peak:0}°";
            if (previous >= 0) score += $"    Last {(lastSecured ? "tied" : "loose")} {previous:0}°";
            MeadowUi.Fill(new Rect(x, y, 278, 106), MeadowUi.Ink);
            MeadowUi.Fill(new Rect(x, y, 278, 3), tint);
            MeadowUi.Head(new Rect(x + 12, y + 6, 260, 29), title, 23, tint);
            MeadowUi.Text(new Rect(x + 12, y + 36, 260, 22), status, 16, MeadowUi.Paper);
            MeadowUi.Text(new Rect(x + 12, y + 58, 260, 21), score, 15, MeadowUi.Muted);
            MeadowUi.Text(new Rect(x + 12, y + 80, 260, 22), action, 15, MeadowUi.Paper);
            if (eye && driving && !arrived && failure == 0 && distance > 18)
            {
                var point = eye.WorldToScreenPoint(stop.position + Vector3.up * 6);
                float px = point.z > 0 ? point.x / scale : point.x > Screen.width / 2f ? 0 : width;
                float py = point.z > 0 ? height - point.y / scale : height / 2;
                px = Mathf.Clamp(px, 55, width - 55);
                py = Mathf.Clamp(py, y + 128, height - 82);
                MeadowUi.Fill(new Rect(px - 46, py - 14, 92, 28), MeadowUi.Ink);
                MeadowUi.Head(new Rect(px - 46, py - 14, 92, 28),
                    point.z > 0 ? "FOREST" : "TURN BACK", 17, tint, TextAnchor.MiddleCenter);
            }
            GUI.matrix = before;
        }

        void OnDestroy()
        {
            if (cargo) Destroy(cargo.gameObject);
            if (stop) Destroy(stop.gameObject);
            if (ribbons) Destroy(ribbons);
            if (straps) Destroy(straps);
            if (paint) Destroy(paint);
            if (grip) Destroy(grip);
        }
    }
}

#endif
