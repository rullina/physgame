#if PHYSGAME_TRIALS
using System.Collections.Generic;
using Meadow.Demo;
using Meadow.Movement;
using Meadow.Ui;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Physgame.Trials
{
    [DefaultExecutionOrder(180)]
    public sealed class DominoTrial : MonoBehaviour
    {
        const float Floor = .38f, Height = 1.46f, Depth = .2f, Step = .72f;
        const int Ink = 0x143552, Paper = 0xFFF3CF, Gold = 0xFFC12F, Coral = 0xEB4939;
        readonly int[] colors = { Coral, 0xFF8734, Gold, 0x19B99F, 0x168ACC, 0x7053BE };
        readonly Rigidbody[] tiles = new Rigidbody[13];
        readonly HingeJoint[] pins = new HingeJoint[13];
        readonly bool[] down = new bool[13];
        readonly List<Mesh> meshes = new List<Mesh>();
        readonly List<GameObject> hidden = new List<GameObject>();
        readonly Transform[] confetti = new Transform[30];
        readonly ConfigurableJoint[] arms = new ConfigurableJoint[2];
        ExplorerRagdoll hero;
        OrbitCamera cameraRig;
        BoxDemo demo;
        Rigidbody box, torso;
        Material alpine;
        PhysicsMaterial enamel;
        Transform root, focus, marker, drum, bird;
        bool wide, spare, pending, hud = true;
        int score;
        int Total => spare ? 13 : 12;
        float toss, party = -1, pulse;
        float Z(int i) => -1.75f + (i == 12 ? 5.5f * Step + .61f :
            i * Step + (wide && i >= 6 ? 1.22f : 0));

        void Start()
        {
            demo = FindAnyObjectByType<BoxDemo>();
            hero = FindAnyObjectByType<ExplorerRagdoll>();
            cameraRig = FindAnyObjectByType<OrbitCamera>();
            var pasture = GameObject.Find("Pasture")?.GetComponent<MeshRenderer>();
            if (hero) torso = hero.transform.Find("Torso")?.GetComponent<Rigidbody>();
            if (!demo || !demo.Box || !cameraRig || !torso || !pasture)
            {
                Debug.LogError("Domino requires the Meadow explorer, camera, crate and Pasture.");
                enabled = false;
                return;
            }
            arms[0] = hero.transform.Find("Arm L")?.GetComponent<ConfigurableJoint>();
            arms[1] = hero.transform.Find("Arm R")?.GetComponent<ConfigurableJoint>();
            alpine = pasture.sharedMaterial;
            box = demo.Box;
            demo.enabled = false;
            foreach (Transform child in demo.transform)
                if (child != box.transform && child.gameObject.activeSelf)
                {
                    hidden.Add(child.gameObject);
                    child.gameObject.SetActive(false);
                }
            root = new GameObject("Domino rally").transform;
            focus = new GameObject("Runway focus").transform;
            focus.SetParent(root, false);
            focus.position = new Vector3(0, Floor, .28f);
            enamel = new PhysicsMaterial("Painted wood") {
                staticFriction = .22f, dynamicFriction = .15f, bounciness = .08f
            };
            Runway();
            for (int i = 0; i < tiles.Length; i++) Tile(i);
            Finish();
            Rack();
        }

        static void Place(Rigidbody body, Vector3 position)
        {
            body.position = position;
            body.rotation = Quaternion.identity;
            body.transform.SetPositionAndRotation(position, Quaternion.identity);
            body.linearVelocity = body.angularVelocity = Vector3.zero;
            body.WakeUp();
        }

        void Rack()
        {
            score = 0;
            pending = false;
            pulse = toss = 0;
            party = -1;
            foreach (var strip in confetti) strip.gameObject.SetActive(false);
            bird.localPosition = Vector3.up * .82f;
            bird.localRotation = Quaternion.identity;
            drum.position = new Vector3(0, Floor, Z(11) + 2.2f);
            marker.position = new Vector3(0, Floor, (Z(5) + Z(6)) / 2);
            marker.localScale = new Vector3(1, 1, Z(6) - Z(5) - Depth);
            for (int i = 0; i < tiles.Length; i++)
            {
                down[i] = false;
                var b = tiles[i];
                b.gameObject.SetActive(i < Total);
                if (i >= Total) continue;
                Place(b, new Vector3(0, Floor + Height / 2 + .003f, Z(i)));
                pins[i].connectedAnchor = b.position + pins[i].anchor;
            }
            hero.Teleport(new Vector3(0, Floor, -4.62f), 0);
            Place(box, new Vector3(0, Floor + .354f, -3.53f));
            cameraRig.Subject = focus;
            cameraRig.Distance = 5.1f;
            cameraRig.Snap(-45, 17);
            Physics.SyncTransforms();
        }

        bool Reach(out Vector3 dir)
        {
            dir = box.position - hero.Feet;
            float dy = dir.y;
            dir.y = 0;
            return !hero.Limp && !hero.Rising && dy > -.2f && dy < 1.3f &&
                dir.sqrMagnitude > .02f && dir.sqrMagnitude < 2.56f;
        }

        void Update()
        {
            if (!root || !hero || !box) return;
            var k = Keyboard.current;
            var pad = Gamepad.current;
            // Native R, spot switches and out-of-bounds recovery all restore the box subject.
            bool reset = cameraRig.Subject == box.transform;
            if (k != null)
            {
                if (k.hKey.wasPressedThisFrame) hud = !hud;
                if (k.bKey.wasPressedThisFrame)
                {
                    wide = !wide;
                    spare = false;
                    reset = true;
                }
                else if (wide && k.jKey.wasPressedThisFrame)
                {
                    spare = !spare;
                    reset = true;
                }
                reset |= k.rKey.wasPressedThisFrame;
            }
            if (reset) { Rack(); return; }
            if ((k != null && k.gKey.wasPressedThisFrame) ||
                (pad != null && pad.rightShoulder.wasPressedThisFrame))
                pending = toss <= 0 && Reach(out _);
            pulse = Mathf.Max(0, pulse - Time.deltaTime);
            if (party >= 0) Celebrate();
        }

        void FixedUpdate()
        {
            if (!root || !hero || !box) return;
            if (pending && Reach(out var dir))
            {
                dir.Normalize();
                float run = Mathf.Clamp(Vector3.Dot(hero.Velocity, dir), 0, 5);
                var impulse = box.mass * (dir * (4.8f + .32f * run) + Vector3.up * 4.1f);
                box.AddForce(impulse, ForceMode.Impulse);
                torso.AddForce(-impulse, ForceMode.Impulse);
                toss = .38f;
            }
            pending = false;
            if (toss > 0)
            {
                toss -= Time.fixedDeltaTime;
                if (!hero.Limp && !hero.Rising)
                    foreach (var arm in arms)
                        if (arm) arm.targetRotation = Quaternion.Slerp(arm.targetRotation,
                            Quaternion.Euler(83, 0, 0), Mathf.Clamp01(toss * 5));
            }
            // No scripted propagation. Count each physical forward tip once.
            for (int i = 0; i < Total; i++)
            {
                if (down[i] || (tiles[i].rotation * Vector3.up).z < .78f) continue;
                down[i] = true;
                pulse = .18f;
                if (++score == Total) party = 0;
            }
        }

        void OnApplicationFocus(bool focused) { if (!focused) pending = false; }

        void Tile(int i)
        {
            var m = new Art();
            int dye = i == 12 ? Paper : colors[i % 6];
            int dot = i == 12 || dye == Gold ? Ink : Paper;
            m.Tablet(dye);
            for (int s = -1; s <= 1; s += 2)
            {
                m.Block(0, 0, s * .101f, .68f, .04f, .006f, Ink);
                m.Block(s * .391f, 0, 0, .006f, .055f, .14f, Ink);
                m.Block(s * .391f, .54f, 0, .006f, .045f, .14f, dot);
                for (int half = -1; half <= 1; half += 2)
                {
                    int n = 1 + (i + (half < 0 ? 2 : 0)) % 6;
                    void Pip(float x, float y) => m.Pip(x, half * .354f + y, s, dot);
                    if (n % 2 == 1) Pip(0, 0);
                    if (n >= 2) { Pip(-.175f, .175f); Pip(.175f, -.175f); }
                    if (n >= 4) { Pip(.175f, .175f); Pip(-.175f, -.175f); }
                    if (n == 6) { Pip(-.175f, 0); Pip(.175f, 0); }
                }
            }
            var go = Model("Domino " + (i + 1), m, root).gameObject;
            go.transform.position = new Vector3(0, Floor + Height / 2 + .003f, Z(i));
            var shape = go.AddComponent<BoxCollider>();
            shape.size = new Vector3(.78f, Height, Depth);
            shape.sharedMaterial = enamel;
            var b = tiles[i] = go.AddComponent<Rigidbody>();
            b.mass = 11;
            b.angularDamping = .055f;
            b.maxAngularVelocity = 10;
            b.interpolation = RigidbodyInterpolation.Interpolate;
            b.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            b.solverIterations = 18;
            b.solverVelocityIterations = 8;
            var pin = pins[i] = go.AddComponent<HingeJoint>();
            pin.axis = Vector3.right;
            pin.autoConfigureConnectedAnchor = false;
            pin.anchor = new Vector3(0, -Height / 2, Depth / 2);
            pin.connectedAnchor = b.position + pin.anchor;
        }

        void Runway()
        {
            var m = new Art();
            m.Block(0, -.17f, 0, 3.12f, .18f, 16, 0x653C32);
            int[] plank = { 0xC77A45, 0xE59B58, 0xD68A50, 0xD78C45 };
            for (int i = 0; i < 40; i++)
                m.Block(0, -.051f, -7.8f + i * .4f, 3.2f, .09f, .388f, plank[(i * 3 + i / 5) % 4]);
            m.Block(0, -.013f, 0, 1.32f, .026f, 15.95f, Ink);
            var stripe = new Art();
            for (int s = -1; s <= 1; s += 2)
            {
                stripe.Block(s * .523f, .004f, 0, .108f, .007f, 1, Gold);
                m.Block(s * .609f, .001f, 0, .026f, .004f, 15.8f, Paper);
                m.Block(s * 1.56f, -.086f, 0, .08f, .17f, 16, 0x24495E);
                for (int n = 0; n <= 8; n++)
                    m.Block(s * 1.34f, -.85f, n * 1.94f - 7.76f, .22f, 1.3f, .24f, 0x75452F);
            }
            var deck = Model("Painted boardwalk", m, root);
            deck.position = new Vector3(0, Floor, 2.4f);
            var c = deck.gameObject.AddComponent<BoxCollider>();
            c.size = new Vector3(3.2f, .26f, 16);
            c.center = Vector3.down * .13f;
            marker = Model("Centre gap", stripe, root);
        }

        void Finish()
        {
            var m = new Art();
            m.Block(0, .4f, 0, 1, .8f, 1, Coral);
            for (int s = -1; s <= 1; s += 2)
            {
                m.Block(0, .41f + s * .35f, 0, 1.08f, .12f, 1.08f, Gold);
                m.Block(s * .503f, .41f, 0, .015f, .58f, .18f, Paper);
                m.Block(0, .41f, s * .503f, .18f, .58f, .015f, Paper);
            }
            drum = Model("Prize box", m, root);
            var c = drum.gameObject.AddComponent<BoxCollider>();
            c.center = Vector3.up * .41f;
            c.size = new Vector3(1.08f, .82f, 1.08f);
            m = new Art();
            m.Block(0, .37f, 0, .82f, .72f, .74f, Paper);
            m.Block(0, .73f, -.03f, .56f, .12f, .54f, Paper);
            m.Block(0, .87f, -.05f, .15f, .2f, .44f, Coral);
            m.Block(0, .98f, -.07f, .15f, .13f, .15f, Coral);
            m.Block(0, .34f, -.46f, .28f, .13f, .24f, Gold);
            m.Block(0, .2f, -.394f, .14f, .19f, .09f, Coral);
            for (int s = -1; s <= 1; s += 2)
            {
                m.Block(s * .21f, .48f, -.38f, .09f, .13f, .045f, Ink);
                m.Block(s * .46f, .3f, .03f, .17f, .34f, .45f, 0xFFBC55);
            }
            bird = Model("Spring chicken", m, drum);
            for (int i = 0; i < confetti.Length; i++)
            {
                m = new Art();
                m.Block(0, 0, 0, .09f, .23f, .023f, colors[i % colors.Length]);
                confetti[i] = Model("Ribbon", m, drum);
            }
        }

        void Celebrate()
        {
            party += Time.deltaTime;
            float t = party;
            float hop = Mathf.Abs(Mathf.Sin(t * 4)) * 2.8f * Mathf.Exp(-1.05f * t);
            bird.localPosition = Vector3.up * (.82f + hop);
            bird.localRotation = Quaternion.Euler(0, 360 * Mathf.Clamp01(t / .78f), 18 * hop * Mathf.Sin(9 * t));
            if (t > 2.1f) return;
            for (int i = 0; i < confetti.Length; i++)
            {
                float y = .9f + t * (5 + i % 7 * .55f - 4.91f * t);
                var bit = confetti[i];
                bit.gameObject.SetActive(y > .16f);
                bit.localPosition = new Vector3(Mathf.Cos(i * 2.4f) * t * 2.4f, y, Mathf.Sin(i * 2.4f) * t * 2);
                bit.localRotation = Quaternion.Euler(t * 350, i * 19, i * 73 + t * 270);
            }
        }

        void OnGUI()
        {
            if (!hud || !root || Event.current.type != EventType.Repaint) return;
            var before = GUI.matrix;
            var font = GUI.skin.font;
            MeadowUi.Begin(out float w, out float h);
            MeadowUi.Plate(new Rect(18, 18, 252, 76));
            MeadowUi.Head(new Rect(32, 22, 152, 38), score == Total ? "ALL DOWN!" : "DOMINO RALLY",
                24, MeadowUi.Paper, TextAnchor.MiddleLeft);
            MeadowUi.Head(new Rect(178, 22, 78, 38), $"{score} / {Total}",
                24 + (int)(pulse * 22), MeadowUi.Amber, TextAnchor.MiddleRight);
            for (int i = 0; i < Total; i++)
            {
                int index = spare && i >= 6 ? (i == 6 ? 12 : i - 1) : i;
                MeadowUi.Fill(new Rect(32 + i * 17, 65, 13, 16), down[index] ? MeadowUi.Amber : MeadowUi.Muted);
            }
            float x = (w - 586) / 2;
            MeadowUi.Plate(new Rect(x, h - 86, 586, 70));
            string gap = wide ? (spare ? "J  Remove spare" : "J  Add spare") : "B  Try wide gap";
            string action = Reach(out _) ? "G  Throw crate" : "Run into a tile";
            MeadowUi.Text(new Rect(x, h - 80, 586, 29), action + "      WASD  Move      Space  Jump      R  Reset      H  Hide",
                18, MeadowUi.Paper, TextAnchor.MiddleCenter);
            MeadowUi.Text(new Rect(x, h - 52, 586, 28), wide ? "Wide gap   /   B  Close gap      " + gap :
                "Short gap   /   " + gap, 18, MeadowUi.Amber, TextAnchor.MiddleCenter);
            GUI.matrix = before;
            GUI.skin.font = font;
        }

        void OnDestroy()
        {
            if (root) Destroy(root.gameObject);
            foreach (var m in meshes) if (m) Destroy(m);
            if (enamel) Destroy(enamel);
            if (demo && box && cameraRig && hero)
            {
                foreach (var item in hidden) if (item) item.SetActive(true);
                demo.enabled = true;
                demo.Place(0);
            }
        }

        Transform Model(string label, Art art, Transform parent)
        {
            var go = new GameObject(label);
            go.transform.SetParent(parent, false);
            var mesh = art.Make(label);
            meshes.Add(mesh);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = alpine;
            return go.transform;
        }

        sealed class Art
        {
            readonly List<Vector3> vertices = new List<Vector3>();
            readonly List<int> triangles = new List<int>();
            readonly List<Color> tint = new List<Color>();

            void Face(int rgb, params Vector3[] points)
            {
                int start = vertices.Count;
                var color = new Color((rgb >> 16) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f).linear;
                vertices.AddRange(points);
                for (int i = 0; i < points.Length; i++)
                {
                    tint.Add(color);
                    if (i < 2) continue;
                    triangles.Add(start);
                    triangles.Add(start + i - 1);
                    triangles.Add(start + i);
                }
            }

            public void Block(float x, float y, float z, float w, float h, float d, int rgb)
            {
                var size = new Vector3(w, h, d) / 2;
                for (int i = 0; i < 3; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    var p = new Vector3(x, y, z);
                    var u = Vector3.zero;
                    var v = Vector3.zero;
                    p[i] += s * size[i];
                    int a = (i + 1) % 3, b = (i + 2) % 3;
                    u[a] = size[a];
                    v[b] = size[b] * s;
                    Face(rgb, p-u-v, p+u-v, p+u+v, p-u+v);
                }
            }

            public void Pip(float x, float y, int s, int rgb)
            {
                var ring = new Vector3[12];
                for (int i = 0; i < ring.Length; i++)
                {
                    float a = i * Mathf.PI / 6;
                    ring[i] = new Vector3(x + .074f * Mathf.Cos(a), y + s * .074f * Mathf.Sin(a), s * .103f);
                }
                Face(rgb, ring);
            }

            public void Tablet(int dye)
            {
                Vector3[] Ring(float z, float inset)
                {
                    float x = .39f - inset, y = Height / 2 - inset, r = .065f;
                    return new[] { new Vector3(x,-y+r,z), new Vector3(x,y-r,z),
                        new Vector3(x-r,y,z), new Vector3(-x+r,y,z), new Vector3(-x,y-r,z),
                        new Vector3(-x,-y+r,z), new Vector3(-x+r,-y,z), new Vector3(x-r,-y,z) };
                }
                var rings = new[] { Ring(-.1f, .027f), Ring(-.073f, 0), Ring(.073f, 0), Ring(.1f, .027f) };
                for (int k = 0; k < 3; k++)
                for (int i = 0; i < 8; i++)
                {
                    int j = (i + 1) % 8;
                    Face(dye, rings[k][i], rings[k][j], rings[k+1][j], rings[k+1][i]);
                }
                System.Array.Reverse(rings[0]);
                Face(dye, rings[0]);
                Face(dye, rings[3]);
            }

            public Mesh Make(string label)
            {
                var mesh = new Mesh { name = label };
                mesh.SetVertices(vertices);
                mesh.SetColors(tint);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateNormals();
                return mesh;
            }
        }
    }
}

#endif
