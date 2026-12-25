using System.Collections.Generic;
using Meadow.Movement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Meadow.Lesson
{
    /// <summary>
    /// The first physics moment: push a sled up a smooth ramp, guess, then watch a slow replay with
    /// velocity and acceleration arrows. G opens it over the movement test and closes it again.
    /// Everything is built in code when it first opens. Scene and art assets are not edited.
    /// </summary>
    public sealed class SledLesson : MonoBehaviour
    {
        const string SceneName = "Meadow";
        const float Gentle = 15, Steep = 30;
        const float MinPush = 3, MaxPush = 7, ChargeTime = 1.5f;
        const float SlowMotion = .5f, TopPause = 3;
        // Ramp position and size. The sled rests SledInset along the ramp from its low end.
        const float RampZ = -2.5f, RampWidth = 1.6f, SledInset = .6f, TopMargin = .9f;
        const float DeckThickness = .2f, PostSpacing = 1.6f;
        // Both ramps start here, on flat ground, so the sled starts at the same place on screen.
        const float RampLowX = -4, CameraX = 1.4f;
        // Arrow meters per m/s and per m/s^2.
        const float VelocityScale = .3f, AccelerationScale = .35f;

        enum Phase { Aim, Slide, Guess, Replay, Done }

        sealed class Arrow
        {
            public Transform Root, Shaft, Head;
            public Vector3 LabelAt;

            public void Set(Vector3 from, Vector3 direction, float length)
            {
                LabelAt = from + direction * length * .5f;
                bool visible = length > .08f;
                Root.gameObject.SetActive(visible);
                if (!visible) return;
                float head = Mathf.Min(.28f, length * .6f);
                Root.SetPositionAndRotation(from, Quaternion.FromToRotation(Vector3.right, direction));
                Shaft.localScale = new Vector3(length - head, 1, 1);
                Head.localPosition = new Vector3(length - head, 0, 0);
                Head.localScale = new Vector3(head / .28f, 1, 1);
            }
        }

        Phase phase;
        bool open, charging;
        float degrees = Gentle, push = MinPush, held, time, pause;
        SlopeRun run;
        SlopeRun? previous, comparedTo;
        Question question;
        int guess = -1;

        Camera view;
        Material paint;
        Collider terrain;
        GameObject stage;
        Transform sled;
        readonly Dictionary<float, GameObject> ramps = new Dictionary<float, GameObject>();
        Arrow velocityArrow, accelerationArrow;
        float baseHeight, groundLow;

        MeadowMovementTest movement;
        OrbitCamera orbit;
        readonly List<Renderer> hidden = new List<Renderer>();
        Vector3 savedPosition;
        Quaternion savedRotation;
        float savedFov;

#if !MEADOW_BENCH // The frame-time capture measures the static scene.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (SceneManager.GetActiveScene().name == SceneName)
                new GameObject("Sled lesson").AddComponent<SledLesson>();
        }
#endif

        // ---- Opening and closing ----------------------------------------------------------

        void Open()
        {
            view = Camera.main;
            if (!view || !Prepare()) return;

            movement = Object.FindAnyObjectByType<MeadowMovementTest>();
            if (movement && !movement.enabled) movement = null;
            if (movement) movement.enabled = false;
            var explorer = Object.FindAnyObjectByType<ExplorerRagdoll>();
            hidden.Clear();
            if (explorer)
            {
                explorer.Wish = Vector3.zero;
                explorer.Sprint = false;
                foreach (var renderer in explorer.GetComponentsInChildren<Renderer>())
                {
                    if (!renderer.enabled) continue;
                    renderer.enabled = false;
                    hidden.Add(renderer);
                }
            }
            orbit = view.GetComponent<OrbitCamera>();
            if (orbit && !orbit.enabled) orbit = null;
            if (orbit) orbit.enabled = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            savedPosition = view.transform.position;
            savedRotation = view.transform.rotation;
            savedFov = view.fieldOfView;
            // High enough to look down onto the deck, where the sled and the meter stripes are.
            view.transform.SetPositionAndRotation(new Vector3(CameraX, baseHeight + 4.6f, RampZ - 11),
                Quaternion.Euler(12, 0, 0));
            // Narrower windows than 16:9 widen the angle, so the arrows at both ends stay on screen.
            view.fieldOfView = Mathf.Max(45, 2 * Mathf.Atan(.737f / view.aspect) * Mathf.Rad2Deg);

            stage.SetActive(true);
            open = true;
            previous = null;
            Aim();
        }

        void Close()
        {
            open = false;
            stage.SetActive(false);
            view.transform.SetPositionAndRotation(savedPosition, savedRotation);
            view.fieldOfView = savedFov;
            foreach (var renderer in hidden)
                if (renderer) renderer.enabled = true;
            hidden.Clear();
            if (orbit) orbit.enabled = true;
            if (movement) movement.enabled = true;
        }

        bool Prepare()
        {
            if (stage) return true;
            var pasture = GameObject.Find("Pasture");
            if (!pasture)
            {
                Debug.LogError("Sled lesson needs the Pasture mesh in Meadow.");
                return false;
            }
            paint = pasture.GetComponent<MeshRenderer>().sharedMaterial;
            terrain = pasture.GetComponent<MeshCollider>();
            if (!terrain)
            {
                var added = pasture.AddComponent<MeshCollider>();
                added.sharedMesh = pasture.GetComponent<MeshFilter>().sharedMesh;
                terrain = added;
                Physics.SyncTransforms();
            }
            MeasureGround();

            stage = new GameObject("Sled lesson stage");
            stage.transform.SetParent(transform, false);
            ramps[Gentle] = Ramp(Gentle);
            ramps[Steep] = Ramp(Steep);
            sled = Sled().transform;
            velocityArrow = MakeArrow("Velocity arrow", LessonShapes.Paint(0xFFD21F, LessonShapes.Flat));
            accelerationArrow = MakeArrow("Acceleration arrow", LessonShapes.Paint(0xE8243C, LessonShapes.Flat));
            stage.SetActive(false);
            return true;
        }

        // Lifts the low end just enough that the ground stays under both ramp surfaces.
        void MeasureGround()
        {
            float needed = float.MinValue, low = float.MaxValue;
            foreach (float angle in new[] { Gentle, Steep })
            {
                var uphill = Uphill(angle);
                float length = RampLength(angle);
                for (float along = 0; along <= length; along += .25f)
                    for (int side = -1; side <= 1; side++)
                    {
                        var origin = new Vector3(RampLowX + uphill.x * along, 20, RampZ + side * RampWidth / 2);
                        if (!terrain.Raycast(new Ray(origin, Vector3.down), out var hit, 40)) continue;
                        needed = Mathf.Max(needed, hit.point.y - uphill.y * along);
                        low = Mathf.Min(low, hit.point.y);
                    }
            }
            if (needed == float.MinValue) needed = low = 0;
            baseHeight = needed + .25f;
            groundLow = low;
        }

        static float Gravity => -Physics.gravity.y;

        // Long enough for the hardest push, so both ramps reach about the same height.
        static float RampLength(float angle) =>
            SledInset + TopMargin + new SlopeRun(angle, MaxPush, Gravity).TopDistance;

        static Vector3 Uphill(float angle) =>
            new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad), 0);

        static Vector3 SlopeNormal(float angle) =>
            new Vector3(-Mathf.Sin(angle * Mathf.Deg2Rad), Mathf.Cos(angle * Mathf.Deg2Rad), 0);

        /// <summary>Middle of the ramp surface at this distance from its low end.</summary>
        Vector3 OnRamp(float angle, float along) =>
            new Vector3(RampLowX, baseHeight, RampZ) + Uphill(angle) * along;

        // A plank deck on open posts, so the ramp does not read as a wall across the meadow.
        GameObject Ramp(float angle)
        {
            var shapes = new LessonShapes();
            float length = RampLength(angle), half = RampWidth / 2;
            Vector3 low = OnRamp(angle, 0), top = OnRamp(angle, length), side = Vector3.forward * half,
                under = Vector3.down * DeckThickness;
            var inside = (low + top + under) / 2;
            Color wood = LessonShapes.Paint(0xC9955A), edge = LessonShapes.Paint(0xA9743F),
                dark = LessonShapes.Paint(0x8A5A34), mark = LessonShapes.Paint(0xF2E3C2);

            shapes.Quad(low - side, top - side, top + side, low + side, wood, inside);
            shapes.Quad(low - side + under, top - side + under, top + side + under, low + side + under, dark, inside);
            for (int s = -1; s <= 1; s += 2)
                shapes.Quad(low + side * s + under, low + side * s, top + side * s, top + side * s + under, edge,
                    inside);
            shapes.Quad(low - side + under, low - side, low + side, low + side + under, dark, inside);
            shapes.Quad(top - side + under, top - side, top + side, top + side + under, dark, inside);

            // One stripe per meter from the start gives the eye a ruler.
            var tilt = Quaternion.Euler(0, 0, angle);
            for (float along = SledInset; along < length; along += 1)
                shapes.Box(OnRamp(angle, along), new Vector3(.06f, .02f, RampWidth), mark, tilt);

            float floor = groundLow - .5f, run = top.x - low.x, rise = Mathf.Tan(angle * Mathf.Deg2Rad);
            void Posts(float x)
            {
                float height = baseHeight + x * rise - DeckThickness - floor;
                for (int s = -1; s <= 1; s += 2)
                    shapes.Box(new Vector3(low.x + x, floor + height / 2, RampZ + s * (half - .18f)),
                        new Vector3(.16f, height, .16f), dark, Quaternion.identity);
            }
            for (float x = .3f; x < run - .5f; x += PostSpacing) Posts(x);
            Posts(run - .1f);

            var item = LessonShapes.Show($"Ramp {angle:0}", shapes.Build("Ramp"), paint, stage.transform, true);
            item.SetActive(false);
            return item;
        }

        GameObject Sled()
        {
            var shapes = new LessonShapes();
            Color deck = LessonShapes.Paint(0xE43B22), runner = LessonShapes.Paint(0x383444),
                trim = LessonShapes.Paint(0xFFE4AD);
            var flat = Quaternion.identity;
            shapes.Box(new Vector3(0, .25f, 0), new Vector3(.9f, .09f, .72f), deck, flat);
            for (int s = -1; s <= 1; s += 2)
            {
                shapes.Box(new Vector3(0, .05f, .29f * s), new Vector3(1.02f, .07f, .08f), runner, flat);
                shapes.Box(new Vector3(.57f, .12f, .29f * s), new Vector3(.22f, .07f, .08f), runner,
                    Quaternion.Euler(0, 0, 40));
                for (int k = -1; k <= 1; k += 2)
                    shapes.Box(new Vector3(.3f * k, .14f, .29f * s), new Vector3(.07f, .16f, .07f), runner, flat);
                shapes.Box(new Vector3(0, .31f, .3f * s), new Vector3(.82f, .05f, .05f), trim, flat);
            }
            return LessonShapes.Show("Sled", shapes.Build("Sled"), paint, stage.transform, true);
        }

        Arrow MakeArrow(string label, Color color)
        {
            var shapes = new LessonShapes();
            var root = new GameObject(label).transform;
            root.SetParent(stage.transform, false);

            shapes.Box(new Vector3(.5f, 0, 0), new Vector3(1, .09f, .09f), color, Quaternion.identity);
            var shaft = LessonShapes.Show("Shaft", shapes.Build("Shaft"), paint, root, false).transform;

            // A four-sided point, .28 long.
            var tip = new Vector3(.28f, 0, 0);
            var corners = new[]
            {
                new Vector3(0, .16f, 0), new Vector3(0, 0, .16f), new Vector3(0, -.16f, 0), new Vector3(0, 0, -.16f)
            };
            var middle = new Vector3(.07f, 0, 0);
            for (int i = 0; i < 4; i++) shapes.Triangle(corners[i], corners[(i + 1) % 4], tip, color, middle);
            shapes.Quad(corners[0], corners[1], corners[2], corners[3], color, middle);
            var head = LessonShapes.Show("Head", shapes.Build("Head"), paint, root, false).transform;

            return new Arrow { Root = root, Shaft = shaft, Head = head };
        }

        // ---- The lesson -------------------------------------------------------------------

        void Aim()
        {
            phase = Phase.Aim;
            charging = false;
            push = MinPush;
            time = 0;
            guess = -1;
            Pick(degrees);
        }

        void Pick(float angle)
        {
            degrees = angle;
            foreach (var ramp in ramps) ramp.Value.SetActive(Mathf.Approximately(ramp.Key, angle));
            run = new SlopeRun(angle, push, Gravity);
            time = 0;
            Place(false);
        }

        void Push()
        {
            charging = false;
            run = new SlopeRun(degrees, push, Gravity);
            comparedTo = previous;
            question = Question.For(comparedTo, run);
            time = 0;
            phase = Phase.Slide;
        }

        void Answer(int choice)
        {
            guess = choice;
            Replay();
        }

        void Replay()
        {
            time = pause = 0;
            phase = Phase.Replay;
            Place(true); // The labels are drawn this frame, so the arrows must be in place already.
        }

        void Update()
        {
            var keys = Keyboard.current;
            if (keys == null) return;
            if (!open)
            {
                if (keys.gKey.wasPressedThisFrame) Open();
                return;
            }
            if (keys.gKey.wasPressedThisFrame || keys.escapeKey.wasPressedThisFrame)
            {
                Close();
                return;
            }

            float dt = Time.deltaTime;
            switch (phase)
            {
                case Phase.Aim:
                    if (!charging && keys.digit1Key.wasPressedThisFrame) Pick(Gentle);
                    if (!charging && keys.digit2Key.wasPressedThisFrame) Pick(Steep);
                    if (keys.spaceKey.wasPressedThisFrame)
                    {
                        charging = true;
                        held = 0;
                    }
                    if (charging)
                    {
                        held += dt;
                        push = Mathf.Lerp(MinPush, MaxPush, held / ChargeTime);
                        if (!keys.spaceKey.isPressed) Push();
                    }
                    break;

                case Phase.Slide:
                    time += dt;
                    if (time >= run.Duration)
                    {
                        time = run.Duration;
                        phase = Phase.Guess;
                    }
                    break;

                case Phase.Guess:
                    if (keys.digit1Key.wasPressedThisFrame) Answer(0);
                    else if (keys.digit2Key.wasPressedThisFrame) Answer(1);
                    else if (keys.digit3Key.wasPressedThisFrame) Answer(2);
                    else if (keys.enterKey.wasPressedThisFrame) Answer(-1);
                    break;

                case Phase.Replay:
                    if (keys.rKey.wasPressedThisFrame) Replay();
                    else if (pause > 0) pause -= dt;
                    else
                    {
                        float before = time;
                        time += dt * SlowMotion;
                        if (before < run.TopTime && time >= run.TopTime)
                        {
                            time = run.TopTime;
                            pause = TopPause;
                        }
                        if (time >= run.Duration)
                        {
                            time = run.Duration;
                            previous = run;
                            phase = Phase.Done;
                        }
                    }
                    break;

                case Phase.Done:
                    if (keys.rKey.wasPressedThisFrame) Replay();
                    else if (keys.spaceKey.wasPressedThisFrame) Aim();
                    break;
            }
            Place(phase == Phase.Replay || phase == Phase.Done);
        }

        // Moves the sled to the current time and draws the arrows beside it.
        void Place(bool arrows)
        {
            var at = OnRamp(degrees, SledInset + run.Distance(time));
            sled.SetPositionAndRotation(at, Quaternion.Euler(0, 0, degrees));
            velocityArrow.Root.gameObject.SetActive(false);
            accelerationArrow.Root.gameObject.SetActive(false);
            if (!arrows) return;

            var normal = SlopeNormal(degrees);
            float velocity = run.Velocity(time);
            velocityArrow.Set(at + normal * 1.45f,
                Uphill(degrees) * (velocity < 0 ? -1 : 1), Mathf.Abs(velocity) * VelocityScale);
            accelerationArrow.Set(at + normal * .85f,
                -Uphill(degrees), run.Acceleration * AccelerationScale);
        }

        // ---- Text -------------------------------------------------------------------------

        void OnGUI()
        {
            float scale = Mathf.Max(1, Screen.height / 900f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float width = Screen.width / scale, height = Screen.height / scale;
            var box = new GUIStyle(GUI.skin.box)
            {
                fontSize = 17, wordWrap = true, alignment = TextAnchor.UpperCenter,
                padding = new RectOffset(14, 14, 10, 10)
            };
            var button = new GUIStyle(GUI.skin.button) { fontSize = 17 };

            if (!open)
            {
                // A label, not a button: the movement camera locks the mouse on the same click.
                GUI.Box(new Rect(width - 252, 12, 240, 32), "Press G for the sled lesson");
                return;
            }

            float panel = Mathf.Min(760, width - 40), left = (width - panel) / 2;
            var text = new GUIContent(Message());
            float tall = box.CalcHeight(text, panel);
            GUI.Box(new Rect(left, 12, panel, tall), text, box);

            if (phase == Phase.Aim)
            {
                float y = height - 56;
                if (!charging)
                {
                    if (GUI.Button(new Rect(width / 2 - 250, y, 240, 36), "1   Gentle slope 15\u00b0", button))
                        Pick(Gentle);
                    if (GUI.Button(new Rect(width / 2 + 10, y, 240, 36), "2   Steep slope 30\u00b0", button))
                        Pick(Steep);
                }
                else
                {
                    GUI.Box(new Rect(width / 2 - 200, y, 400, 36), GUIContent.none);
                    float share = Mathf.InverseLerp(MinPush, MaxPush, push);
                    GUI.DrawTexture(new Rect(width / 2 - 196, y + 4, 8 + 384 * share, 28), Texture2D.whiteTexture);
                }
            }
            else if (phase == Phase.Guess)
            {
                for (int i = 0; i < question.Choices.Length; i++)
                    if (GUI.Button(new Rect(width / 2 - 340 + i * 230, 22 + tall, 220, 40),
                            $"{i + 1}   {question.Choices[i]}", button))
                        Answer(i);
                if (GUI.Button(new Rect(width / 2 - 80, 70 + tall, 160, 30), "Enter   Skip", button)) Answer(-1);
            }
            else if (phase == Phase.Replay || phase == Phase.Done)
            {
                float velocity = run.Velocity(time);
                string way = Mathf.Abs(velocity) < .05f ? "" : velocity > 0 ? " uphill" : " downhill";
                Label(velocityArrow.LabelAt, $"velocity {Mathf.Abs(velocity):0.0} m/s{way}",
                    new Color(1, .85f, .2f), scale);
                Label(accelerationArrow.LabelAt, $"acceleration {run.Acceleration:0.0} m/s\u00b2 downhill",
                    new Color(1, .55f, .55f), scale);
            }
        }

        string Message()
        {
            string leave = "G or Esc leaves";
            switch (phase)
            {
                case Phase.Aim:
                    return charging
                        ? $"Push: {push:0.0} m/s.  Release Space to push."
                        : $"A sled on a smooth slope of {degrees:0}\u00b0, with no friction.\n" +
                          $"Hold Space to choose how hard to push, then release.   {leave}.";
                case Phase.Slide:
                    return "Watch the sled.";
                case Phase.Guess:
                    return question.Text;
            }
            bool reached = time >= run.TopTime;
            if (!reached) return "Replay in slow motion.";

            string message = phase == Phase.Replay && pause > 0
                ? "The top: for an instant the sled is not moving, yet it is still accelerating downhill."
                : "The acceleration is the same all along the slope and points downhill.";
            if (guess >= 0)
                message += $"\nYour guess: {question.Choices[guess]}. " +
                           (guess == question.Correct ? "Correct." : $"The answer: {question.Choices[question.Correct]}.");
            message += "\n" + question.Why;
            if (question.Compares && comparedTo is SlopeRun last)
                message += $"\nLast time {last.Acceleration:0.0} m/s\u00b2, now {run.Acceleration:0.0} m/s\u00b2.";
            if (phase == Phase.Done) message += $"\nR replays.   Space starts a new round.   {leave}.";
            return message;
        }

        void Label(Vector3 world, string text, Color color, float scale)
        {
            var screen = view.WorldToScreenPoint(world);
            if (screen.z <= 0) return;
            var style = new GUIStyle(GUI.skin.box) { fontSize = 16, alignment = TextAnchor.MiddleCenter };
            style.normal.textColor = color;
            var size = style.CalcSize(new GUIContent(text));
            float x = screen.x / scale, y = (Screen.height - screen.y) / scale;
            GUI.Box(new Rect(x - size.x / 2 - 6, y - size.y - 10, size.x + 12, size.y + 4), text, style);
        }
    }
}
