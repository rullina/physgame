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
        internal float Effort => Active ? 7 * (1 - lift) - 11 * extension : 14 * FollowThrough;
        public float Crouch => Active ? Mathf.Lerp(.115f, .024f, lift) : 0;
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

        ExplorerRagdoll hero;
        OrbitCamera orbit;
        Collider pasture;
        CarryProp candidate, separating;
        readonly RaycastHit[] hits = new RaycastHit[32];
        float stateTime, holdYaw, lift, separateTime, extension;
        bool releasePending, padPrompt;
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
                if (!prop || prop.Held || prop == separating) continue;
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
            if (!hero) return;
            var keys = orbit.Keys;
            var mouse = orbit.Pointer;
            var pad = orbit.Pad;
            bool grabPad = pad != null && pad.buttonWest.wasPressedThisFrame;
            bool grabKey = keys != null && keys.eKey.wasPressedThisFrame;
            if (grabKey || grabPad)
            {
                padPrompt = grabPad;
                if (Active) Drop();
                else if (!hero.Rising && !hero.Limp) BeginReach(Nearest());
            }
            if (State == Phase.Free) { candidate = Nearest(); return; }
            if (hero.Limp || hero.Rising) { Drop(); return; }
            if (State != Phase.Carrying) return;
            bool press = (mouse != null && mouse.leftButton.wasPressedThisFrame) ||
                         (pad != null && pad.rightShoulder.wasPressedThisFrame);
            bool release = (mouse != null && mouse.leftButton.wasReleasedThisFrame) ||
                           (pad != null && pad.rightShoulder.wasReleasedThisFrame);
            if (press) { Charging = true; Charge = 0; }
            if (Charging) Charge = Mathf.Clamp01(Charge + Time.deltaTime / .72f);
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
                Approach = flat.magnitude > Item.Radius + .26f ? flat.normalized * .53f : Vector3.zero;
                if (stateTime > 1.25f || flat.magnitude > 1.80f) { Drop(); return; }
                float left = Vector3.Distance(hero.Palm(-1), Contact(-1));
                float right = Vector3.Distance(hero.Palm(1), Contact(1));
                if (stateTime < .11f || (Mathf.Min(left, right) > .22f && flat.magnitude > Item.Radius + .29f)) return;
                Item.Held = true;
                hero.PropContacts(Item.Shape, false);
                LastReachTime = stateTime;
                Grabs++;
                State = Phase.Carrying;
                stateTime = 0;
            }

            Approach = Vector3.zero;
            holdYaw = Mathf.MoveTowardsAngle(holdYaw, orbit.Yaw, 205 * dt);
            Heading = Quaternion.Euler(0, holdYaw, 0) * Vector3.forward;
            lift = Mathf.MoveTowards(lift, 1, dt * 3.7f);
            extension = Mathf.MoveTowards(extension, Charging ? Charge : 0, dt * 5);
            var rb = Item.Body;
            var radius = Mathf.Clamp(Item.Radius, .10f, .55f);
            float sag = Mathf.Clamp01((rb.mass - 6) / 74);
            var centre = hero.PhysicalChest + Vector3.up * (.185f - sag * .24f + extension * .245f);
            centre += Heading * (.285f + radius - .055f * extension);
            var error = centre - Item.Centre;
            var speedError = hero.Velocity - rb.linearVelocity;
            if (releasePending)
            {
                Throw();
                return;
            }
            var acceleration = error * Mathf.Lerp(78, 145, lift) + speedError * 19 - Physics.gravity;
            rb.AddForce(Vector3.ClampMagnitude(acceleration * rb.mass, 1400), ForceMode.Force);
            rb.AddTorque(Vector3.ClampMagnitude(-rb.angularVelocity * 10, 45), ForceMode.Acceleration);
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
            var point = Item.Shape.ClosestPoint(probe);
            return point + (probe - point).normalized * .018f;
        }

        void Throw()
        {
            var prop = Item;
            float elevation = Mathf.Clamp((8 - orbit.AimPitch) * 2.8f, -32, 52);
            if (Mathf.Abs(elevation) < 2.5f) elevation = 0;
            var aim = Quaternion.Euler(-elevation, orbit.Yaw, 0) * Vector3.forward;
            float speed = Mathf.Lerp(4.8f, 10.6f, Mathf.SmoothStep(0, 1, Charge)) *
                          Mathf.Sqrt(6 / Mathf.Max(3, prop.Body.mass));
            LastCarrier = hero.Velocity;
            LastAim = aim;
            LastCharge = Charge;
            LastLaunch = LastCarrier + aim * speed;
            LastThrown = prop;
            Throws++;
            learned++;
            FollowThrough = 1;
            ShoulderTime = .73f;
            Release();
            prop.Body.AddForce(LastLaunch - prop.Body.linearVelocity, ForceMode.VelocityChange);
            prop.Body.angularVelocity = Vector3.Cross(aim, Vector3.up) * (1.6f + 2.4f * LastCharge);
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
            if (!hero || learned >= 3 || State == Phase.Reaching ||
                (State == Phase.Free && (!candidate || hero.Limp || hero.Rising))) return;
            prompt ??= new GUIStyle(GUI.skin.label)
            {
                font = Resources.Load<Font>("Fonts/Barlow-Medium"), alignment = TextAnchor.LowerCenter
            };
            prompt.fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * .026f), 16, 46);
            string text = State == Phase.Free ? (padPrompt ? "X   Pick up" : "E   Pick up") :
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
