using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Meadow.Movement
{
    [DefaultExecutionOrder(-30)]
    public sealed class MeadowGrip : MonoBehaviour
    {
        public enum Phase { Free, Reaching, Carrying }
        public Phase State { get; private set; }
        public bool Active => State != Phase.Free && Item;
        public readonly List<CarryProp> Props = new();
        public CarryProp Item { get; private set; }
        public Vector3 Heading { get; private set; }
        public Vector3 Approach { get; private set; }
        public float Pace => Active ? Mathf.Clamp(1 / (1 + Item.Body.mass / 53), .40f, 1) : 1;
        internal float FollowThrough { get; private set; }
        internal bool PoseArms => Active || FollowThrough > 0;
        internal float ShoulderTime { get; private set; }
        internal float Effort => !Active ? 14 * FollowThrough :
            (Item.Kind == PropKind.Plank ? 44 : 7) * (1 - lift) + Strain * 8 - 11 * extension;
        public float Crouch => !Active ? 0 : Mathf.Lerp(Item.Kind == PropKind.Plank ? .231f : .115f,
            Mathf.Lerp(.024f, .126f, Strain), lift);
        float Strain => Active ? Mathf.Clamp01((Item.Body.mass - 6) / 74) : 0;
        public float Charge { get; private set; }
        public bool Charging { get; private set; }
        public int Grabs { get; private set; }
        public int Throws { get; private set; }
        public int Drops { get; private set; }
        public float LastReachTime { get; private set; }
        public Vector3 LastLaunch { get; private set; }
        public Vector3 LastCarrier { get; private set; }
        public Vector3 LastAim { get; private set; }
        public float LastCharge { get; private set; }
        public CarryProp LastThrown { get; private set; }

        internal bool KickOnly { get; set; }
        internal bool HideHint { get; set; }
        internal bool CanKick(CarryProp ball) => !Active && ball && ball != separating && !Pair.InFlight;
        internal Vector3 HandForce { get; private set; }
        internal MeadowSound Sound;
        internal MeadowPair Pair;
        internal MeadowReplay Replay;
        internal bool InReplay => Replay && Replay.Playing;
        internal bool PadPrompt => padPrompt;
        ExplorerRagdoll hero;
        OrbitCamera orbit;
        Collider pasture;
        CarryProp candidate, separating;
        readonly RaycastHit[] hits = new RaycastHit[32];
        float stateTime, holdYaw, lift, separateTime, extension;
        bool releasePending, padPrompt, resumeClick;
        float aimFade;
        Vector3 lastPace;
        public float LastTouch { get; private set; }
        internal bool ContactsIgnored(CarryProp prop) => hero.AllContactsIgnored(prop.Shape);
        GUIStyle prompt;
        int learned;
        Vector3 Right => Vector3.Cross(Vector3.up, Heading).normalized;

        internal void Initialise(ExplorerRagdoll explorer, OrbitCamera cameraRig, Collider ground)
        {
            hero = explorer;
            orbit = cameraRig;
            pasture = ground;
            hero.Grip = this;
            var kit = Resources.Load<MeadowKit>("MeadowKit");
            if (!kit || !kit.ball)
            {
                Debug.LogError("Meadow is missing its prop kit or the trail ball.");
                enabled = false;
                return;
            }
            kit.Place(Props, pasture);
        }

        internal void ResetProps()
        {
            if (Active) Drop();
            RestoreContacts();
            ShoulderTime = FollowThrough = 0;
            if (Replay) Replay.ResetClip();
            if (Pair) Pair.ResetPair();
            foreach (var prop in Props) prop.ReturnHome();
            Physics.SyncTransforms();
        }

        CarryProp Nearest()
        {
            var origin = hero.PhysicalChest;
            CarryProp best = null;
            float score = 1.40f;
            foreach (var prop in Props)
            {
                if (!prop || !prop.isActiveAndEnabled || prop.Held || prop == separating) continue;
                var near = prop.Shape.ClosestPoint(origin);
                var delta = near - origin;
                if (delta.magnitude >= score || Mathf.Abs(delta.y) > .88f) continue;
                var horizontal = Vector3.ProjectOnPlane(delta, Vector3.up);
                var forward = Quaternion.Euler(0, orbit.Yaw, 0) * Vector3.forward;
                if (horizontal.magnitude > .75f && Vector3.Dot(forward, horizontal.normalized) < -.48f) continue;
                int n = Physics.RaycastNonAlloc(origin, delta.normalized, hits, delta.magnitude - .035f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                bool behindWall = false;
                for (int i = 0; i < n; ++i)
                    if (!hits[i].rigidbody) { behindWall = true; break; }
                if (behindWall) continue;
                float cost = delta.magnitude + .09f * (1 - Vector3.Dot(forward, horizontal.normalized));
                if (cost >= score) continue;
                score = cost;
                best = prop;
            }
            return best;
        }

        void Update()
        {
            if (!hero || KickOnly || InReplay) return;
            var keys = orbit.Keys;
            var mouse = orbit.Pointer;
            var pad = orbit.Pad;
            if (keys != null && keys.escapeKey.wasPressedThisFrame)
            {
                resumeClick = true;
                releasePending = Charging = false;
                Charge = 0;
            }
            bool clicked = mouse != null && mouse.leftButton.wasPressedThisFrame;
            bool startMouse = clicked && !resumeClick;
            if (clicked) resumeClick = false;
            aimFade = Mathf.MoveTowards(aimFade, Charging ? 1 : 0, Time.deltaTime * 10);
            bool grabPad = pad != null && pad.buttonWest.wasPressedThisFrame;
            bool grabKey = keys != null && keys.eKey.wasPressedThisFrame;
            if (pad != null && (pad.leftStick.ReadValue().sqrMagnitude > .20f || pad.buttonSouth.isPressed))
                padPrompt = true;
            if (clicked || (keys != null && keys.anyKey.wasPressedThisFrame)) padPrompt = false;
            if (grabKey || grabPad)
            {
                padPrompt = grabPad;
                if (Active) Drop();
                else if (!hero.Rising && !hero.Limp) BeginReach(Nearest());
            }
            if (State == Phase.Free) { candidate = Nearest(); return; }
            if (hero.Limp || hero.Rising) { Drop(); return; }
            bool press = startMouse ||
                         (pad != null && pad.rightShoulder.wasPressedThisFrame);
            bool release = (mouse != null && mouse.leftButton.wasReleasedThisFrame) ||
                           (pad != null && pad.rightShoulder.wasReleasedThisFrame);
            if (press && !releasePending) { Charging = true; Charge = 0; }
            if (Charging && !releasePending) Charge = Mathf.Clamp01(Charge + Time.deltaTime / .72f);
            if (Charging && release) releasePending = true;
        }

        void BeginReach(CarryProp prop)
        {
            if (!prop) return;
            RestoreContacts();
            Item = prop;
            prop.Body.WakeUp();
            var dir = Vector3.ProjectOnPlane(prop.Centre - hero.PhysicalChest, Vector3.up);
            holdYaw = dir.sqrMagnitude > .0001f ? Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg : hero.Facing;
            Heading = Quaternion.Euler(0, holdYaw, 0) * Vector3.forward;
            State = Phase.Reaching;
            candidate = null;
            stateTime = lift = Charge = extension = FollowThrough = 0;
            Charging = releasePending = false;
        }

        void FixedUpdate()
        {
            HandForce = Vector3.zero;
            if (!hero) return;
            FollowThrough = Mathf.MoveTowards(FollowThrough, 0, Time.fixedDeltaTime * 3.7f);
            ShoulderTime = Mathf.MoveTowards(ShoulderTime, 0, Time.fixedDeltaTime);
            if (separating)
            {
                separateTime += Time.fixedDeltaTime;
                if (separateTime > .12f && (separateTime > .8f ||
                    Vector3.Distance(hero.PhysicalChest, separating.Centre) > separating.Radius + .40f))
                    RestoreContacts();
            }
            if (!Active) return;
            if (hero.Limp || hero.Rising) { Drop(); return; }
            float dt = Time.fixedDeltaTime;
            stateTime += dt;
            var flat = Vector3.ProjectOnPlane(Item.Centre - hero.PhysicalChest, Vector3.up);
            if (State == Phase.Reaching)
            {
                if (Item.Kind == PropKind.Plank)
                {
                    var axis = Item.Body.rotation * Vector3.right;
                    var hinge = Item.Centre + axis * Mathf.Clamp(Vector3.Dot(hero.Feet - Item.Centre, axis), -.82f, .82f);
                    flat = Vector3.ProjectOnPlane(hinge - hero.Feet, Vector3.up);
                }
                // Follow a rolling prop as it moves. Only close the grip once a glove touches.
                if (flat.sqrMagnitude > .02f)
                {
                    holdYaw = Mathf.MoveTowardsAngle(holdYaw, Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg, 240 * dt);
                    Heading = Quaternion.Euler(0, holdYaw, 0) * Vector3.forward;
                }
                float reachDistance = Item.Kind == PropKind.Plank ? .46f : Item.Radius + .13f;
                Approach = flat.normalized * Mathf.Clamp((flat.magnitude - reachDistance) * 2, 0, .58f);
                if (stateTime > 1.40f || flat.magnitude > (Item.Kind == PropKind.Plank ? 2.65f : 1.80f)) { Drop(); return; }
                float gap = Mathf.Min(DistanceToPalm(-1), DistanceToPalm(1));
                if (stateTime < .11f || gap > .096f) return;
                LastTouch = gap;
                lastPace = hero.Velocity;
                Item.Held = true;
                hero.PropContacts(Item.Shape, false);
                LastReachTime = stateTime;
                Grabs++;
                if (Sound) Sound.Grip(Item);
                State = Phase.Carrying;
                stateTime = 0;
            }

            Approach = Vector3.zero;
            holdYaw = Mathf.MoveTowardsAngle(holdYaw, orbit.Yaw, 205 * dt);
            Heading = Quaternion.Euler(0, holdYaw, 0) * Vector3.forward;
            lift = Mathf.MoveTowards(lift, 1, dt * Mathf.Lerp(3.7f, 1.6f, Strain));
            extension = Mathf.MoveTowards(extension, Charging ? Charge : 0, dt * 5);
            var rb = Item.Body;
            var radius = Mathf.Clamp(Item.Radius, .10f, .55f);
            float sag = Strain;
            var centre = hero.PhysicalChest + Vector3.up * (.185f - sag * .31f + extension * (.245f - .155f * sag));
            centre += Heading * (.285f + radius - .055f * extension + (Item.Kind == PropKind.Plank ? .075f : 0));
            if (Item.Kind == PropKind.Barrel) centre += Heading * .075f;
            if (Item.Kind == PropKind.Stone) centre += Heading * .068f;
            if (Item.Kind == PropKind.Crate) centre += Heading * .078f;
            var error = centre - Item.Centre;
            var speedError = hero.Velocity - rb.linearVelocity;
            if (releasePending && stateTime >= .22f)
            {
                Throw();
                return;
            }
            var acceleration = error * Mathf.Lerp(78, 145, lift) + speedError * 19 - Physics.gravity;
            // A light load follows the first stride. Keep the heavier props' lag.
            var push = Vector3.ProjectOnPlane((hero.Velocity - lastPace) / dt, Vector3.up);
            acceleration += Vector3.ClampMagnitude(push, 20) * (.82f * Pace * lift);
            lastPace = hero.Velocity;
            HandForce = Vector3.ClampMagnitude(acceleration * rb.mass, 1400);
            rb.AddForce(HandForce, ForceMode.Force);
            if (Item.Kind == PropKind.Ball)
                rb.AddTorque(Vector3.ClampMagnitude(-rb.angularVelocity * 10, 45), ForceMode.Acceleration);
            else Item.Steady(holdYaw);
            if (error.magnitude > 1.50f && stateTime > .35f) { Drop(); return; }

        }

        internal Vector3 Contact(int side)
        {
            if (!Item)
                return hero.PhysicalChest + Heading * .58f + Right * (.26f * side) + Vector3.up * (.16f + .12f * FollowThrough);
            var centre = Item.Centre;
            var right = Right;
            var radial = Mathf.Clamp(Item.Radius, .12f, .55f);
            // Approach the near face with palms apart. ClosestPoint follows tilted and rolling shapes.
            var probe = centre + right * (side * (radial + .06f)) - Heading * (radial + .08f);
            if (Item.Kind == PropKind.Plank)
            {
                var width = Item.Body.rotation * Vector3.right;
                if (Vector3.Dot(width, right) < 0) width = -width;
                probe = centre + width * (.32f * side) - Heading * .20f;
                if (State == Phase.Reaching)
                    probe += Vector3.up * .11f + width * Mathf.Clamp(Vector3.Dot(hero.PhysicalChest - centre, width), -.87f, .87f);
            }
            if (Item.Kind == PropKind.Stone) probe = centre + Vector3.up * .34f + right * (side * .18f) - Heading * .16f;
            if (Item.Kind == PropKind.Crate) probe = centre + right * (side * .27f) - Heading * .4f;
            var point = Item.Shape.ClosestPoint(probe);
            return point + (probe - point).normalized * .018f;
        }

        float DistanceToPalm(int side)
        {
            Vector3 at = hero.Palm(side);
            return Vector3.Distance(at, Item.Shape.ClosestPoint(at));
        }

        Vector3 LaunchHeading()
        {
            float elevation = Mathf.Clamp((8 - orbit.AimPitch) * 2.8f, -32, 52);
            if (Mathf.Abs(elevation) < 2.5f) elevation = 0;
            return Quaternion.Euler(-elevation, orbit.Yaw, 0) * Vector3.forward;
        }

        void Throw()
        {
            var prop = Item;
            var aim = LaunchHeading();
            float speed = Mathf.Lerp(4.8f, 10.6f, Mathf.SmoothStep(0, 1, Charge)) *
                          Mathf.Sqrt(6 / Mathf.Max(3, prop.Body.mass));
            bool paired = Pair && Pair.DropTogether(prop);
            LastCarrier = hero.Velocity;
            // The suspension still moves by millimetres while the boots are at rest.
            if (paired && aim.y == 0) LastCarrier = Vector3.ProjectOnPlane(LastCarrier, Vector3.up);
            LastAim = aim;
            LastCharge = Charge;
            LastLaunch = LastCarrier + aim * speed;
            LastThrown = prop;
            Throws++;
            if (Sound) Sound.Toss(prop, LastCharge);
            learned++;
            FollowThrough = 1;
            ShoulderTime = .73f;
            Release();
            prop.Body.AddForce(LastLaunch - prop.Body.linearVelocity, ForceMode.VelocityChange);
            float spin = prop.Kind == PropKind.Ball ? 1.6f + 2.4f * LastCharge : prop.Kind switch
            {
                PropKind.Barrel => 2.8f,
                PropKind.Plank => 1.4f,
                PropKind.Crate => .18f,
                _ => .05f
            };
            prop.Body.angularVelocity = paired ? Vector3.zero : Vector3.Cross(aim, Vector3.up) * spin;
            hero.Recoil(-aim * Mathf.Min(.65f, speed * prop.Body.mass / hero.Profile.Mass * .42f));
        }

        void Drop()
        {
            if (!Active) return;
            Drops++;
            Release();
        }

        void Release()
        {
            var prop = Item;
            if (prop.Held)
            {
                prop.Held = false;
                separating = prop;
                separateTime = 0;
            }
            Item = null;
            State = Phase.Free;
            Approach = Vector3.zero;
            lift = Charge = stateTime = 0;
            Charging = releasePending = false;
        }

        void RestoreContacts()
        {
            if (separating && hero) hero.PropContacts(separating.Shape, true);
            separating = null;
        }

        void OnDisable()
        {
            if (Active) Drop();
            RestoreContacts();
        }

        void OnGUI()
        {
            if (HideHint || InReplay) return;
            if (State == Phase.Carrying && aimFade > .01f && Event.current.type == EventType.Repaint)
            {
                // A bearing, never a predicted landing. It follows aim even if the camera deflects.
                var point = orbit.GetComponent<Camera>().WorldToScreenPoint(Item.Centre + LaunchHeading() * 3.4f);
                if (point.z > 0)
                {
                    float size = Mathf.Clamp(Screen.height * (.005f + .003f * Charge), 4, 14);
                    var box = new Rect(point.x - size * .5f, Screen.height - point.y - size * .5f, size, size);
                    var old = GUI.color;
                    float edge = size * .28f;
                    GUI.color = new Color(.08f,.10f,.12f, .66f * aimFade);
                    GUI.DrawTexture(new Rect(box.x - edge, box.y - edge, size + 2 * edge, size + 2 * edge),
                        Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Color.white, 0, size);
                    GUI.color = new Color(1,.98f,.85f, aimFade);
                    GUI.DrawTexture(box, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Color.white, 0, size);
                    GUI.color = old;
                }
            }
            if (!hero || (learned >= 3 && !resumeClick) || State == Phase.Reaching ||
                (State == Phase.Free && (!candidate || hero.Limp || hero.Rising))) return;
            prompt ??= new GUIStyle(GUI.skin.label)
            {
                font = Resources.Load<Font>("Fonts/Barlow-Medium"), alignment = TextAnchor.LowerCenter
            };
            prompt.fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * .026f), 16, 46);
            string text = resumeClick && !padPrompt ? "Click to resume aiming" : Charging ?
                (Charge < .99f ? "Release to throw" : "Release for a full throw") :
                State == Phase.Free ? (padPrompt ? "X   Pick up" : "E   Pick up") :
                padPrompt ? "Hold RB, release to throw     ·     X to drop" : "Hold left mouse, release to throw     ·     E to drop";
            var area = new Rect(0, Screen.height * .855f, Screen.width, Screen.height * .07f);
            prompt.normal.textColor = new Color(.05f,.06f,.08f,1);
            GUI.Label(new Rect(area.x - 1, area.y + 1, area.width, area.height), text, prompt);
            GUI.Label(new Rect(area.x + 1, area.y + 2, area.width, area.height), text, prompt);
            prompt.normal.textColor = new Color(.98f,.97f,.91f);
            GUI.Label(area,text,prompt);
        }
    }
}
