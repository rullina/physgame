#if PHYSGAME_TRIALS
using Meadow.Ui;
using Meadow.Vehicle;
using Meadow.Winter;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Physgame.Trials
{
    // Sample after TruckController probes the wheels, before PhysX integrates this step.
    [DefaultExecutionOrder(300), DisallowMultipleComponent]
    public sealed class BrakingTrial : MonoBehaviour
    {
        // WinterLayout's bridge runs east along z = 146. All coordinates are in metres.
        const float Lane = 146, StartX = 36, TargetX = 74, Tolerance = 2;
        const float Slow = 30, Fast = 45;
        static readonly Color Mint = new Color(.396f, 1, .922f);
        static readonly Color Coral = new Color(1, .545f, .443f);

        enum Phase { Ready, Coasting, Braking }
        struct Stop
        {
            public float speed, distance;
            public GameObject strip;
        }

        TruckController truck;
        GameObject marks;
        Material paint;
        readonly Stop[] stops = new Stop[2];
        Phase phase;
        int run;
        Vector3 last;
        float fromX, brakeSpeed, distance, still;
        string message;

        void Start()
        {
            truck = FindAnyObjectByType<TruckController>();
            var map = FindAnyObjectByType<WinterMap>();
            if (!truck || !truck.Body || !map || !map.surface)
            {
                Debug.LogWarning("Bridge stop requires Winter's truck and surface shader.");
                enabled = false;
                return;
            }

            paint = new Material(map.surface);
            paint.SetTexture("_Detail", map.detail);
            marks = new GameObject("Bridge stop");
            BuildGoal();
            marks.SetActive(false);
        }

        void Update()
        {
            if (!truck || truck.ExternalControl)
            {
                if (phase != Phase.Ready) Cancel(null);
                return;
            }

            var keys = Keyboard.current;
            var pad = Gamepad.current;
            if ((keys != null && (keys.rKey.wasPressedThisFrame || keys.digit1Key.wasPressedThisFrame ||
                 keys.digit2Key.wasPressedThisFrame || keys.digit3Key.wasPressedThisFrame ||
                 keys.digit4Key.wasPressedThisFrame || keys.digit5Key.wasPressedThisFrame)) ||
                (pad != null && pad.selectButton.wasPressedThisFrame))
            {
                Cancel(null);
                return;
            }

            bool slow = (keys != null && keys.jKey.wasPressedThisFrame) ||
                        (pad != null && pad.leftShoulder.wasPressedThisFrame);
            bool fast = (keys != null && keys.kKey.wasPressedThisFrame) ||
                        (pad != null && pad.rightShoulder.wasPressedThisFrame);
            if (!slow && !fast) return;
            if (truck.Handbrake || Mathf.Abs(truck.Throttle) > .05f)
            {
                Cancel("Release pedals and brake, then retry");
                return;
            }

            run = slow ? 0 : 1;
            truck.Teleport(new Vector3(StartX, WinterLayout.Height(StartX, Lane) + .01f, Lane), 90);
            truck.Body.linearVelocity = Vector3.right * ((slow ? Slow : Fast) / 3.6f);
            // Snap the native chase camera once so the first approach is visible.
            if (Camera.main) TruckCamera.Attach(truck);
            marks.SetActive(true);
            phase = Phase.Coasting;
            message = null;
            distance = still = 0;
            last = truck.Body.worldCenterOfMass;
        }

        void Cancel(string reason)
        {
            phase = Phase.Ready;
            message = reason;
        }

        void FixedUpdate()
        {
            if (phase == Phase.Ready || !truck || truck.ExternalControl) return;
            var body = truck.Body;
            Vector3 here = body.worldCenterOfMass;
            Vector3 delta = here - last;
            last = here;
            float speed = Vector3.ProjectOnPlane(body.linearVelocity, Vector3.up).magnitude;

            if (here.x > 99 || Mathf.Abs(here.z - Lane) > 2 || truck.Tipped ||
                truck.GroundedWheels < 4 || delta.sqrMagnitude > 1)
            {
                Cancel("Stay in the middle of the road");
                return;
            }
            if (Mathf.Abs(truck.Throttle) > .05f)
            {
                Cancel("Coast, then use Space only");
                return;
            }

            if (phase == Phase.Coasting)
            {
                if (speed < 1)
                {
                    Cancel("Coasted to a stop");
                    return;
                }
                if (!truck.Handbrake) return;
                fromX = here.x;
                brakeSpeed = speed * 3.6f;
                phase = Phase.Braking;
                return; // The preceding displacement was coasting.
            }

            if (!truck.Handbrake)
            {
                Cancel("Keep holding Space until stopped");
                return;
            }

            distance += Mathf.Sqrt(delta.x * delta.x + delta.z * delta.z);
            still = truck.Holding && speed < .15f ? still + Time.fixedDeltaTime : 0;
            if (still < .2f) return;

            RemoveStrip(stops[run].strip);
            stops[run] = new Stop
            {
                speed = brakeSpeed, distance = distance, strip = BuildStrip(fromX, here.x, run)
            };
            float error = here.x - TargetX;
            Cancel(Mathf.Abs(error) <= Tolerance ? "On target!" :
                $"{Mathf.Abs(error):0.0} m " + (error < 0 ? "short of center" : "past center"));
        }

        // All markings are render-only. The original road and tyre forces stay intact.
        GameObject Display(MeshSink sink, string label)
        {
            var item = new GameObject(label);
            item.transform.SetParent(marks.transform, false);
            item.AddComponent<MeshFilter>().sharedMesh = sink.Build(label);
            item.AddComponent<MeshRenderer>().sharedMaterial = paint;
            return item;
        }

        void BuildGoal()
        {
            var sink = new MeshSink { Channel = MeshSink.Fibre };
            Color gold = MeshSink.Hex(0xFFBA21, 1.3f), ink = MeshSink.Hex(0x203340);
            var center = new Vector3(TargetX, WinterLayout.Height(TargetX, Lane), Lane);
            void Box(float x, float y, float z, float w, float h, float d, Color color) =>
                sink.Box(center + new Vector3(x, y, z), new Vector3(w, h, d), color, Quaternion.identity);

            for (int side = -1; side <= 1; side += 2)
            {
                Box(side * Tolerance, .035f, 0, .17f, .025f, 4.8f, gold);
                Box(0, .035f, side * 2.4f, Tolerance * 2, .025f, .17f, gold);
                Box(0, 1.38f, side * 3.54f, .1f, 2.76f, .1f, ink);
                for (int i = 0; i < 4; i++)
                    Box(0, 2.65f - .23f * i, side * 3.15f, .07f, .23f, .78f, i % 2 == 0 ? gold : ink);
            }
            Display(sink, "Gold parking marks");
        }

        // Project each stop onto its own verge. HUD distance follows the actual horizontal path.
        GameObject BuildStrip(float start, float end, int index)
        {
            var sink = new MeshSink();
            float z = Lane + (index == 0 ? 2.92f : -2.92f);
            Color color = MeshSink.Hex(index == 0 ? 0x31EFD3 : 0xFF6245, 1.15f);
            Vector3 Point(float x) => new Vector3(x, WinterLayout.Height(x, z) + .05f, z);
            for (float x = start; x < end; x += 1)
            {
                Vector3 a = Point(x), b = Point(Mathf.Min(x + 1, end));
                Vector3 edge = Vector3.forward * .12f;
                sink.Quad(a - edge, a + edge, b + edge, b - edge, color, Vector3.up);
            }
            sink.Box(Point(start), new Vector3(.15f, .05f, .8f), color, Quaternion.identity);
            sink.Box(Point(end), new Vector3(.35f, .05f, .8f), color, Quaternion.identity);
            return Display(sink, index == 0 ? "Slow stop" : "Fast stop");
        }

        void OnGUI()
        {
            if (!truck || !marks || Event.current.type != EventType.Repaint) return;
            var previous = GUI.matrix;
            float scale = Mathf.Clamp(Screen.width / 1150f, .8f, 1.6f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float x = Screen.width / scale - 316;
            float y = Screen.width < 790 ? 140 : 14;
            bool driving = !truck.ExternalControl;
            bool history = stops[0].speed > 0 || stops[1].speed > 0;
            MeadowUi.Plate(new Rect(x, y, 302, driving ? (history ? 146 : 90) : 66));
            MeadowUi.Head(new Rect(x + 14, y + 7, 278, 26), "BRIDGE STOP", 21, MeadowUi.Amber);

            string hint = message ?? "Center the truck in the gold box";
            if (!driving) hint = "Enter the truck to try two speeds";
            else if (phase == Phase.Coasting) hint = "Coast, then hold Space to stop in gold";
            else if (phase == Phase.Braking) hint = $"Hold Space     {brakeSpeed:0.0} km/h    {distance:0.0} m";
            MeadowUi.Text(new Rect(x + 14, y + 35, 278, 22), hint, 16, MeadowUi.Paper);
            if (driving)
            {
                MeadowUi.Text(new Rect(x + 14, y + 60, 278, 22),
                    $"Start    J   {Slow} km/h     K   {Fast} km/h     Space brake", 14, MeadowUi.Muted);
                if (history)
                {
                    float longest = Mathf.Max(1, Mathf.Max(stops[0].distance, stops[1].distance));
                    for (int i = 0; i < 2; i++)
                    {
                        Stop s = stops[i];
                        if (s.speed == 0) continue;
                        Color color = i == 0 ? Mint : Coral;
                        float top = y + 87 + 26 * i;
                        string key = i == 0 ? "J" : "K";
                        MeadowUi.Text(new Rect(x + 14, top, 168, 22),
                            $"{key}   Brake   {s.speed:0.0} km/h   {s.distance:0.0} m", 14, color);
                        MeadowUi.Fill(new Rect(x + 182, top + 7, 105 * s.distance / longest, 6), color);
                    }
                }
            }
            GUI.matrix = previous;
        }

        void OnDisable()
        {
            Cancel(null);
            if (marks) marks.SetActive(false);
        }

        void RemoveStrip(GameObject item)
        {
            if (!item) return;
            Destroy(item.GetComponent<MeshFilter>().sharedMesh);
            Destroy(item);
        }

        void OnDestroy()
        {
            if (marks)
            {
                foreach (var filter in marks.GetComponentsInChildren<MeshFilter>(true)) Destroy(filter.sharedMesh);
                Destroy(marks);
            }
            if (paint) Destroy(paint);
        }
    }
}

#endif
