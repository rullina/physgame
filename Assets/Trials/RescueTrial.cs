#if PHYSGAME_TRIALS
using System.Collections.Generic;
using Meadow.Movement;
using Meadow.Ui;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Physgame.Trials
{
    // Sample the previous physics step before ExplorerRagdoll can repair a stretched limb.
    // LateUpdate observes PartnerTrial's completed keyboard actions, including deliberate drops.
    [DefaultExecutionOrder(-90)]
    [DisallowMultipleComponent]
    public sealed class RescueTrial : MonoBehaviour
    {
        const float Radius = 1.08f, MinTow = .80f, SlideWindow = .65f;
        static readonly Vector2 Left = new Vector2(-1.40f, .20f);
        static readonly Vector2 Right = new Vector2(1.40f, .20f);
        static readonly Color Mint = new Color(.39f, 1, .92f);

        sealed class Explorer
        {
            public readonly ExplorerRagdoll actor;
            public readonly Rigidbody body;
            readonly ConfigurableJoint[] joints;
            readonly Rigidbody[] parts;
            public Explorer(ExplorerRagdoll actor)
            {
                this.actor = actor;
                body = actor.transform.Find("Torso").GetComponent<Rigidbody>();
                joints = actor.GetComponentsInChildren<ConfigurableJoint>();
                parts = System.Array.ConvertAll(joints, j => j.GetComponent<Rigidbody>());
                foreach(var rb in actor.GetComponentsInChildren<Rigidbody>()){
                    rb.solverIterations=Mathf.Max(32,rb.solverIterations);
                    rb.solverVelocityIterations=Mathf.Max(10,rb.solverVelocityIterations);
                }
            }
            public Vector2 At => Flat(body.worldCenterOfMass);
            public bool Stretched()
            {
                // Only the original joint chain, cached before the first hand offer.
                for (int i = 0; i < joints.Length; i++)
                {
                    var j = joints[i];
                    if (!j || !j.connectedBody) return true;
                    var parent = j.connectedBody;
                    var socket = parent.position + parent.rotation * j.connectedAnchor;
                    if ((parts[i].position - socket).sqrMagnitude >= .2f * .2f)
                        return true;
                }
                return false;
            }
        }

        PartnerTrial pair;
        Explorer one, two, rider, lead;
        Camera view;
        float oldFov;
        MeshCollider grass;
        Material paint;
        Transform markers, leftBird, rightBird, winner, arrow;
        Vector2 releaseAt, velocity;
        readonly List<Mesh> meshes = new List<Mesh>();
        bool solo, hidden, invalid, sliding, connected;
        int points;
        Vector2 start, leadStart, target;
        float effort, slideEnd, until, cheer;
        string note;

        public int Score => points;
        public bool ReadyToRelease => rider != null && !invalid && pair && pair.Holding &&
            rider.actor.Limp && !lead.actor.Limp && !lead.actor.Rising && Towed && Landed();
        static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);
        static Vector2 Near(Vector2 p) => p.x < 0 ? Left : Right;
        float Gap => Vector2.Distance(rider.At, target);
        float Progress => Vector2.Distance(start, target) - Gap;
        bool Towed => effort >= .08f && Vector2.Distance(start, target) > Radius && Progress >= MinTow &&
            Vector2.Dot(lead.At - leadStart, (target - start).normalized) > .25f;

        void Bind()
        {
            pair = GetComponent<PartnerTrial>();
            var a = GameObject.Find("Explorer")?.GetComponent<ExplorerRagdoll>();
            var b = GameObject.Find("Partner")?.GetComponent<ExplorerRagdoll>();
            var pasture = GameObject.Find("Pasture");
            grass = pasture ? pasture.GetComponent<MeshCollider>() : null;
            paint = pasture ? pasture.GetComponent<MeshRenderer>()?.sharedMaterial : null;
            view = Camera.main;
            if (!pair || !pair.isActiveAndEnabled || !a || !b || !grass || !paint || !view)
            {
                Debug.LogError("[Rescue] Attach after PartnerTrial on the local Meadow trial object.");
                enabled = false;
                return;
            }
            one = new Explorer(a);
            two = new Explorer(b);
            oldFov = view.fieldOfView;
            // Keep both rings in the opening shot. PartnerTrial still owns orbit and pair framing.
            float halfWidth = Mathf.Max(3.43f / view.aspect, 2.08f);
            view.fieldOfView = Mathf.Max(oldFov, 2 * Mathf.Rad2Deg * Mathf.Atan(halfWidth / 4.3f));
            markers = new GameObject("Flop patrol").transform;
            markers.SetParent(transform, false);
            leftBird = Station(Left);
            rightBird = Station(Right);
            var shape = new Facets();
            shape.Box(0,0,.39f,.075f,.024f,.78f,0x0C635D);
            shape.Quad(new Vector3(-.2f,0,.71f), new Vector3(0,0,1.08f),
                new Vector3(.2f,0,.71f), new Vector3(0,0,.78f), 0x0C635D);
            arrow = Mount("Release direction", shape, Vector3.zero);
            arrow.gameObject.SetActive(false);
        }

        Transform belt;
        PhysicsMaterial sled;
        float originalStatic, originalDynamic;
        void Clear()
        {
            if(sled && rider != null && rider.actor && rider.actor.Limp){
                sled.dynamicFriction=originalDynamic;
                sled.staticFriction=originalStatic;
            }
            sled=null;
            if(belt)belt.gameObject.SetActive(false);
            lead = rider = null;
            invalid = connected = sliding = false;
            effort = 0;
        }

        void Tell(string text)
        {
            note = text;
            until = Time.time + 1.55f;
            Debug.Log($"[Rescue] {text}  score={points}");
        }

        void FixedUpdate()
        {
            if (one == null || !pair || !pair.isActiveAndEnabled || !one.body || !two.body) return;
            if (!pair.Holding && !sliding) return;
            if (invalid) return;
            if (one.Stretched() || two.Stretched())
            {
                invalid = true;
                sliding = false;
                Tell("Stretch!   Release and try again");
                return;
            }
            if (sliding)
            {
                if (pair.Holding || !rider.actor.Limp || lead.actor.Limp || lead.actor.Rising || Time.fixedTime > slideEnd)
                {
                    Clear();
                    Tell("Missed!   R to retry");
                }
                else if (Landed()) Save(2);
                return;
            }

            connected = true;
            if (rider == null)
            {
                if (one.actor.Limp == two.actor.Limp) return;
                rider = one.actor.Limp ? one : two;
                lead = rider == one ? two : one;
                pair.ClipHarness(lead.body,rider.body);
                if(!belt){
                    var webbing=new Facets();
                    webbing.Box(0,0,0,.07f,.07f,1,0xFF9826);
                    belt=Mount("Rescue strap",webbing,Vector3.zero);
                }
                belt.gameObject.SetActive(true);
                // The rescue suit slides like a sled while the players tow it.
                var shell=rider.body.GetComponentInChildren<Collider>();
                if(shell && shell.sharedMaterial){
                    sled=shell.sharedMaterial;
                    originalStatic=sled.staticFriction;
                    originalDynamic=sled.dynamicFriction;
                    sled.dynamicFriction=sled.staticFriction=.035f;
                }
                start = rider.At;
                leadStart = lead.At;
                target = Near(lead.At);
                until = 0;
                Debug.Log($"[Rescue] Tow P{(rider == one ? 1 : 2)} from {start:F2} toward {target:F2}");
            }
            if (lead.actor.Limp || lead.actor.Rising || !rider.actor.Limp)
            {
                invalid = true;
                Tell("Back on your feet!   Let go and catch again");
                return;
            }
            if (Vector2.Dot(Flat(lead.actor.Wish), (target - start).normalized) > .15f)
                effort += Time.fixedDeltaTime;
        }

        bool Landed()
        {
            if (Gap > Radius) return false;
            var at = rider.body.worldCenterOfMass;
            float height = at.y - Ground(Flat(at));
            return height >= 0 && height <= .85f;
        }

        void Save(int value)
        {
            points += value;
            winner = target == Left ? leftBird : rightBird;
            cheer = Time.time;
            if (velocity.magnitude > .15f)
            {
                arrow.position = Surface(releaseAt, .10f);
                arrow.rotation = Quaternion.LookRotation(new Vector3(velocity.x, 0, velocity.y));
                arrow.gameObject.SetActive(true);
            }
            string result = value == 2 ? "+2   Slid to safety!" : "+1   Safe and sound!";
            Tell($"{result}    {velocity.magnitude:F1} m/s");
            Clear();
        }

        void Release()
        {
            if (rider == null || invalid || !rider.actor.Limp || lead.actor.Limp || lead.actor.Rising ||
                rider.Stretched() || lead.Stretched())
            {
                if (rider != null && !invalid) Tell("No rescue   /   R to retry");
                Clear();
                return;
            }
            Debug.Log($"[Rescue] Release P{(rider == one ? 1 : 2)}  tow={Progress:F2} m  " +
                      $"gap={Gap:F2} m  torso velocity={rider.body.linearVelocity:F2} m/s");
            releaseAt = rider.At;
            velocity = Flat(rider.body.linearVelocity);
            if (!Towed)
            {
                Tell("Too short!   Tow a little farther");
                Clear();
            }
            else if (Landed()) Save(1);
            else if (Gap > Radius && Vector2.Dot(velocity, target - releaseAt) > 0)
            {
                connected = false;
                sliding = true;
                slideEnd = Time.fixedTime + SlideWindow;
            }
            else
            {
                Clear();
                Tell("Missed!   R to retry");
            }
        }

        void LateUpdate()
        {
            if (one == null) return;
            if (!pair || !pair.isActiveAndEnabled || !one.body || !two.body)
            {
                enabled = false;
                return;
            }
            var key = Keyboard.current;
            bool input = Application.isFocused;
#if TRIAL_CHECK
            input |= InputSystem.settings.backgroundBehavior == InputSettings.BackgroundBehavior.IgnoreFocus;
#endif
            if (key == null || !input)
            {
                Clear();
                return;
            }
            if (key.hKey.wasPressedThisFrame) hidden = !hidden;
            if (key.rKey.wasPressedThisFrame || key.pKey.wasPressedThisFrame)
            {
                if (key.pKey.wasPressedThisFrame && !key.rKey.wasPressedThisFrame)
                {
                    solo = !solo;
                    points = 0;
                }
                Clear();
                winner = null;
                until = 0;
            }
            else if (pair.Holding) connected = true;
            else if (connected)
            {
                if (!invalid && !pair.Blocked &&
                    (key.eKey.wasReleasedThisFrame || (!solo && key.oKey.wasReleasedThisFrame)))
                    Release();
                else Clear();
            }
            else if (invalid) Clear();
            if(belt){
                belt.gameObject.SetActive(rider!=null && pair.Holding);
                if(rider!=null && pair.Holding){
                    Vector3 a=lead.body.transform.position,b=rider.body.transform.position;
                    belt.position=(a+b)*.5f;
                    if((b-a).sqrMagnitude>.001f)belt.rotation=Quaternion.LookRotation(b-a);
                    belt.localScale=new Vector3(1,1,Vector3.Distance(a,b));
                }
            }
            if (arrow.gameObject.activeSelf && (!winner || Time.time - cheer > 1.55f))
                arrow.gameObject.SetActive(false);
            Pose(leftBird);
            Pose(rightBird);
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused) Clear();
        }

        void OnDisable()
        {
            Clear();
            if (view && oldFov > 0) view.fieldOfView = oldFov;
            if (markers)
            {
                markers.gameObject.SetActive(false);
                Destroy(markers.gameObject);
            }
            foreach (var mesh in meshes) Destroy(mesh);
            meshes.Clear();
            one = two = null;
        }

        string Prompt()
        {
            if (Time.time < until) return note;
            if (sliding) return "Keep sliding...";
            if (pair.Blocked || invalid) return "Let go, then reach again";
            if (!pair.Holding) return solo ? "Hold E to catch your helper" : "Hold E + O to join hands";
            if (rider == null) return solo ? "Tap U to flop your helper" : "Tap U or Q to go floppy";
            if (ReadyToRelease) return "Let go now!";
            string who = lead == one ? "P1" : solo ? "Helper" : "P2";
            return who + (target == Left ? "    Tow to the left ring" : "    Tow to the right ring");
        }

        void OnGUI()
        {
            if (one == null || hidden || !pair || Event.current.type != EventType.Repaint) return;
            var old = GUI.matrix;
            var font = GUI.skin.font;
            float scale = Mathf.Min(Screen.width / 760f, Mathf.Max(1f, Screen.height / 900f));
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float x = (Screen.width / scale - 510) * .5f;
            MeadowUi.Plate(new Rect(x, 12, 510, 53));
            MeadowUi.Head(new Rect(x + 13, 14, 122, 45), "FLOP PATROL", 23,
                MeadowUi.Amber, TextAnchor.MiddleLeft);
            MeadowUi.Text(new Rect(x + 132, 14, 296, 45), Prompt(), 17, MeadowUi.Paper,
                TextAnchor.MiddleCenter);
            MeadowUi.Head(new Rect(x + 430, 14, 66, 45), points + " PTS", 22, Mint,
                TextAnchor.MiddleRight);
            if (rider != null && !invalid)
                MeadowUi.Fill(new Rect(x, 61, 510 * Mathf.Clamp01(Progress / MinTow), 4), Mint);
            GUI.matrix = old;
            GUI.skin.font = font;
        }


        void Update()
        {
            // Order -90 runs before PartnerTrial.Update resets the slip lock on key-up.
            // Bind in the first Update after both Start methods, before the first offer.
            if (one == null) Bind();
            if (!enabled || !pair) return;
            if (sliding && pair.Holding) Clear();
            if (connected && !pair.Holding) Clear();
        }

        float Ground(Vector2 at)
        {
            var down = new Ray(new Vector3(at.x, 20, at.y), Vector3.down);
            return grass.Raycast(down, out var hit, 40) ? hit.point.y : 0;
        }

        Vector3 Surface(Vector2 at, float height) => new Vector3(at.x, Ground(at) + height, at.y);

        // Painted life rings follow the grass. No props or trigger volumes in the grip rays.
        Transform Station(Vector2 at)
        {
            var ring = new Facets();
            Vector3 Rim(int i, float radius, float lift)
            {
                float a = i * Mathf.PI / 16;
                return Surface(at + radius * new Vector2(Mathf.Sin(a), Mathf.Cos(a)), lift);
            }
            for (int i = 0; i < 32; ++i)
            {
                int paintBand = (i + 2) % 8 < 4 ? 0xF34B22 : 0xFFF5D8;
                var a = Rim(i, Radius - .105f, .036f);
                var b = Rim(i, Radius + .105f, .036f);
                var c = Rim(i+1, Radius + .105f, .036f);
                var d = Rim(i+1, Radius - .105f, .036f);
                ring.Quad(a,b,c,d,paintBand);
                ring.Quad(b,Rim(i, Radius + .13f, .005f),Rim(i+1, Radius + .13f, .005f),c,0x913614);
                ring.Quad(Rim(i, Radius - .13f, .005f),a,d,Rim(i+1, Radius - .13f, .005f),0x913614);
            }
            Mount("Life ring", ring, Vector3.zero);

            var gull = new Facets();
            const int white = 0xFFF6DE, grey = 0x8FA6AD, ink = 0x163748, gold = 0xFFA11B;
            gull.Box(0,.29f,0, .45f,.34f,.44f, white);
            gull.Box(0,.55f,-.085f, .33f,.30f,.32f, white);
            gull.Box(0,.51f,-.33f, .17f,.08f,.21f, gold);
            gull.Box(0,.39f,-.035f, .49f,.096f,.51f, 0xEF4C25);
            gull.Box(0,.72f,-.10f, .38f,.085f,.36f, 0x098887);
            gull.Box(0,.69f,-.3f, .39f,.04f,.16f, 0x0C635D);
            gull.Box(0,.78f,-.10f, .07f,.05f,.07f, gold);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                gull.Box(sign*.1f,.57f,-.25f, .047f,.073f,.03f, ink);
                gull.Box(sign*.238f,.28f,.06f, .091f,.17f,.45f, grey);
                gull.Box(sign*.116f,.11f,0, .042f,.16f,.04f, gold);
                gull.Box(sign*.116f,.04f,-.069f, .126f,.065f,.21f, gold);
            }
            var perch = new GameObject("Ring patrol").transform;
            perch.SetParent(markers, false);
            perch.position = Surface(at + Vector2.up * 1.31f, .01f);
            var bird = Mount("Lifeguard gull", gull, Vector3.zero);
            bird.SetParent(perch, false);
            return bird;
        }

        void Pose(Transform bird)
        {
            float t = Time.time - cheer;
            bool happy = winner == bird && t < 1.2f;
            bool active = rider != null && !invalid && bird == (target == Left ? leftBird : rightBird);
            float hop = happy ? Mathf.Repeat(t, .4f) / .4f : 0;
            float tilt = active ? 13 * Mathf.Sin(Time.time * 8) : 0;
            bird.localPosition = Vector3.up * (1.84f * hop * (1 - hop));
            bird.localRotation = Quaternion.Euler(0, happy ? 360 * t / 1.2f : 0, tilt);
        }

        Transform Mount(string label, Facets shape, Vector3 position)
        {
            var part = new GameObject(label);
            part.transform.SetParent(markers, false);
            part.transform.localPosition = position;
            var mesh = new Mesh { name = label };
            meshes.Add(mesh);
            mesh.SetVertices(shape.v);
            mesh.SetTriangles(shape.indices, 0);
            mesh.SetColors(shape.colors);
            mesh.RecalculateNormals();
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial = paint;
            return part.transform;
        }

        sealed class Facets
        {
            public readonly List<Vector3> v = new List<Vector3>();
            public readonly List<int> indices = new List<int>();
            public readonly List<Color> colors = new List<Color>();
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int rgb)
            {
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                var color = new Color((rgb >> 16) / 255f, (rgb >> 8 & 255) / 255f,
                    (rgb & 255) / 255f).linear;
                for (int k = 0; k < 4; k++) colors.Add(color);
                indices.Add(i); indices.Add(i+1); indices.Add(i+2);
                indices.Add(i); indices.Add(i+2); indices.Add(i+3);
            }
            public void Box(float x,float y,float z,float w,float h,float depth,int rgb)
            {
                var p = new Vector3(x,y,z);
                var a = Vector3.right * (w * .5f);
                var b = Vector3.up * (h * .5f);
                var c = Vector3.forward * (depth * .5f);
                void Sides(Vector3 u, Vector3 v, Vector3 n)
                {
                    Quad(p+n-u-v,p+n+u-v,p+n+u+v,p+n-u+v,rgb);
                    Quad(p-n-u-v,p-n-u+v,p-n+u+v,p-n+u-v,rgb);
                }
                Sides(a,b,c);
                Sides(b,c,a);
                Sides(c,a,b);
            }
        }
    }
}

#endif
