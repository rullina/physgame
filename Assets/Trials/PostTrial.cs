#if PHYSGAME_TRIALS
using System.Collections.Generic;
using Meadow.Demo;
using Meadow.Movement;
using Meadow.Ui;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Physgame.Trials
{
    // Attach alone after Meadow boots. Keep the existing crate, controller and free orbit.
    [DefaultExecutionOrder(250), DisallowMultipleComponent]
    public sealed class PostTrial : MonoBehaviour
    {
        const float Range = 3.2f, HalfWidth = 1.06f, HalfHeight = .93f;
        const float Entry = .4f, Exit = 2f, Wind = 90f, Speed = 4.5f;
        const int Ink = 0x15344B, Cream = 0xFFF3CF, Gold = 0xFFBD22, Coral = 0xF34829;
        const int Mint = 0x65FFEB, Teal = 0x027679;
        enum Phase { Ready, Queued, Flying, Result }
        Phase phase;
        BoxDemo demo;
        Rigidbody crate, torso;
        ExplorerRagdoll hero;
        OrbitCamera orbit;
        BoxCollider shape;
        Material paint;
        Transform course, flag, eyes, sock, focus, echo, dial;
        GameObject ghost;
        readonly List<GameObject> hidden = new List<GameObject>();
        readonly List<Mesh> meshes = new List<Mesh>();
        readonly List<Vector3> samples = new List<Vector3>(128);
        readonly List<Vector3> last = new List<Vector3>(128);
        Mesh liveMesh, ghostMesh;
        Vector3 tee, gate, previous;
        Quaternion previousTurn, endTurn, lastTurn;
        float lift, elapsed, repeat, breeze, animationTime, oldTime, launchSide, side, windSpeed, lastWind;
        int aim, held;
        bool wind, hit, hud, slow, showGhost, oldIce;
        string verdict, lastVerdict, lastSetup;

        void OnEnable()
        {
            demo = FindAnyObjectByType<BoxDemo>();
            hero = FindAnyObjectByType<ExplorerRagdoll>();
            orbit = FindAnyObjectByType<OrbitCamera>();
            if (!demo || !demo.isActiveAndEnabled || !demo.Box || !hero || !orbit ||
                !demo.Box.TryGetComponent(out shape))
            {
                Debug.LogError("PostTrial requires a running Meadow with the stock box demo.");
                enabled = false;
                return;
            }
            crate = demo.Box;
            torso = hero.transform.Find("Torso")?.GetComponent<Rigidbody>();
            paint = crate.GetComponent<MeshRenderer>().sharedMaterial;
            oldTime = Time.timeScale;
            oldIce = demo.Slippery;
            demo.enabled = false;
            demo.SetPushing(false);
            demo.SetSlippery(false);
            // Stock force labels would attribute the crosswind to ground friction.
            foreach (Transform child in demo.transform)
                if (child != crate.transform && child.gameObject.activeSelf)
                {
                    hidden.Add(child.gameObject);
                    child.gameObject.SetActive(false);
                }
            demo.Place(0);
            tee = crate.position;
            gate = tee + new Vector3(Range, 1, 0);
            course = new GameObject("Air mail").transform;
            BuildPost();
            Restart(true, false);
        }

        void OnDisable()
        {
            if (!course) return;
            Time.timeScale = oldTime;
            if (orbit && orbit.Subject == focus) orbit.Subject = crate ? crate.transform : null;
            if (demo && crate && hero && orbit)
            {
                demo.SetSlippery(oldIce);
                demo.Place(0);
                demo.enabled = true;
            }
            foreach (var item in hidden) if (item) item.SetActive(true);
            hidden.Clear();
            Destroy(course.gameObject);
            foreach (var mesh in meshes) Destroy(mesh);
            meshes.Clear();
            course = null;
        }

        void Restart(bool clear, bool place = true)
        {
            if (clear)
            {
                aim = 0;
                lift = 5;
                wind = hud = showGhost = true;
                slow = false;
                Time.timeScale = 1;
                last.Clear();
                lastVerdict = null;
            }
            else if (phase == Phase.Result)
            {
                last.Clear();
                last.AddRange(samples);
                lastTurn = endTurn;
                lastVerdict = verdict;
                lastSetup = Settings;
                lastWind = windSpeed;
            }
            phase = Phase.Ready;
            samples.Clear();
            liveMesh.Clear();
            Trail(last, ghostMesh, Mint, lastTurn, true);
            ghost.SetActive(showGhost && last.Count > 0);
            echo.gameObject.SetActive(false);
            hit = false;
            held = 0;
            elapsed = windSpeed = 0;
            breeze = wind ? 1 : 0;
            if (place) demo.Place(0);
            orbit.Subject = focus;
            orbit.Distance = 5.1f;
            orbit.Snap(65, 17);
            AnimatePost();
        }

        bool Near()
        {
            Vector3 gap = crate.position - hero.Feet;
            return !hero.Limp && Mathf.Abs(gap.y - .35f) < 1.1f &&
                gap.x * gap.x + gap.z * gap.z < 1.7f * 1.7f;
        }

        bool OnMark() => (crate.position - tee).sqrMagnitude < .04f &&
            crate.linearVelocity.sqrMagnitude < .16f;

        void Update()
        {
            if (!demo || !crate || !hero || !orbit) { enabled = false; return; }
            var k = Keyboard.current;
            var pad = Gamepad.current;
            // MovementTest also calls Place on reset, slope selection and falls.
            if (k != null && (k.digit1Key.wasPressedThisFrame || k.digit2Key.wasPressedThisFrame ||
                k.digit3Key.wasPressedThisFrame)) { Restart(true); return; }
            if ((k != null && k.rKey.wasPressedThisFrame) || (pad != null && pad.selectButton.wasPressedThisFrame)
                || orbit.Subject != focus || crate.position.y < -2.8f)
            { Restart(false); return; }
            if (k != null)
            {
                if (k.hKey.wasPressedThisFrame) hud = !hud;
                if (k.tKey.wasPressedThisFrame) { slow = !slow; Time.timeScale = slow ? .25f : 1; }
                if (k.vKey.wasPressedThisFrame)
                {
                    showGhost = !showGhost;
                    ghost.SetActive(showGhost && last.Count > 0);
                }
                if (k.bKey.wasPressedThisFrame && phase != Phase.Result) wind = !wind;
                if (phase == Phase.Ready)
                {
                    int dir = k.jKey.isPressed ? 1 : k.kKey.isPressed ? 2 :
                        k.uKey.isPressed ? 3 : k.iKey.isPressed ? 4 : 0;
                    repeat -= Time.unscaledDeltaTime;
                    if (dir != 0 && (held != dir || repeat <= 0))
                    {
                        if (dir < 3) aim = Mathf.Clamp(aim + (dir == 1 ? -5 : 5), -40, 40);
                        else lift = Mathf.Clamp(lift + (dir == 3 ? -.5f : .5f), 3, 7);
                        repeat = held == dir ? .11f : .35f;
                    }
                    held = dir;
                    if (k.gKey.wasPressedThisFrame && Near() && OnMark()) phase = Phase.Queued;
                }
            }
            AnimatePost();
        }

        string Settings => (aim == 0 ? "Straight" : $"{Mathf.Abs(aim)}° {(aim < 0 ? "left" : "right")}") +
            $"    /    Lift {lift:0.0} m/s";

        void FixedUpdate()
        {
            if (!crate || !hero) return;
            Vector3 p = crate.position;
            if (phase == Phase.Queued)
            {
                if (!Near() || !OnMark()) { phase = Phase.Ready; return; }
                Vector3 kick = Quaternion.Euler(0, aim, 0) * Vector3.right * Speed + Vector3.up * lift;
                crate.AddForce(kick, ForceMode.VelocityChange);
                if (torso) torso.AddForce(-kick * (crate.mass * .22f), ForceMode.Impulse);
                phase = Phase.Flying;
                samples.Add(p);
            }
            else if (phase == Phase.Flying)
            {
                // The first step ends before the wind strip. Read actual launch velocity.
                if (samples.Count == 1) launchSide = -crate.linearVelocity.z;
                elapsed += Time.fixedDeltaTime;
                if (previous.x < gate.x && p.x >= gate.x)
                {
                    float f = (gate.x - previous.x) / (p.x - previous.x);
                    FinishShot(Vector3.Lerp(previous, p, f), Quaternion.Slerp(previousTurn, crate.rotation, f), true);
                    return;
                }
                samples.Add(p);
                if (elapsed >= 2 || p.y < -2.5f)
                {
                    FinishShot(p, crate.rotation, false);
                    return;
                }
                if (samples.Count % 3 == 1) Trail(samples, liveMesh, Gold, crate.rotation, false);
            }
            else return;

            previous = p;
            previousTurn = crate.rotation;
            float x = p.x - tee.x;
            if (wind && x >= Entry && x < Exit)
            {
                crate.AddForce(Vector3.back * Wind, ForceMode.Force);
                windSpeed += Wind / crate.mass * Time.fixedDeltaTime;
            }
        }

        // Test the whole silhouette at the instant the center crosses the painted plane.
        void FinishShot(Vector3 at, Quaternion turn, bool crossed)
        {
            if (crossed) samples.Add(at);
            endTurn = turn;
            side = -crate.linearVelocity.z;
            Vector3 ext = shape.size * .5f;
            float Radius(Vector3 world)
            {
                var a = Quaternion.Inverse(turn) * world;
                return Mathf.Abs(a.x) * ext.x + Mathf.Abs(a.y) * ext.y + Mathf.Abs(a.z) * ext.z;
            }
            float wide = Mathf.Abs(at.z - gate.z) + Radius(Vector3.forward) - HalfWidth;
            float high = Mathf.Abs(at.y - gate.y) + Radius(Vector3.up) - HalfHeight;
            hit = crossed && wide <= 0 && high <= 0;
            string horizontal = at.z < gate.z ? "right" : "left";
            string vertical = at.y > gate.y ? "high" : "low";
            verdict = !crossed ? "Short of the slot" : hit ? "Delivered!" :
                (wide > 0 ? $"{wide:0.00} m {horizontal}" : "") +
                (wide > 0 && high > 0 ? "   /   " : "") + (high > 0 ? $"{high:0.00} m {vertical}" : "");
            phase = Phase.Result;
#if TRIAL_CHECK
            Debug.Log($"[Air Mail] {verdict} hit={hit} horizontal={wide:F2} vertical={high:F2}");
#endif
            animationTime = 0;
            Trail(samples, liveMesh, Gold, endTurn, true);
            echo.gameObject.SetActive(hit);
        }

        void AnimatePost()
        {
            float t = Time.time;
            dial.gameObject.SetActive(phase == Phase.Ready && OnMark());
            dial.rotation = Quaternion.Euler(0, aim, 0);
            breeze = Mathf.MoveTowards(breeze, wind ? 1 : 0, Time.deltaTime * 6);
            sock.localRotation = Quaternion.Euler(Mathf.Lerp(-82, -6 + 5 * Mathf.Sin(t * 11), breeze), 0, 0);
            bool done = phase == Phase.Result;
            if (done) animationTime += Time.deltaTime;
            float wobble = done ? Mathf.Sin(animationTime * 15) * Mathf.Exp(-animationTime * 3) : 0;
            flag.localRotation = Quaternion.Euler(hit ? 84 + 32 * wobble : -16 - 35 * wobble, 0, 0);
            var look = done ? samples[samples.Count - 1] : crate.position;
            eyes.localPosition = new Vector3(-.25f, HalfHeight + .45f + (hit ? .24f * wobble : 0),
                Mathf.Clamp(look.z - gate.z, -.095f, .095f));
            // One silent replay along the measured path. R skips it without losing the trail.
            if (hit && echo.gameObject.activeSelf)
            {
                float frame = (animationTime - .2f) / (Time.fixedDeltaTime * 1.65f);
                if (frame >= samples.Count - 1) echo.gameObject.SetActive(false);
                else
                {
                    int i = Mathf.Max(0, Mathf.FloorToInt(frame));
                    echo.position = Vector3.Lerp(samples[i], samples[i+1], frame - i);
                }
            }
        }

        static string Drift(float v) => Mathf.Abs(v) < .05f ? "0" :
            $"{Mathf.Abs(v):0.0} {(v > 0 ? "right" : "left")}";

        void OnGUI()
        {
            if (!hud || !crate || !hero) return;
            var saved = GUI.matrix;
            var font = GUI.skin.font;
            MeadowUi.Begin(out float w, out float h);
            bool ready = phase == Phase.Ready, done = phase == Phase.Result;
            string title = done ? verdict : !ready ? "In the mail..." :
                !OnMark() ? "R    Return crate to start" : !Near() ? "Step up to the crate" : "Kick through the slot";
            MeadowUi.Plate(new Rect(16, 16, 377, 111));
            MeadowUi.Head(new Rect(31, 23, 350, 29), title, 25, hit ? MeadowUi.Green : MeadowUi.Paper);
            MeadowUi.Text(new Rect(31, 55, 350, 22), Settings, 18, MeadowUi.Amber);
            string note = done ? $"Side speed    {Drift(launchSide)}    to    {Drift(side)} m/s" :
                (wind ? "Wind blows right" : "Wind off") +
                (phase == Phase.Flying ? $"    /    Side speed {Drift(-crate.linearVelocity.z)} m/s" :
                    slow ? "     /     Slow motion" : "");
            MeadowUi.Text(new Rect(31, 79, 350, 22), note, 16, MeadowUi.Paper);
            MeadowUi.Text(new Rect(31, 100, 350, 21), done ?
                $"Wind added {windSpeed:0.0} m/s right     /     R   Retry" :
                "J / K   Aim      U / I   Lift      G   Kick", 16, MeadowUi.Muted);
            if (last.Count > 0 && showGhost)
            {
                var x = w - 302;
                MeadowUi.Plate(new Rect(x, 16, 286, 101));
                MeadowUi.Head(new Rect(x+12, 21, 264, 21), "LAST SHOT", 18, new Color32(101,255,235,255));
                MeadowUi.Text(new Rect(x+12, 44, 264, 23), lastVerdict, 17, MeadowUi.Paper);
                MeadowUi.Text(new Rect(x+12, 67, 264, 20), lastSetup, 15, MeadowUi.Muted);
                MeadowUi.Text(new Rect(x+12, 87, 264, 20), $"Wind added {lastWind:0.0} m/s right", 15, MeadowUi.Muted);
            }
            MeadowUi.Plate(new Rect(16, h-49, 467, 35));
            MeadowUi.Text(new Rect(27, h-42, 456, 25),
                "B   Wind     T   Slow     R   Retry     V   Ghost     1   Clear     H   Hide", 15, MeadowUi.Paper);
            GUI.matrix = saved;
            GUI.skin.font = font;
        }

        void BuildPost()
        {
            focus = new GameObject("Slot focus").transform;
            focus.SetParent(course, false);
            focus.position = gate;
            // The lid arrow shows the kick direction only.
            Block(.11f, 0, 0, .13f, .025f, .13f, Gold);
            Block(.01f, 0, 0, .10f, .025f, .26f, Gold);
            Block(-.105f, 0, 0, .13f, .025f, .08f, Gold);
            dial = Part("Kick direction", tee + Vector3.up*.39f).transform;
            // A hollow, startled postbox. All art is visual only, including the slot outline.
            float top = HalfHeight + .115f;
            for (int s = -1; s <= 1; s += 2)
            {
                float edge = s * (HalfWidth + .115f);
                Block(0, 0, edge, .34f, HalfHeight * 2, .23f, Coral);
                Block(0, s * top, 0, .38f, .23f, HalfWidth * 2 + .46f, Coral);
                Block(-.18f, 0, edge, .025f, HalfHeight * 2, .055f, Gold);
                Block(-.2f, s * top, 0, .025f, .055f, HalfWidth * 2 + .46f, Gold);
                Block(0, -top-.29f, edge, .24f, .6f, .17f, Ink);
                Block(-.06f, -top-.29f, edge, .43f, .14f, .32f, Teal);
                Block(-.04f, top+.33f, s*.38f, .38f, .43f, .48f, Cream);
                Block(-.02f, top+.59f, s*.38f, .43f, .1f, .55f, Ink);
            }
            Block(0, top+.72f, 0, .55f, .18f, 1.49f, Teal);
            Block(-.25f, top+.63f, 0, .56f, .08f, 1.65f, Teal);
            Block(-.295f, top+.74f, 0, .05f, .155f, .23f, Gold);
            Part("Express post", gate);
            for (int s = -1; s <= 1; s += 2)
            {
                Block(0, 0, s*.38f, .07f, .225f, .17f, Ink);
                Block(-.04f, .055f, s*.38f+.03f, .025f, .058f, .055f, Cream);
            }
            eyes = Part("Following the parcel", gate).transform;
            Block(0, 0, -.49f, .11f, .075f, .98f, Ink);
            Block(0, 0, -.87f, .14f, .42f, .29f, Gold);
            Block(-.09f, 0, 0, .13f, .19f, .19f, Cream);
            flag = Part("Delivery flag", gate + new Vector3(-.25f, .63f, -HalfWidth-.12f)).transform;
            Vector3 foot = tee + new Vector3(Entry, -.45f, 1.8f);
            Block(0, 1, 0, .07f, 2, .07f, Ink);
            Block(0, 2, 0, .14f, .14f, .14f, Gold);
            Part("Wind post", foot);
            for (int i = 0; i < 5; i++)
            {
                float width = .32f - i*.043f;
                Block(0, 0, -.1f-i*.2f, width, width, .2f, i%2 == 0 ? Coral : Cream);
            }
            sock = Part("Striped windsock", foot + Vector3.up*1.95f).transform;
            Block(0, 0, 0, .13f, .21f, .32f, Cream);
            Block(-.07f, 0, 0, .025f, .09f, .095f, Coral);
            echo = Part("Delivery replay", tee).transform;
            Part("This kick", Vector3.zero, out liveMesh);
            ghost = Part("Last kick", Vector3.zero, out ghostMesh);
        }

        // A single mesh for each trail. Draw only sampled positions, never extrapolate.
        void Trail(List<Vector3> path, Mesh mesh, int color, Quaternion turn, bool finished)
        {
            mesh.Clear();
            if (path.Count == 0) return;
            float size = color == Mint ? .068f : .087f;
            for (int i = 0; i < path.Count - 1; i += 3)
                Box(path[i], Vector3.one * size, Quaternion.identity, color);
            if (finished)
            {
                Vector3 p = path[path.Count-1];
                var h = shape.size * .5f;
                float r = color == Mint ? .024f : .036f;
                for (int a = -1; a <= 1; a += 2)
                for (int b = -1; b <= 1; b += 2)
                {
                    Box(p + turn * new Vector3(0, a*h.y, b*h.z), new Vector3(h.x*2,r,r), turn, color);
                    Box(p + turn * new Vector3(a*h.x, 0, b*h.z), new Vector3(r,h.y*2,r), turn, color);
                    Box(p + turn * new Vector3(a*h.x, b*h.y, 0), new Vector3(r,r,h.z*2), turn, color);
                }
            }
            Bake(mesh);
        }

        readonly List<Vector3> vertices = new List<Vector3>(1200);
        readonly List<Color> colors = new List<Color>(1200);
        readonly List<int> indices = new List<int>(1800);

        void Block(float x, float y, float z, float w, float h, float d, int color) =>
            Box(new Vector3(x,y,z), new Vector3(w,h,d), Quaternion.identity, color);

        void Box(Vector3 center, Vector3 size, Quaternion turn, int rgb)
        {
            Color tint = new Color((rgb>>16)/255f, ((rgb>>8)&255)/255f, (rgb&255)/255f).linear;
            Vector3 x = turn * Vector3.right * (size.x*.5f);
            Vector3 y = turn * Vector3.up * (size.y*.5f);
            Vector3 z = turn * Vector3.forward * (size.z*.5f);
            void Face(Vector3 n, Vector3 a, Vector3 b)
            {
                int i = vertices.Count;
                Vector3 c = center + n;
                vertices.Add(c-a-b); vertices.Add(c+a-b); vertices.Add(c+a+b); vertices.Add(c-a+b);
                for (int j = 0; j < 4; j++) colors.Add(tint);
                indices.Add(i); indices.Add(i+1); indices.Add(i+2);
                indices.Add(i); indices.Add(i+2); indices.Add(i+3);
            }
            Face(x,y,z); Face(-x,z,y); Face(y,z,x); Face(-y,x,z); Face(z,x,y); Face(-z,y,x);
        }

        void Bake(Mesh mesh)
        {
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            vertices.Clear(); colors.Clear(); indices.Clear();
        }

        GameObject Part(string label, Vector3 p, out Mesh mesh)
        {
            var obj = new GameObject(label);
            obj.transform.SetParent(course, false);
            obj.transform.position = p;
            mesh = new Mesh { name = label };
            meshes.Add(mesh);
            if (vertices.Count > 0) Bake(mesh);
            else mesh.MarkDynamic();
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial = paint;
            return obj;
        }

        GameObject Part(string label, Vector3 p) => Part(label, p, out _);
    }
}

#endif
