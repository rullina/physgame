#if PHYSGAME_TRIALS
using System.Collections.Generic;
using Meadow.Demo;
using Meadow.Movement;
using Meadow.Ui;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Physgame.Trials
{
    [DefaultExecutionOrder(150)]
    public sealed class BalanceTrial : MonoBehaviour
    {
        const float Top = .23f, Track = 1.02f, Limit = 12 * Mathf.Deg2Rad;
        const float Hold = 1.25f, End = 4.5f, Gap = 1.5f;
        const int Ink = 0x18384B, Deep = 0x104F63, Teal = 0x119997, Mint = 0x57E6C3;
        const int Gold = 0xFFBE23, Sun = 0xFFE45C, Red = 0xEA5132, Cream = 0xFFF4D4;
        const int Wood = 0xF0B96A, Brass = 0xF29A29;
        static readonly Vector3 Pivot = new Vector3(0, 2.55f, -2.65f);

        sealed class Duck
        {
            public float x, mass, height;
            public Rigidbody body;
            public Transform[] wings = new Transform[2];
        }

        readonly Duck chick = new Duck { mass = 48, height = 1.01f };
        readonly Duck drake = new Duck { mass = 72, height = 1.15f };
        readonly List<Mesh> meshes = new List<Mesh>();
        ExplorerRagdoll hero;
        OrbitCamera orbit;
        BoxDemo demo;
        Rigidbody deck, hips;
        Material paint;
        Transform stand;
        Duck held;
        float angle, speed, progress, celebration;
        bool show = true, won, grab;

        void Start()
        {
            hero = FindAnyObjectByType<ExplorerRagdoll>();
            orbit = FindAnyObjectByType<OrbitCamera>();
            demo = FindAnyObjectByType<BoxDemo>();
            var grass = GameObject.Find("Pasture")?.GetComponent<MeshRenderer>();
            if (hero) hips = hero.transform.Find("Torso")?.GetComponent<Rigidbody>();
            if (!hips || !orbit || !demo || !demo.Box || !grass || !grass.sharedMaterial)
            {
                Debug.LogError("Balance needs Meadow's explorer, camera, pasture and crate.");
                enabled = false;
                return;
            }

            paint = grass.sharedMaterial;
            float oldTimeScale = Time.timeScale;
            demo.gameObject.SetActive(false);
            Time.timeScale = oldTimeScale; // BoxDemo.OnDisable clears its slow motion.
            stand = new GameObject("Duck crossing").transform;
            stand.position = Pivot;
            BuildStand();
            deck = Body("Balance beam", Vector3.zero, new Vector3(10.8f, Top * 2, 3.6f));
            BuildBoard();
            BuildDuck(chick, false);
            BuildDuck(drake, true);
            Restart();
        }

        Rigidbody Body(string label, Vector3 center, Vector3 size)
        {
            var item = new GameObject(label);
            item.transform.SetParent(stand, false);
            var shape = item.AddComponent<BoxCollider>();
            shape.center = center;
            shape.size = size;
            var rb = item.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            return rb;
        }

        Quaternion Tilt => Quaternion.AngleAxis(angle * Mathf.Rad2Deg, Vector3.forward);
        Vector3 Rider => Quaternion.Inverse(Tilt) * (hips.position - Pivot);
        static Vector3 Rail(float x) => new Vector3(x, Top, Track);

        void Restart()
        {
            held = null;
            grab = won = false;
            speed = progress = celebration = 0;
            angle = -Limit;
            chick.x = 1.5f;
            drake.x = 3;
            Pose(deck, Vector3.zero, true);
            Pose(chick.body, Rail(chick.x), true);
            Pose(drake.body, Rail(drake.x), true);
            Spawn(chick.x);
            orbit.AutoFollow = false;
            orbit.Subject = stand;
            orbit.Distance = 9;
            orbit.Snap(0, 16);
        }

        void Spawn(float x)
        {
            held = null;
            progress = 0;
            hero.Teleport(Pivot + Tilt * new Vector3(x, Top + .045f, -.32f), -90);
        }

        void Pose(Rigidbody rb, Vector3 offset, bool snap)
        {
            var q = Tilt;
            var pos = Pivot + q * offset;
            if (snap)
            {
                rb.position = pos;
                rb.rotation = q;
                rb.transform.SetPositionAndRotation(pos, q);
            }
            else
            {
                rb.MovePosition(pos);
                rb.MoveRotation(q);
            }
        }

        void Update()
        {
            if (!deck || !hero) return;
            var k = Keyboard.current;
            if (k != null && k.hKey.wasPressedThisFrame) show = !show;
            // Meadow handles R, gamepad reset, fall recovery and 1–3 before this component.
            if (orbit.Subject == demo.Box.transform || (k != null && k.rKey.wasPressedThisFrame))
            {
                Restart();
                return;
            }
            grab = (k != null && k.eKey.isPressed) ||
                   (Gamepad.current != null && Gamepad.current.buttonWest.isPressed);
        }

        void OnApplicationFocus(bool focus)
        {
            if (!focus) grab = false;
        }

        Duck Near(Vector3 rider)
        {
            if (Mathf.Abs(rider.z - Track) > 1.95f) return null;
            var d = Mathf.Abs(chick.x - rider.x) < Mathf.Abs(drake.x - rider.x) ? chick : drake;
            return Mathf.Abs(d.x - rider.x) < .93f ? d : null;
        }

        // A hand trolley runs on a rack. Its brake catches the nearest half-metre tooth.
        void Roll(Duck d, float target, float lo, float hi, float dt)
        {
            float goal = held == d ? target : Mathf.Round(2 * d.x) * .5f;
            d.x = Mathf.MoveTowards(d.x, Mathf.Clamp(goal, lo, hi), dt * (held == d ? 6 : 2));
        }

        void FixedUpdate()
        {
            if (!deck || !hips) return;
            var p = Rider;
            if (p.y < Top - .22f || Mathf.Abs(p.x) > 5.85f || Mathf.Abs(p.z) > 2.22f)
            {
                Spawn(0);
                return;
            }

            // Meadow's hip spring supports the explorer without a matching foot contact force.
            // Count its load only while standing on the board or a trolley.
            bool aboard = hero.Grounded && Mathf.Abs(p.x) <= 5.55f && Mathf.Abs(p.z) <= 1.95f;
            bool walking = aboard && !hero.Limp && !hero.Rising && p.y < Top + .89f;
            if (!grab || !walking || Mathf.Abs(p.z - Track) > 2.15f) held = null;
            else if (held == null) held = Near(p);
            else if (Mathf.Abs(held.x - p.x) > 1.35f) held = null;
            if (held != null && won)
            {
                won = false;
                progress = celebration = 0;
            }

            Roll(chick, p.x, -End, drake.x - Gap, Time.fixedDeltaTime);
            Roll(drake, p.x, chick.x + Gap, End, Time.fixedDeltaTime);

            // SI units. Positive rotation lifts the right end. For vertical gravity the
            // moment arm is world X. Approximate the rider as a load under the hips.
            float c = Mathf.Cos(angle), s = Mathf.Sin(angle);
            float load = chick.mass * (chick.x * c - chick.height * s)
                       + drake.mass * (drake.x * c - drake.height * s);
            float inertia = 130 * (10.8f * 10.8f + .46f * .46f) / 12
                          + chick.mass * (chick.x * chick.x + chick.height * chick.height)
                          + drake.mass * (drake.x * drake.x + drake.height * drake.height);
            if (aboard)
            {
                load += hero.Profile.Mass * (hips.position.x - Pivot.x);
                inertia += hero.Profile.Mass * (p.x * p.x + p.y * p.y);
            }
            float dt = Time.fixedDeltaTime;
            float torque = Physics.gravity.y * load - 5600 * angle - 5000 * speed;
            speed = Mathf.Clamp(speed + dt * torque / inertia, -.46f, .46f);
            angle += speed * dt;
            if (Mathf.Abs(angle) >= Limit)
            {
                angle = Mathf.Clamp(angle, -Limit, Limit);
                speed = 0;
            }
            Pose(deck, Vector3.zero, false);
            Pose(chick.body, Rail(chick.x), false);
            Pose(drake.body, Rail(drake.x), false);

            bool level = walking && held == null && Mathf.Abs(p.x) < .55f &&
                         Mathf.Abs(angle) < 2.2f * Mathf.Deg2Rad && Mathf.Abs(speed) < .041f &&
                         Mathf.Abs(load) < 17 && hero.Velocity.sqrMagnitude < .16f;
            if (!won)
            {
                progress = level ? Mathf.Min(Hold, progress + dt) : 0;
                won = progress >= Hold;
            }
            if (won) celebration += dt;
        }

        void LateUpdate()
        {
            if (!deck) return;
            Flap(chick, 0);
            Flap(drake, .7f);
        }

        void Flap(Duck d, float phase)
        {
            float wave = Mathf.Sin(phase + Time.time * 15);
            float lift = won && celebration < 3 ? (1 + wave) * 35 :
                held == d ? 22 + wave * 10 : Mathf.Abs(speed) * 34;
            for (int i = 0; i < 2; i++)
                d.wings[i].localRotation = Quaternion.Euler((i == 0 ? 1 : -1) * lift, 0, 0);
        }

        void OnGUI()
        {
            if (!show || !deck || !hips || Event.current.type != EventType.Repaint) return;
            var matrix = GUI.matrix;
            var font = GUI.skin.font;
            float scale = Mathf.Min(Screen.width / 800f, Mathf.Max(1, Screen.height / 900f));
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float x = (Screen.width / scale - 610) * .5f, y = Screen.height / scale - 91;
            var p = Rider;
            string goal = won ? "Balanced!  Try a different pair of spots." :
                held != null ? "Release E to park the duck" :
                progress > 0 ? "Stay on the stripe..." :
                Mathf.Abs(p.x) > .55f && chick.x < 0 ? "Stand on the center stripe" :
                Mathf.Abs(p.x) < .55f && Mathf.Abs(angle) > 2.2f * Mathf.Deg2Rad ?
                    (angle < 0 ? "Right side low" : "Left side low") :
                "Level the board. Stand on the stripe.";
            var accent = won ? MeadowUi.Green : MeadowUi.Amber;
            MeadowUi.Plate(new Rect(x, y, 610, 76));
            MeadowUi.Head(new Rect(x+16, y+6, 156, 30), "DUCK CROSSING", 23, accent, TextAnchor.MiddleLeft);
            MeadowUi.Text(new Rect(x+181, y+6, 418, 30), goal, 19, MeadowUi.Paper, TextAnchor.MiddleLeft);
            string action = held != null ? "E held   Walk to tow" :
                Near(p) != null ? "Hold E to tow this duck" : "Hold E beside a duck";
            MeadowUi.Text(new Rect(x+16, y+35, 580, 30),
                "WASD  Walk        " + action + "        Space  Jump        R  Reset        H  Hide",
                17, MeadowUi.Paper, TextAnchor.MiddleLeft);
            MeadowUi.Fill(new Rect(x, y+71, 610 * (won ? 1 : progress / Hold), 5), MeadowUi.Green);
            GUI.skin.font = font;
            GUI.matrix = matrix;
        }

        void OnDestroy()
        {
            if (stand)
            {
                stand.gameObject.SetActive(false);
                Destroy(stand.gameObject);
            }
            foreach (var mesh in meshes) Destroy(mesh);
            if (deck && demo && demo.Box && hips && orbit && demo.gameObject.scene.isLoaded)
            {
                demo.gameObject.SetActive(true);
                demo.Place(0);
            }
        }

        void BuildStand()
        {
            var m = new Shape();
            foreach (int side in new[] { -1, 1 })
            {
                float z = side * 1.95f;
                m.Box(0,-2.43f,z, 2.76f,.52f,.54f,Deep);
                for (int s = -1; s <= 1; s += 2)
                {
                    m.Box(s*.50f,-1.22f,z, .36f,2.59f,.31f,Teal,s*23);
                    m.Box(s*1.04f,-2.19f,z, .54f,.2f,.47f,Gold);
                }
                m.Box(0,-1.45f,z, 1.3f,.21f,.35f,Deep);
                m.Box(0,-.59f,z, .78f,1.14f,.34f,Deep);
                m.Oval(0,0,z,.53f,.53f,.24f,Ink);
                m.Oval(0,0,z+side*.15f,.43f,.43f,.18f,Brass);
                m.Oval(0,0,z+side*.27f,.28f,.28f,.13f,Sun);
                m.Oval(0,0,z+side*.35f,.15f,.15f,.11f,Deep);
                // Fixed brass collar and two pale sight marks at the axle.
                for (int s = -1; s <= 1; s += 2)
                    m.Box(.39f*s,0,z+side*.19f,.16f,.064f,.04f,Cream);
            }
            Mount(m, stand, "Enamel trestles");
        }

        void BuildBoard()
        {
            var m = new Shape();
            m.Box(0,-.03f,0,10.8f,.40f,3.60f,Deep);
            for (int i = -10; i <= 10; i++)
            {
                float x = i * .5f;
                int color = i % 3 == 0 ? 0xE8A45A : i % 2 == 0 ? Wood : 0xF4C682;
                m.Box(x,.20f,0,.491f,.06f,3.49f,color);
                m.Box(x,.236f,.28f,.047f,.012f,i%2 == 0 ? .35f : .18f,Ink);
                m.Box(x,.236f,-1.53f,.047f,.012f,i%2 == 0 ? .32f : .17f,Deep);
                if (i % 2 == 0) m.Oval(x,-.066f,-1.804f,.045f,.045f,.02f,Brass,8,4);
            }
            foreach (int sign in new[] {-1,1})
            {
                m.Box(0,.145f,sign*1.774f,10.79f,.17f,.053f,Teal);
                m.Box(sign*5.318f,.19f,0,.16f,.08f,3.6f,Red);
                m.Box(sign*5.22f,-.004f,0,.36f,.453f,3.61f,Red);
                m.Box(sign*4.999f,-.001f,0,.082f,.462f,3.62f,Cream);
                m.Box(0,.265f,Track+sign*.37f,10.24f,.07f,.084f,Ink);
                m.Box(sign*5.11f,.38f,Track,.16f,.30f,1.16f,Ink);
                m.Box(sign*5.11f,.54f,Track,.18f,.074f,1.18f,Gold);
                m.Box(sign*.525f,.243f,-.61f,.061f,.025f,2.24f,Cream);
                m.Box(sign*.55f,.004f,-1.822f,.08f,.404f,.044f,Cream);
                m.Box(sign*2.91f,.006f,-1.816f,4.52f,.043f,.025f,Cream);
            }
            m.Box(0,.24f,-.61f,.99f,.019f,2.24f,Teal);
            m.Box(0,.255f,-.58f,.49f,.018f,.49f,Cream,0,45);
            m.Box(0,.27f,-.58f,.27f,.014f,.27f,Mint,0,45);
            Mount(m, deck.transform, "Honey pine deck");
        }

        void BuildDuck(Duck d, bool adult)
        {
            d.body = Body(adult ? "Mallard" : "Duckling", new Vector3(0,.63f,0),
                new Vector3(1.20f,1.15f,1.03f));
            var m = new Shape();
            float f = adult ? 1.05f : .86f;
            int feather = adult ? 0x97C9C5 : Gold;
            int head = adult ? 0x078678 : Sun;
            int wing = adult ? Deep : 0xFF9220;
            m.Box(0,.255f,0,1.27f,.15f,1.04f,adult ? Teal : Red);
            m.Box(0,.33f,0,1.24f,.048f,1.01f,Cream);
            foreach (int side in new[] {-1,1})
            {
                for (int axle = -1; axle <= 1; axle += 2)
                {
                    m.Oval(axle*.422f,.165f,side*.38f,.121f,.121f,.10f,Ink,12,6);
                    m.Oval(axle*.422f,.165f,side*.45f,.069f,.069f,.051f,Brass,10,6);
                }
                // Matching brass studs identify the 2:3 mass ratio.
                int n = adult ? 3 : 2;
                for (int i = 0; i < n; i++)
                    m.Oval(.14f*(i-(n-1)*.5f),.25f,side*.523f,.047f,.047f,.018f,Sun,8,4);

                var w = new Shape();
                w.Oval(.04f*f,-.091f*f,side*.074f*f,.38f*f,.23f*f,.16f*f,wing);
                w.Oval(.165f*f,-.108f*f,side*.148f*f,.21f*f,.118f*f,.11f*f,adult ? Teal : Gold);
                w.Oval(.236f*f,-.108f*f,side*.19f*f,.126f*f,.06f*f,.078f*f,Cream);
                var t = Mount(w,d.body.transform,"Wing");
                t.localPosition = new Vector3(.05f,.34f+.52f*f,.31f*side*f);
                d.wings[side < 0 ? 0 : 1] = t;
            }
            m.Oval(.033f,.34f+.38f*f,0,.582f*f,.395f*f,.45f*f,feather,14,9);
            m.Oval(.47f*f,.34f+.53f*f,0,.19f*f,.164f*f,.225f*f,feather);
            if (adult) m.Oval(-.25f*f,.34f+.67f*f,0,.31f*f,.146f*f,.31f*f,Cream);
            float y = .34f + 1.00f*f;
            m.Oval(-.26f*f,y,0,.38f*f,.395f*f,.38f*f,head,14,10);
            m.Oval(-.61f*f,y-.101f*f,0,.206f*f,.068f*f,.223f*f,Red);
            m.Oval(-.62f*f,y-.049f*f,0,.225f*f,.066f*f,.235f*f,Brass);
            if (!adult)
            {
                m.Oval(-.17f*f,y+.378f*f,0,.115f*f,.113f*f,.082f*f,Gold);
                m.Oval(-.05f*f,y+.335f*f,0,.11f*f,.082f*f,.072f*f,Gold);
            }
            foreach (int side in new[] {-1,1})
            {
                m.Oval(-.43f*f,y+.054f*f,side*.318f*f,.069f*f,.092f*f,.052f*f,Ink);
                m.Oval(-.45f*f,y+.089f*f,side*.36f*f,.021f*f,.025f*f,.018f*f,Cream,8,4);
                m.Oval(-.29f*f,y-.061f*f,side*.366f*f,.084f*f,.041f*f,.02f*f,adult ? Mint : 0xFF8549);
            }
            Mount(m,d.body.transform,"Carved duck");
        }

        Transform Mount(Shape shape, Transform parent, string label)
        {
            var obj = new GameObject(label);
            obj.transform.SetParent(parent, false);
            var mesh = new Mesh { name = label };
            mesh.SetVertices(shape.v);
            mesh.SetColors(shape.tint);
            mesh.SetTriangles(shape.tri,0);
            mesh.RecalculateNormals();
            meshes.Add(mesh);
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial = paint;
            return obj.transform;
        }

        // Flat facets and linear vertex colors for Meadow/Alpine.
        sealed class Shape
        {
            public readonly List<Vector3> v = new List<Vector3>();
            public readonly List<int> tri = new List<int>();
            public readonly List<Color> tint = new List<Color>();
            Color dye;

            void Paint(int rgb) => dye = new Color((rgb >> 16)/255f,
                (rgb >> 8 & 255)/255f,(rgb & 255)/255f).linear;

            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                for (int j = 0; j < 4; j++) tint.Add(dye);
                tri.Add(i); tri.Add(i+1); tri.Add(i+2);
                tri.Add(i); tri.Add(i+2); tri.Add(i+3);
            }

            public void Box(float x,float y,float z,float w,float h,float depth,int rgb,
                float roll = 0,float yaw = 0)
            {
                Paint(rgb);
                Vector3 p = new Vector3(x,y,z);
                Quaternion q = Quaternion.Euler(0,yaw,roll);
                Vector3 a = q * Vector3.right * (.5f*w);
                Vector3 b = q * Vector3.up * (.5f*h);
                Vector3 c = q * Vector3.forward * (.5f*depth);
                void Pair(Vector3 u,Vector3 t,Vector3 n)
                {
                    Quad(p+n-u-t,p+n+u-t,p+n+u+t,p+n-u+t);
                    Quad(p-n-u-t,p-n-u+t,p-n+u+t,p-n+u-t);
                }
                Pair(a,b,c);
                Pair(b,c,a);
                Pair(c,a,b);
            }

            public void Oval(float x,float y,float z,float rx,float ry,float rz,int rgb,
                int around = 12,int rings = 8)
            {
                Paint(rgb);
                Vector3 V(int i,int j)
                {
                    float a = i * (2*Mathf.PI/around);
                    float b = (j/(float)rings-.5f)*Mathf.PI;
                    float radius = Mathf.Cos(b);
                    return new Vector3(x+rx*radius*Mathf.Sin(a),y+ry*Mathf.Sin(b),
                        z+rz*radius*Mathf.Cos(a));
                }
                for (int j = 0; j < rings; j++)
                for (int i = 0; i < around; i++)
                    Quad(V(i,j),V(i+1,j),V(i+1,j+1),V(i,j+1));
            }
        }
    }
}

#endif
