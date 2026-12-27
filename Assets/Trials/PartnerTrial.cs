#if PHYSGAME_TRIALS
using Meadow.Demo;
using Meadow.Movement;
using Meadow.Ui;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Physgame.Trials
{
    // Override the walking arm targets after ExplorerRagdoll has applied its normal pose.
    [DefaultExecutionOrder(220)]
    public sealed class PartnerTrial : MonoBehaviour
    {
        sealed class Hand
        {
            public readonly ConfigurableJoint shoulder, elbow;
            public readonly Rigidbody body;
            readonly Vector3 palm, rest;

            public Hand(ExplorerRagdoll person, string side)
            {
                shoulder = person.transform.Find("Arm " + side).GetComponent<ConfigurableJoint>();
                elbow = person.transform.Find("Forearm " + side).GetComponent<ConfigurableJoint>();
                body = elbow.GetComponent<Rigidbody>();
                // The distal sphere of the rig's forearm capsule covers the palm.
                var shape = body.GetComponentInChildren<CapsuleCollider>();
                palm = shape.transform.localPosition + shape.transform.localRotation * Vector3.up *
                    (shape.height * .5f - shape.radius);
                rest = elbow.connectedAnchor + palm;
            }

            public Vector3 Base => shoulder.connectedBody.position +
                shoulder.connectedBody.rotation * shoulder.connectedAnchor;
            public Vector3 Tip => body.position + body.rotation * palm;
            public Vector3 Display => body.transform.TransformPoint(palm);

            static bool Stretched(ConfigurableJoint joint)
            {
                var expected = joint.connectedBody.position + joint.connectedBody.rotation * joint.connectedAnchor;
                return (joint.GetComponent<Rigidbody>().position - expected).sqrMagnitude > .15f * .15f;
            }

            public bool Unsafe => Stretched(shoulder) || Stretched(elbow);

            public void Offer(Vector3 target)
            {
                var local = Quaternion.Inverse(shoulder.connectedBody.rotation) * (target - Base);
                if (local.sqrMagnitude < .001f) return;
                var rotation = Quaternion.FromToRotation(rest, local);
                shoulder.targetRotation = Quaternion.Inverse(Quaternion.RotateTowards(Quaternion.identity, rotation, 110));
                shoulder.slerpDrive = new JointDrive { positionSpring = 72, positionDamper = 5, maximumForce = 48 };
                elbow.targetRotation = Quaternion.identity;
                elbow.slerpDrive = new JointDrive { positionSpring = 29, positionDamper = 2, maximumForce = 20 };
            }
        }

        ExplorerRagdoll one, two;
        MeadowMovementTest stock;
        BoxDemo demo;
        OrbitCamera orbit;
        Camera view;
        MeshCollider ground;
        Hand[] first, second;
        Hand a, b;
        ConfigurableJoint grip;
        readonly RaycastHit[] hits = new RaycastHit[32];
        bool ready, solo, wantA, wantB, blocked, help = true;
        bool restoreStock, restoreDemo, restoreOrbit;
        float yaw, pitch = 24, distance, strain, messageUntil;
        Vector3 center;
        string message;
        static readonly Color Mint = new Color(.39f, 1, .92f);
        internal DuoLink Link;
        internal bool Holding => grip != null;
        internal bool Blocked => blocked;

        void Start()
        {
            stock = FindAnyObjectByType<MeadowMovementTest>();
            demo = FindAnyObjectByType<BoxDemo>();
            one = FindAnyObjectByType<ExplorerRagdoll>();
            view = Camera.main;
            if (view) orbit = view.GetComponent<OrbitCamera>();
            ground = GameObject.Find("Pasture")?.GetComponent<MeshCollider>();
            if (!stock || !one || !one.Rigged || !view || !ground || !demo || !orbit)
            {
                Debug.LogError("Partner trial needs the running Meadow scene with a rigged explorer.");
                enabled = false;
                return;
            }

            var feet = Spawn(.71f);
            var stand = new GameObject("Partner paint");
            stand.transform.position = feet;
            stand.AddComponent<MeshRenderer>().sharedMaterial =
                one.GetComponentInChildren<SkinnedMeshRenderer>(true).sharedMaterial;
            two = new GameObject("Partner").AddComponent<ExplorerRagdoll>();
            two.Build(stand.transform, feet);
            Destroy(stand);
            two.NextExplorer();
            two.NextOutfit();
            first = new[] { new Hand(one, "L"), new Hand(one, "R") };
            second = new[] { new Hand(two, "L"), new Hand(two, "R") };

            restoreStock = stock.enabled;
            restoreOrbit = orbit.enabled;
            restoreDemo = demo.gameObject.activeSelf;
            stock.enabled = false;
            orbit.enabled = false;
            demo.gameObject.SetActive(false);
            ready = true;
            Restart();
            if (Link) Link.Attach(one, two);
        }

        Vector3 Spawn(float x)
        {
            var ray = new Ray(new Vector3(x, 20, .2f), Vector3.down);
            return ground.Raycast(ray, out var hit, 40) ? hit.point + Vector3.up * .025f : one.Feet + Vector3.right * x;
        }

        void Restart()
        {
            if (Link) Link.ResetGuest();
            StopInput();
            one.Teleport(Spawn(-.71f), 0);
            two.Teleport(Spawn(.71f), 0);
            blocked = false;
            yaw = distance = messageUntil = 0;
            pitch = 24;
            center = (one.Feet + two.Feet) * .5f + Vector3.up * .72f;
        }

        void StopInput()
        {
            Drop(true);
            wantA = wantB = false;
            one.Wish = two.Wish = Vector3.zero;
            one.Sprint = two.Sprint = false;
        }

        static bool AcceptInput(bool focused)
        {
#if TRIAL_CHECK
            // DeckCheck queues a virtual keyboard while the proof player runs in the background.
            if (InputSystem.settings.backgroundBehavior == InputSettings.BackgroundBehavior.IgnoreFocus) return true;
#endif
            return focused;
        }

        void OnApplicationFocus(bool focused)
        {
            if (ready && !Link && !AcceptInput(focused)) StopInput();
        }

        static bool Outside(Vector3 p) => p.y < -2.8f || Mathf.Abs(p.x) > 18.5f || p.z < -13.5f || p.z > 17;

        static int Axis(bool positive, bool negative) => (positive ? 1 : 0) - (negative ? 1 : 0);

        void Update()
        {
            if (!ready) return;
            var k = Keyboard.current;
            if (Link)
            {
                if (!Link.Playing)
                {
                    if (grip || wantA || wantB) StopInput();
                    one.Wish = two.Wish = Vector3.zero;
                    one.Sprint = two.Sprint = false;
                    return;
                }
                if (Link.Host && (Outside(one.Feet) || Outside(two.Feet) ||
                    (Application.isFocused && k != null && k.rKey.wasPressedThisFrame))) Restart();
                if (Application.isFocused)
                {
                    if (k != null && k.hKey.wasPressedThisFrame) help = !help;
                    Orbit();
                }
                Link.Play(yaw, out wantA, out wantB);
                if (Link.Host && (!wantA || !wantB) && (grip || blocked)) Drop(false);
                return;
            }
            if (Outside(one.Feet) || Outside(two.Feet) || (k != null && k.rKey.wasPressedThisFrame))
            {
                Restart();
                return;
            }
            if (k == null || !AcceptInput(Application.isFocused)) { StopInput(); return; }
            if (k.hKey.wasPressedThisFrame) help = !help;
            if (k.pKey.wasPressedThisFrame)
            {
                solo = !solo;
                Restart();
                return;
            }
            Orbit();
            var turn = Quaternion.Euler(0, yaw, 0);
            one.Wish = turn * new Vector3(Axis(k.dKey.isPressed, k.aKey.isPressed), 0,
                Axis(k.wKey.isPressed, k.sKey.isPressed)).normalized;
            one.Sprint = k.leftShiftKey.isPressed;
            if (k.spaceKey.wasPressedThisFrame) one.RequestJump();
            if (k.qKey.wasPressedThisFrame) one.Flop();
            wantA = k.eKey.isPressed;
            wantB = solo || k.oKey.isPressed;
            if (solo)
            {
                // A live helper follows at walking speed, then braces. No position playback.
                var offset = one.Feet - two.Feet;
                offset.y = 0;
                two.Wish = grip ? Vector3.zero : offset.normalized * Mathf.Clamp01((offset.magnitude - 1.17f) * 1.6f);
                two.Sprint = false;
            }
            else
            {
                two.Wish = turn * new Vector3(Axis(k.lKey.isPressed, k.jKey.isPressed), 0,
                    Axis(k.iKey.isPressed, k.kKey.isPressed)).normalized;
                two.Sprint = k.rightShiftKey.isPressed;
                if (k.mKey.wasPressedThisFrame) two.RequestJump();
            }
            if (k.uKey.wasPressedThisFrame) two.Flop();
            if ((!wantA || !wantB) && (grip || blocked)) Drop(false);
        }

        void Orbit()
        {
            var mouse = Mouse.current;
            if (mouse == null || !mouse.rightButton.isPressed) return;
            var delta = mouse.delta.ReadValue();
            yaw += delta.x * .15f;
            pitch = Mathf.Clamp(pitch - delta.y * .15f, 15, 70);
        }

        void SelectHands()
        {
            float best = a == null ? float.PositiveInfinity : (a.Base - b.Base).sqrMagnitude - .08f;
            foreach (var left in first)
                foreach (var right in second)
                {
                    float score = (left.Base - right.Base).sqrMagnitude;
                    if (score >= best) continue;
                    best = score;
                    a = left;
                    b = right;
                }
        }

        bool Clear(Vector3 start, Vector3 end)
        {
            var path = end - start;
            if (path.sqrMagnitude < .00001f) return true;
            int count = Physics.RaycastNonAlloc(start, path.normalized, hits, path.magnitude,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (count == hits.Length) return false;
            for (int i = 0; i < count; i++)
            {
                var item = hits[i].collider.transform;
                if (!item.IsChildOf(one.transform) && !item.IsChildOf(two.transform)) return false;
            }
            return true;
        }

        void Catch()
        {
            // One shared ball joint. Match the two anchors at the contact midpoint without moving a body.
            var contact = (a.Tip + b.Tip) * .5f;
            grip = a.body.gameObject.AddComponent<ConfigurableJoint>();
            grip.autoConfigureConnectedAnchor = false;
            grip.connectedBody = b.body;
            grip.anchor = Quaternion.Inverse(a.body.rotation) * (contact - a.body.position);
            grip.connectedAnchor = Quaternion.Inverse(b.body.rotation) * (contact - b.body.position);
            grip.xMotion = grip.yMotion = grip.zMotion = ConfigurableJointMotion.Limited;
            grip.linearLimit = new SoftJointLimit { limit = .025f };
            grip.angularXMotion = grip.angularYMotion = grip.angularZMotion = ConfigurableJointMotion.Free;
            grip.enableCollision = true;
            grip.enablePreprocessing = false;
            rescueGrip=false;
            strain = messageUntil = 0;
            Debug.Log("[Partner] Caught, palm distance " + Vector3.Distance(a.Tip, b.Tip).ToString("F3") + " m");
        }

        void Drop(bool wait)
        {
            blocked = wait;
            if (grip)
            {
                grip.xMotion = grip.yMotion = grip.zMotion = ConfigurableJointMotion.Free;
                Destroy(grip);
                grip = null;
                message = wait ? "SLIPPED" : "LET GO";
                messageUntil = Time.time + .85f;
                Debug.Log($"[Partner] {message}  P1 {one.Velocity:F2}  P2 {two.Velocity:F2} m/s");
            }
            a = b = null;
        }

#if TRIAL_CHECK
        int offerSteps;
#endif
        bool rescueGrip;
        internal void ClipHarness(Rigidbody first,Rigidbody second)
        {
            if(!grip || rescueGrip) return;
            grip.xMotion=grip.yMotion=grip.zMotion=ConfigurableJointMotion.Free;
            Destroy(grip);
            grip=first.gameObject.AddComponent<ConfigurableJoint>();
            grip.autoConfigureConnectedAnchor=false;
            grip.connectedBody=second;
            grip.anchor=grip.connectedAnchor=Vector3.zero;
            grip.xMotion=grip.yMotion=grip.zMotion=ConfigurableJointMotion.Limited;
            grip.linearLimit=new SoftJointLimit{limit=Vector3.Distance(first.position,second.position)+.02f};
            grip.enableCollision=true;
            rescueGrip=true;
        }
        void FixedUpdate()
        {
            if (Link && Link.ConsumeRelease()){
                wantB=false;
                if(grip || blocked) Drop(false);
                return;
            }
#if TRIAL_CHECK
            if (!wantA || !wantB || grip) offerSteps = 0;
#endif
            if (!ready || (Link && (!Link.Host || !Link.Playing)) || blocked || (!wantA && !wantB)) return;
            if ((one.Feet - two.Feet).sqrMagnitude > 5.76f)
            {
                if (grip) Drop(true);
                return;
            }
            if(grip && rescueGrip){
                strain = grip.currentForce.sqrMagnitude > 1400*1400 ? strain+Time.fixedDeltaTime : 0;
                if(strain>=.16f || !Clear(grip.transform.position,grip.connectedBody.position) ||
                    !(one.Limp ^ two.Limp)) Drop(true);
                return;
            }
            if (!grip) SelectHands();
#if TRIAL_CHECK
            if (!grip && wantA && wantB && (++offerSteps == 1 || offerSteps == 30))
                Debug.Log($"[Partner] Offer {offerSteps} focused={Application.isFocused} " +
                    $"shoulders={Vector3.Distance(a.Base, b.Base):F3} palms={Vector3.Distance(a.Tip, b.Tip):F3} " +
                    $"unsafe={a.Unsafe || b.Unsafe} clear={Clear(a.Tip, b.Tip) && Clear(a.Base, a.Tip) && Clear(b.Base, b.Tip)}");
#endif
            if (a.Unsafe || b.Unsafe || !Clear(a.Tip, b.Tip))
            {
#if TRIAL_CHECK
                if(grip)Debug.Log($"[Partner] Stretch={a.Unsafe || b.Unsafe}, blocked path={!Clear(a.Tip,b.Tip)}");
#endif
                if (grip) Drop(true);
                return;
            }
            if (wantA && !one.Limp) a.Offer(b.Base);
            if (wantB && !two.Limp) b.Offer(a.Base);
            if (!wantA || !wantB) return;
            if (!grip)
            {
                if ((a.Tip - b.Tip).sqrMagnitude <= .20f * .20f &&
                    Clear(a.Base, a.Tip) && Clear(b.Base, b.Tip)) Catch();
                return;
            }
            // Sustained overload slips. A brief landing impulse alone should not drop a friend.
            strain = grip.currentForce.sqrMagnitude > 850 * 850 ? strain + Time.fixedDeltaTime : 0;
            const float limit=.32f;
            if (strain >= .16f || (a.Tip - b.Tip).sqrMagnitude > limit * limit) {
#if TRIAL_CHECK
                Debug.Log($"[Partner] Overload={strain:F3}, gap={Vector3.Distance(a.Tip,b.Tip):F2}");
#endif
                Drop(true);
            }
        }

        // Fit each explorer's padded silhouette even when one runs toward the camera.
        float Fit(Vector3 feet, Quaternion inverse, float slope)
        {
            var v = inverse * (feet + Vector3.up * .72f - center);
            float horizontal = (Mathf.Abs(v.x) + .98f) / (slope * view.aspect * .91f);
            float safeHeight = help ? Mathf.Clamp(1 - 216f / Screen.height, .42f, .72f) : .9f;
            float vertical = (Mathf.Abs(v.y) + 1.02f) / (slope * safeHeight);
            return Mathf.Max(horizontal, vertical) - v.z;
        }

        void LateUpdate()
        {
            if (!ready) return;
            var middle = (one.Feet + two.Feet) * .5f + Vector3.up * .72f;
            center = Vector3.Lerp(center, middle, 1 - Mathf.Exp(-12 * Time.deltaTime));
            var rotation = Quaternion.Euler(pitch, yaw, 0);
            var inverse = Quaternion.Inverse(rotation);
            float slope = Mathf.Tan(view.fieldOfView * .5f * Mathf.Deg2Rad);
            float target = Mathf.Max(4.3f, Mathf.Max(Fit(one.Feet, inverse, slope), Fit(two.Feet, inverse, slope)));
            distance = Mathf.Max(target, Mathf.Lerp(distance, target, 1 - Mathf.Exp(-4 * Time.deltaTime)));
            view.transform.SetPositionAndRotation(center + rotation * Vector3.back * distance, rotation);
        }

        void Badge(ExplorerRagdoll hero, string label, Color color, float scale)
        {
            var at = view.WorldToScreenPoint(hero.Feet + Vector3.up * 1.78f);
            if (at.z <= 0) return;
            var plate = new Rect(at.x / scale - 15, (Screen.height - at.y) / scale - 11, 30, 22);
            MeadowUi.Fill(plate, MeadowUi.Ink);
            MeadowUi.Head(plate, label, 16, color, TextAnchor.MiddleCenter);
        }

        void OnGUI()
        {
            if (!ready || !help || (Link && !Link.Playing)) return;
            var matrix = GUI.matrix;
            var font = GUI.skin.font;
            float scale = MeadowUi.Begin(out float w, out float h);
            if (w < 760)
            {
                scale *= w / 760;
                w = 760;
                h = Screen.height / scale;
                GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            }
            Badge(one, "P1", MeadowUi.Amber, scale);
            Badge(two, solo ? "AI" : "P2", Mint, scale);
            if (Link)
            {
                Link.Hud(w, h, wantA, wantB, blocked);
                GUI.matrix = matrix;
                GUI.skin.font = font;
                return;
            }
            float width = Mathf.Min(w - 24, 536);
            var area = new Rect((w - width) * .5f, h - 102, width, 90);
            MeadowUi.Plate(area);
            string status = grip ? (one.Limp || two.Limp ? "PULL!" : "HOLDING") :
                Time.time < messageUntil ? message : blocked ? "RELEASE GRIP" :
                wantA && wantB ? "MOVE CLOSER" : solo ? "HOLD E TO CATCH" : "HOLD E + O TO CATCH";
            float x = area.x + 12, y = area.y + 6;
            MeadowUi.Head(new Rect(x, y, width - 24, 23), status, 19, grip ? Mint : MeadowUi.Paper);
            MeadowUi.Text(new Rect(x + 195, y + 2, width - 216, 21),
                "P  " + (solo ? "two players" : "solo") + "    R  reset    H  hide    RMB  orbit", 15,
                MeadowUi.Muted, TextAnchor.UpperRight);
            MeadowUi.Text(new Rect(x, y + 28, width - 24, 21),
                "P1     WASD    ·    Left Shift run    ·    Space jump    ·    E reach    ·    Q flop", 16, MeadowUi.Amber);
            MeadowUi.Text(new Rect(x, y + 51, width - 24, 21), solo ?
                "Helper follows and braces. Press U while holding to tow them." :
                "P2     IJKL       ·    Right Shift run   ·    M jump          ·    O reach   ·    U flop", 16, Mint);
            GUI.matrix = matrix;
            GUI.skin.font = font;
        }

        void OnDisable()
        {
            if (ready)
            {
                if (one && two) StopInput();
                if (stock) stock.enabled = restoreStock;
                if (orbit) orbit.enabled = restoreOrbit;
                if (demo) demo.gameObject.SetActive(restoreDemo);
                ready = false;
            }
            if (two)
            {
                two.gameObject.SetActive(false);
                Destroy(two.gameObject);
            }
        }
    }
}

#endif
