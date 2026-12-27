#if PHYSGAME_TRIALS
using Meadow.Demo;
using Meadow.Ui;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Physgame.Trials
{
    // Read the previous physics step after BoxDemo updates its contact estimates.
    [DefaultExecutionOrder(200)]
    public sealed class ReplayTrial : MonoBehaviour
    {
        struct Sample
        {
            public Vector3 position, velocity;
            public Quaternion rotation;
            public bool ice;
        }

        const float Window = 1.8f, DotPeriod = .10f;
        static readonly Color Mint = new Color32(101, 255, 235, 255);
        readonly Sample[] film = new Sample[256];
        BoxDemo demo;
        Sample last;
        bool primed, recording, playing, engaged;
        int count, peak;
        float step, quiet, kickWindow, excursion, playTime;
        Vector3 right;
        Vector2 middle;
        float zoom;

        float Duration => (count - 1) * step;
        float Rate => peak < 0 ? .5f : Mathf.Abs(playTime - peak * step) < .15f ? .25f : .75f;

        void OnEnable()
        {
            demo = FindAnyObjectByType<BoxDemo>();
            Clear();
        }

        void Clear()
        {
            primed = recording = playing = engaged = false;
            count = 0;
            kickWindow = 0;
        }

        void Update()
        {
            if (!demo || !demo.Box) return;
            var k = Keyboard.current;
            var pad = Gamepad.current;
            if ((k != null && (k.rKey.wasPressedThisFrame || k.digit1Key.wasPressedThisFrame ||
                k.digit2Key.wasPressedThisFrame || k.digit3Key.wasPressedThisFrame)) ||
                (pad != null && pad.selectButton.wasPressedThisFrame))
                Clear(); // Meadow performs the retry.

            if ((k != null && k.gKey.wasPressedThisFrame) ||
                (pad != null && pad.rightShoulder.wasPressedThisFrame))
                kickWindow = .08f;

            if ((k != null && k.pKey.wasPressedThisFrame) ||
                (pad != null && pad.startButton.wasPressedThisFrame))
            {
                if (!recording && count > 1)
                {
                    playing = !playing;
                    playTime = 0;
                }
                return;
            }

            if (!playing) return;
            playTime += Time.unscaledDeltaTime * Rate;
            if (playTime > Duration + .15f) playing = false;
        }

        void FixedUpdate()
        {
            if (!demo || !demo.Box) return;
            var box = demo.Box;
            var now = new Sample { position = box.position, velocity = box.linearVelocity,
                rotation = box.rotation, ice = demo.Slippery };
            float dt = Time.fixedDeltaTime;
            if (primed && (Vector3.Distance(last.position, now.position) >
                .32f + dt * Mathf.Max(last.velocity.magnitude, now.velocity.magnitude) ||
                (recording && step != dt))) Clear();

            float speed = now.velocity.magnitude;
            bool contact = demo.Forces.Push.sqrMagnitude > 1f && speed > .12f;
            bool kick = primed && kickWindow > 0 && (now.velocity - last.velocity).sqrMagnitude > 4;
            kickWindow = Mathf.Max(0, kickWindow - dt);
            if (primed && (kick || (!recording && !engaged && contact)))
            {
                recording = true;
                playing = false;
                step = dt;
                quiet = excursion = kickWindow = 0;
                count = 1;
                film[0] = last;
            }
            engaged = contact;
            if (recording)
            {
                film[count++] = now;
                excursion = Mathf.Max(excursion, Vector3.Distance(film[0].position, now.position));
                quiet = speed < .08f ? quiet + dt : 0;
                if (quiet >= .14f || Duration >= Window || count == film.Length)
                {
                    recording = false;
                    if (excursion >= .12f) Prepare();
                    else count = 0;
                }
            }
            last = now;
            primed = true;
        }

        void Prepare()
        {
            // Project onto the vertical plane of greatest horizontal travel.
            right = Vector3.zero;
            peak = -1;
            for (int i = 1; i < count; i++)
            {
                Vector3 d = film[i].position - film[0].position;
                float vy = film[i].velocity.y, before = film[i - 1].velocity.y;
                if (peak < 0 && d.y > .3f && before > 0 && vy <= 0 &&
                    (before - vy) / step > 6 && (before - vy) / step < 14)
                    peak = before < -vy ? i - 1 : i;
                d.y = 0;
                if (d.sqrMagnitude > right.sqrMagnitude) right = d;
            }
            right = right.sqrMagnitude < .0001f ? Vector3.right : right.normalized;
            if (right.x < 0) right = -right;
            Vector2 low = Vector2.zero, high = Vector2.zero;
            for (int i = 1; i < count; i++)
            {
                var p = Project(film[i].position - film[0].position);
                low = Vector2.Min(low, p);
                high = Vector2.Max(high, p);
            }
            middle = (low + high) * .5f;
            zoom = Mathf.Min(350 / (high.x - low.x + 1.3f), 150 / (high.y - low.y + 1.3f));
            playTime = 0;
            playing = true;
        }

        Vector2 Project(Vector3 v) => new Vector2(Vector3.Dot(v, right), -v.y);
        Vector2 Point(Vector3 p) => new Vector2(190, 116) + (Project(p - film[0].position) - middle) * zoom;

        static void Line(Vector2 a, Vector2 b, float width, Color color)
        {
            Vector2 d = b - a;
            if (d.sqrMagnitude < .01f) return;
            var saved = GUI.matrix;
            GUI.matrix = saved * Matrix4x4.TRS(a, Quaternion.Euler(0, 0,
                Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg), Vector3.one);
            MeadowUi.Fill(new Rect(0, -width * .5f, d.magnitude, width), color);
            GUI.matrix = saved;
        }

        // Orthographic outline of the actual 70 cm crate, including tumble.
        void DrawCrate(Vector2 center, Quaternion rotation, bool ice)
        {
            Color rim = ice ? new Color(.57f, .86f, 1) : MeadowUi.Amber;
            Vector3 eye = Vector3.Cross(right, Vector3.up);
            for (int i = 0; i < 3; i++)
            {
                Vector3 normal = rotation * (i == 0 ? Vector3.right : i == 1 ? Vector3.up : Vector3.forward);
                float facing = Vector3.Dot(eye, normal);
                if (Mathf.Abs(facing) < .001f) continue;
                Vector2 face = center + Project(normal) * (Mathf.Sign(facing) * .35f * zoom);
                Vector2 a = Project(rotation * (i == 0 ? Vector3.forward : Vector3.right)) * (.35f * zoom);
                Vector2 b = Project(rotation * (i == 1 ? Vector3.forward : Vector3.up)) * (.35f * zoom);
                for (int j = -1; j <= 1; j += 2)
                {
                    Line(face + a * j - b, face + a * j + b, 3, rim);
                    Line(face + b * j - a, face + b * j + a, 3, rim);
                    Line(face + a * j - b, face - a * j + b, 1.5f, rim);
                }
            }
        }

        void OnGUI()
        {
            if (!demo || !demo.Box || Event.current.type != EventType.Repaint) return;
            var saved = GUI.matrix;
            int depth = GUI.depth;
            GUI.depth = -10;
            float scale = Mathf.Min(Mathf.Max(1, Screen.height / 900f), Mathf.Min(Screen.width / 920f, Screen.height / 460f));
            GUI.matrix = Matrix4x4.TRS(new Vector3(Screen.width - 394 * scale, 14 * scale, 0),
                Quaternion.identity, Vector3.one * scale);
            if (playing) DrawReplay();
            else
            {
                MeadowUi.Plate(new Rect(124, 0, 256, 35));
                MeadowUi.Head(new Rect(136, 6, 236, 24), recording ? "RECORDING     R   Retry" :
                    count > 1 ? "P   Replay       R   Retry" : "G   Kick for replay      R   Retry", 18, MeadowUi.Paper);
            }
            GUI.matrix = saved;
            GUI.depth = depth;
        }

        void DrawReplay()
        {
            float t = Mathf.Min(playTime, Duration);
            int frame = Mathf.Min(Mathf.FloorToInt(t / step), count - 2);
            float mix = Mathf.Clamp01(t / step - frame);
            Sample a = film[frame], b = film[frame + 1];
            Vector2 center = Point(Vector3.Lerp(a.position, b.position, mix));
            MeadowUi.Fill(new Rect(0, 0, 380, 259), new Color(.045f, .075f, .11f, .96f));
            MeadowUi.Fill(new Rect(0, 0, 380 * t / Duration, 3), Mint);
            MeadowUi.Head(new Rect(14, 9, 185, 26), $"REPLAY    {Rate:0.##}x", 21, MeadowUi.Paper);
            MeadowUi.Text(new Rect(185, 11, 181, 24), $"{t:0.00} / {Duration:0.00} s", 16,
                MeadowUi.Muted, TextAnchor.UpperRight);

            // Reveal only the part already played. Interpolate between recorded poses.
            Vector2 previous = Point(film[0].position);
            for (int i = 1; i <= frame; i++)
            {
                Vector2 position = Point(film[i].position);
                Line(previous, position, 1, MeadowUi.Muted);
                previous = position;
            }
            Line(previous, center, 1, MeadowUi.Muted);
            for (float time = 0; time <= t; time += DotPeriod)
            {
                float f = time / step;
                int i = Mathf.Min((int)f, count - 2);
                Vector2 p = Point(Vector3.Lerp(film[i].position, film[i + 1].position, f - i));
                MeadowUi.Fill(new Rect(p.x - 2.5f, p.y - 2.5f, 5, 5), Mint);
            }
            DrawCrate(center, Quaternion.Slerp(a.rotation, b.rotation, mix), mix < .5f ? a.ice : b.ice);
            string detail;
            if (peak >= 0 && t >= peak * step)
            {
                Vector3 v = film[peak].velocity;
                Vector2 p = Point(film[peak].position);
                MeadowUi.Fill(new Rect(p.x - 4, p.y - 4, 8, 8), MeadowUi.Amber);
                detail = $"Near top    Vertical {v.y:0.00}    Horizontal {new Vector2(v.x, v.z).magnitude:0.00} m/s";
            }
            else detail = $"Speed {Vector3.Lerp(a.velocity, b.velocity, mix).magnitude:0.0} m/s      Dots every 0.10 s";
            MeadowUi.Head(new Rect(14, 196, 354, 25), detail, 18, Mint);
            MeadowUi.Text(new Rect(14, 229, 354, 23), "P   Skip           R   Retry            Live play continues", 15, MeadowUi.Paper);
        }
    }
}

#endif
