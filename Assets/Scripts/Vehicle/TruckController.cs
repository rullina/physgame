using System.Collections.Generic;
using UnityEngine;

namespace Meadow.Vehicle
{
    /// <summary>
    /// A drivable pickup on four ray wheels. Each wheel is a spring and damper for the weight and a
    /// tyre with one grip budget for driving, braking and cornering. Origin: on the ground, midway
    /// between the axles. +Z forward, +Y up. Everything is built when the scene starts.
    ///
    /// Deliberate assists, all mild:
    /// - tyre forces act RollAssist above the ground, so cornering tips the truck less;
    /// - anti-roll bars share load between the two wheels of an axle;
    /// - in the air a weak torque levels the truck for the landing;
    /// - steering lock narrows with speed, and a resting truck holds itself like a hill-hold.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TruckController : MonoBehaviour
    {
        public const float WheelRadius = .52f, Track = 1.76f, Wheelbase = 2.7f;
        public const float Mass = 1400;

        const float Sag = .19f, Bump = .12f;           // Spring travel below and above the rest height.
        const float RayTop = .93f;                     // Ray start height in truck space.
        const float StepHeight = .35f;                 // Higher ground than this is a wall, not road.
        const float Damping = 2900, AntiRoll = 7000;   // N s/m and N/m.
        const float MaxLoad = 26000;
        const float DriveForce = 6000, TopLimit = 23;  // N, m/s where the engine gives nothing.
        const float ReverseForce = 4500, ReverseLimit = 7.5f;
        const float FrontBrake = 3600, RearBrake = 2300, EngineBrake = 160;
        const float RollingResistance = .015f, AirDrag = 1.1f;
        const float FrontGrip = 1, RearGrip = 1.1f, SlideGrip = .7f;
        const float SideResponse = .45f;               // Share of the side slip removed per step.
        const float HoldRate = 12;                     // Stiffness of a resting tyre, 1/s.
        const float FullLock = 34, Cornering = 8, SteerRate = 90, ReturnRate = 150;
        const float RollAssist = .2f, AirLevel = 2.5f;
        const float LightBody = 80;                    // Lighter bodies do not carry a wheel.

        static readonly float[] Fan = { 0, .22f, -.22f, .42f, -.42f };

        [SerializeField] bool externalControl;
        [SerializeField] Color sprayColor = new Color(.93f, .96f, 1f, .9f);

        public Rigidbody Body { get; private set; }
        public IReadOnlyList<TruckWheel> Wheels => wheels;
        /// <summary>Signed speed along the nose, m/s.</summary>
        public float Speed { get; private set; }
        public float SteerAngle { get; private set; }
        public float Throttle { get; private set; }
        public bool Handbrake { get; private set; }
        /// <summary>Resting tyres are holding the truck still.</summary>
        public bool Holding { get; private set; }
        public int GroundedWheels { get; private set; }
        /// <summary>On its side or roof. RightTruck puts it back.</summary>
        public bool Tipped => Body && (Body.rotation * Vector3.up).y < .4f;
        /// <summary>True when a scene drives from code: the truck's own input, camera and hint stay off.</summary>
        public bool ExternalControl { get => externalControl; set => externalControl = value; }
        public Color SprayColor { get => sprayColor; set => sprayColor = value; }

        readonly TruckWheel[] wheels = new TruckWheel[4];
        readonly RaycastHit[] hits = new RaycastHit[16];
        float steerInput, spring, rearSpring;
        Vector3 spawn;
        float spawnYaw;

        /// <summary>Pedals and wheel, each -1 to 1. Negative throttle brakes first, then reverses.</summary>
        public void Drive(float throttle, float steer, bool handbrake)
        {
            Throttle = Mathf.Clamp(throttle, -1, 1);
            steerInput = Mathf.Clamp(steer, -1, 1);
            Handbrake = handbrake;
        }

        void Awake()
        {
            MakeWheels();
            MakeBody();
            spawn = transform.position;
            spawnYaw = transform.eulerAngles.y;
            gameObject.AddComponent<TruckVisuals>().Build(this);
            gameObject.AddComponent<TruckSpray>().Build(this);
            gameObject.AddComponent<TruckDriver>().Build(this);
        }

        void MakeWheels()
        {
            string[] names = { "FL", "FR", "RL", "RR" };
            for (int i = 0; i < 4; i++)
                wheels[i] = new TruckWheel
                {
                    Name = names[i],
                    Front = i < 2,
                    Home = new Vector3((i % 2 == 0 ? -.5f : .5f) * Track, WheelRadius, (i < 2 ? .5f : -.5f) * Wheelbase),
                    Height = WheelRadius,
                    Normal = Vector3.up
                };
        }

        void MakeBody()
        {
            Body = gameObject.GetComponent<Rigidbody>();
            if (!Body) Body = gameObject.AddComponent<Rigidbody>();
            Body.mass = Mass;
            Body.linearDamping = 0;
            Body.angularDamping = .1f;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Body.solverIterations = 12;
            Body.solverVelocityIterations = 4;
            Body.maxDepenetrationVelocity = 3;

            var paint = Skin("Truck paint", .35f);
            var boards = Skin("Truck bed", .42f);
            var root = new GameObject("Colliders").transform;
            root.SetParent(transform, false);

            // Chassis, cab, hood and bumper.
            Box(root, paint, new Vector3(0, .75f, -.05f), new Vector3(1.05f, .36f, 4.1f));
            Box(root, paint, new Vector3(0, 1.65f, .3f), new Vector3(1.8f, 1.4f, 1.3f));
            Box(root, paint, new Vector3(0, 1.25f, 1.475f), new Vector3(1.5f, .6f, 1.05f));
            Box(root, paint, new Vector3(0, .78f, 2.06f), new Vector3(1.9f, .3f, .18f));
            // The bed: thick floor with its top at 1.10, and walls up to 1.65 around 1.70 of inner width.
            Box(root, boards, new Vector3(0, .95f, -1.275f), new Vector3(1.94f, .3f, 1.85f));
            for (int side = -1; side <= 1; side += 2)
                Box(root, boards, new Vector3(.91f * side, 1.375f, -1.275f), new Vector3(.12f, .55f, 1.85f));
            Box(root, boards, new Vector3(0, 1.375f, -2.21f), new Vector3(1.94f, .55f, .12f));
            Box(root, boards, new Vector3(0, 1.375f, -.375f), new Vector3(1.94f, .55f, .05f));
            // Wheel tubs rise into the bed over the rear wheels.
            for (int side = -1; side <= 1; side += 2)
            {
                Box(root, boards, new Vector3(.755f * side, 1.15f, -1.35f), new Vector3(.19f, .1f, .84f));
                Box(root, boards, new Vector3(.755f * side, 1.235f, -1.35f), new Vector3(.19f, .07f, .5f));
            }

            // Hard cores inside the tyres. They knock crates and posts aside and carry a truck on its side.
            foreach (var wheel in wheels)
            {
                var core = new GameObject("Core " + wheel.Name);
                core.transform.SetParent(root, false);
                var ball = core.AddComponent<SphereCollider>();
                ball.center = wheel.Home;
                ball.radius = .3f;
                ball.material = paint;
            }

            // Set by hand so mass distribution does not depend on the collision shapes.
            Body.centerOfMass = new Vector3(0, .8f, .05f);
            Body.inertiaTensor = new Vector3(2400, 2600, 900);
            Body.inertiaTensorRotation = Quaternion.identity;

            // Springs that hold the empty truck exactly at rest height on each axle.
            float weight = Mass * -Physics.gravity.y;
            float frontShare = (Body.centerOfMass.z + Wheelbase / 2) / Wheelbase;
            spring = weight * frontShare / 2 / Sag;
            rearSpring = weight * (1 - frontShare) / 2 / Sag;
        }

        static PhysicsMaterial Skin(string label, float friction) => new PhysicsMaterial(label)
        {
            dynamicFriction = friction, staticFriction = friction + .08f, bounciness = 0,
            frictionCombine = PhysicsMaterialCombine.Average, bounceCombine = PhysicsMaterialCombine.Minimum
        };

        static void Box(Transform root, PhysicsMaterial material, Vector3 center, Vector3 size)
        {
            var holder = new GameObject("Box");
            holder.transform.SetParent(root, false);
            var box = holder.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
            box.material = material;
        }

        void FixedUpdate()
        {
            if (!Body) return;
            float dt = Time.fixedDeltaTime;
            var position = Body.position;
            var rotation = Body.rotation;
            var up = rotation * Vector3.up;
            var nose = rotation * Vector3.forward;
            var velocity = Body.linearVelocity;
            Speed = Vector3.Dot(velocity, nose);

            Steer(dt);
            GroundedWheels = 0;
            foreach (var wheel in wheels) Probe(wheel, position, rotation, up);
            Suspend(up);
            Tyres(rotation, up, velocity, dt);

            Body.AddForce(-velocity * (velocity.magnitude * AirDrag));
            if (GroundedWheels == 0 && up.y > .35f)
            {
                var spin = Body.angularVelocity;
                spin -= Vector3.up * spin.y;
                Body.AddTorque(Vector3.Cross(up, Vector3.up) * AirLevel - spin * .8f, ForceMode.Acceleration);
            }
            if (position.y < -30) Teleport(spawn, spawnYaw);
        }

        void Steer(float dt)
        {
            float limit = TruckMath.SteerLimit(Mathf.Abs(Speed), FullLock, Wheelbase, Cornering);
            float target = steerInput * limit;
            // Reversing the wheel should unwind at least as quickly as letting go.
            // Only spend the part of this step after neutral on the new turn.
            if (SteerAngle * target < 0)
            {
                float unwind = Mathf.Min(dt, Mathf.Abs(SteerAngle) / ReturnRate);
                SteerAngle = Mathf.MoveTowards(SteerAngle, 0, ReturnRate * unwind);
                dt -= unwind;
            }
            float rate = Mathf.Abs(target) < Mathf.Abs(SteerAngle) ? ReturnRate : SteerRate;
            SteerAngle = Mathf.MoveTowards(SteerAngle, target, rate * dt);
            foreach (var wheel in wheels)
            {
                if (!wheel.Front) continue;
                // The inner wheel turns a little more, so both roll around one center.
                float angle = SteerAngle;
                if (Mathf.Abs(angle) > .1f)
                {
                    float radius = Wheelbase / Mathf.Tan(angle * Mathf.Deg2Rad);
                    angle = Mathf.Atan(Wheelbase / (radius - wheel.Home.x)) * Mathf.Rad2Deg;
                }
                wheel.SteerAngle = angle;
            }
        }

        // Five rays along the tyre find the height the wheel rides at, so it rolls over edges.
        void Probe(TruckWheel wheel, Vector3 position, Quaternion rotation, Vector3 up)
        {
            float free = WheelRadius - Sag;
            var heading = Quaternion.Euler(0, wheel.SteerAngle, 0) * Vector3.forward;
            float best = free;
            bool found = false;
            foreach (var along in Fan)
            {
                var local = wheel.Home + heading * along;
                local.y = RayTop;
                float rim = Mathf.Sqrt(WheelRadius * WheelRadius - along * along);
                int count = Physics.RaycastNonAlloc(position + rotation * local, -up, hits, RayTop - free + rim,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                int near = -1;
                for (int i = 0; i < count; i++)
                {
                    // Skip a ray that starts inside something, and anything too tall to roll onto:
                    // without this a wheel beside a wall would jump on top of it.
                    float high = RayTop - hits[i].distance;
                    if (hits[i].distance > 0 && high < StepHeight && Carries(hits[i]) &&
                        (near < 0 || hits[i].distance < hits[near].distance)) near = i;
                }
                if (near < 0) continue;
                float center = RayTop - hits[near].distance + rim;
                if (center <= best) continue;
                best = center;
                found = true;
                wheel.Contact = hits[near].point;
                // A wall or an edge face must not turn the spring sideways.
                wheel.Normal = Vector3.Dot(hits[near].normal, up) > .5f ? hits[near].normal : up;
                wheel.Ground = hits[near].rigidbody;
            }
            wheel.Grounded = found;
            wheel.Compression = best - free;
            wheel.Height = Mathf.Min(best, WheelRadius + Bump);
            if (found) GroundedWheels++;
            else wheel.Anchored = false;
        }

        bool Carries(RaycastHit hit)
        {
            var other = hit.rigidbody;
            if (other == null) return true;
            return other != Body && (other.isKinematic || other.mass >= LightBody);
        }

        void Suspend(Vector3 up)
        {
            foreach (var wheel in wheels)
            {
                wheel.Load = 0;
                if (!wheel.Grounded) continue;
                float closing = -Vector3.Dot(Body.GetPointVelocity(wheel.Contact) - GroundVelocity(wheel), wheel.Normal);
                float k = wheel.Front ? spring : rearSpring;
                float load = TruckMath.Suspension(wheel.Compression, closing, k, Damping);
                // Rubber bump stop near the end of the travel.
                load += Mathf.Max(0, wheel.Compression - Sag - Bump * .5f) * k * 5;
                wheel.Load = load;
            }
            for (int axle = 0; axle < 4; axle += 2)
            {
                TruckWheel left = wheels[axle], right = wheels[axle + 1];
                float push = (left.Compression - right.Compression) * AntiRoll;
                if (left.Grounded) left.Load += push;
                if (right.Grounded) right.Load -= push;
            }
            foreach (var wheel in wheels)
            {
                if (!wheel.Grounded) continue;
                wheel.Load = Mathf.Clamp(wheel.Load, 0, MaxLoad);
                Push(wheel, wheel.Normal * wheel.Load, wheel.Contact);
            }
        }

        static Vector3 GroundVelocity(TruckWheel wheel) =>
            wheel.Ground ? wheel.Ground.GetPointVelocity(wheel.Contact) : Vector3.zero;

        // The ground, when it is a body, gets the equal and opposite force.
        void Push(TruckWheel wheel, Vector3 force, Vector3 at)
        {
            Body.AddForceAtPosition(force, at);
            if (wheel.Ground && !wheel.Ground.isKinematic) wheel.Ground.AddForceAtPosition(-force, wheel.Contact);
        }

        void Tyres(Quaternion rotation, Vector3 up, Vector3 velocity, float dt)
        {
            // Pedals: pressing against the direction of travel is the brake.
            float drive = Throttle, brake = 0;
            if ((Throttle > 0 && Speed < -.6f) || (Throttle < 0 && Speed > .6f))
            {
                brake = Mathf.Abs(Throttle);
                drive = 0;
            }

            // A resting truck holds on. Pushed hard enough, the tyres slide.
            float pace = new Vector3(velocity.x, 0, velocity.z).magnitude;
            bool rest = Handbrake || Mathf.Abs(Throttle) < .05f;
            Holding = rest && GroundedWheels > 0 && pace < (Holding ? 1.2f : .45f) &&
                      Body.angularVelocity.magnitude < (Holding ? 1.2f : .5f);

            float total = 0;
            foreach (var wheel in wheels) total += wheel.Load;
            float quarter = Mass / 4;

            foreach (var wheel in wheels)
            {
                wheel.GripUse = wheel.Slip = 0;
                wheel.TyreForce = Vector3.zero;
                if (!Holding) wheel.Anchored = false;
                bool locked = Handbrake && !wheel.Front;
                if (!wheel.Grounded || total <= 0)
                {
                    // In the air a driven wheel keeps spinning up, a locked one stops.
                    wheel.SpinRate = locked ? 0 : Mathf.MoveTowards(wheel.SpinRate, drive * 30, 20 * dt);
                    continue;
                }

                var normal = wheel.Normal;
                var forward = Vector3.ProjectOnPlane(rotation * Quaternion.Euler(0, wheel.SteerAngle, 0) * Vector3.forward,
                    normal).normalized;
                var side = Vector3.Cross(normal, forward);
                var moving = Vector3.ProjectOnPlane(Body.GetPointVelocity(wheel.Contact) - GroundVelocity(wheel), normal);
                float along = Vector3.Dot(moving, forward), across = Vector3.Dot(moving, side);
                // This wheel's part of the pull of gravity along the slope.
                var downhill = Vector3.ProjectOnPlane(Physics.gravity, normal) * (Mass * wheel.Load / total);
                float grip = (wheel.Front ? FrontGrip : RearGrip) * wheel.Load;
                var force = Vector3.zero;
                float wanted = 0;
                bool spinning = false;

                if (Holding)
                {
                    if (!wheel.Anchored)
                    {
                        wheel.Anchored = true;
                        wheel.Anchor = wheel.Contact;
                    }
                    var stretch = Vector3.ProjectOnPlane(wheel.Anchor - wheel.Contact, normal);
                    force = stretch * (quarter * HoldRate * HoldRate) - moving * (quarter * 2 * HoldRate);
                    wanted = force.magnitude;
                    if (wanted > grip)
                    {
                        force *= grip / wanted;
                        wheel.Anchor = wheel.Contact + stretch * (grip / wanted); // It has slid.
                    }
                }
                else if (locked)
                {
                    // A locked tyre only drags against its motion: it cannot steer.
                    float speed = moving.magnitude;
                    wanted = speed * quarter / dt;
                    if (speed > .01f) force = -moving / speed * Mathf.Min(wanted, SlideGrip * wheel.Load);
                    wheel.Slip = speed;
                }
                else
                {
                    float pull = drive >= 0
                        ? drive * TruckMath.EngineForce(Speed, DriveForce, TopLimit)
                        : drive * TruckMath.EngineForce(Speed, ReverseForce, ReverseLimit);
                    pull *= wheel.Front ? .2f : .3f;
                    float drag = brake * (wheel.Front ? FrontBrake : RearBrake) + RollingResistance * wheel.Load +
                                 (Mathf.Abs(drive) < .05f ? EngineBrake : 0);
                    // Brakes and drag stop a wheel, they never push it backwards.
                    drag = Mathf.Min(drag, Mathf.Abs(along) * quarter / dt);
                    float longitudinal = pull - Mathf.Sign(along) * drag;
                    float lateral = -across * quarter * SideResponse / dt - Vector3.Dot(downhill, side);
                    wanted = new Vector2(longitudinal, lateral).magnitude;
                    var limited = TruckMath.FrictionCircle(longitudinal, lateral, grip);
                    force = forward * limited.x + side * limited.y;
                    spinning = wanted > grip && Mathf.Abs(pull) > 1;
                    wheel.Slip = wanted > grip ? Mathf.Abs(across) + (spinning ? 3 : brake * 2) : Mathf.Abs(across);
                }

                wheel.GripUse = grip > 0 ? Mathf.Clamp01(wanted / grip) : 0;
                wheel.TyreForce = force;
                wheel.SpinRate = locked || Holding ? 0 : along / WheelRadius + (spinning ? drive * 8 : 0);
                Push(wheel, force, wheel.Contact + up * RollAssist);
            }
        }

        /// <summary>Stands the truck on its wheels where it is, keeping the heading. Cargo stays behind.</summary>
        public void RightTruck()
        {
            var nose = Vector3.ProjectOnPlane(Body.rotation * Vector3.forward, Vector3.up);
            if (nose.sqrMagnitude < .05f) // Standing on its nose or tail.
                nose = Vector3.Cross(Body.rotation * Vector3.right, Vector3.up);
            float yaw = Mathf.Atan2(nose.x, nose.z) * Mathf.Rad2Deg;
            var middle = Body.worldCenterOfMass;
            float ground = middle.y - 1;
            int count = Physics.RaycastNonAlloc(middle + Vector3.up * 1.5f, Vector3.down, hits, 30,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            for (int i = 0; i < count; i++)
                if (hits[i].distance < nearest && Carries(hits[i]))
                {
                    nearest = hits[i].distance;
                    ground = hits[i].point.y;
                }
            Teleport(new Vector3(middle.x, ground + .7f, middle.z), yaw);
        }

        /// <summary>Places the truck origin, upright and at rest.</summary>
        public void Teleport(Vector3 position, float yaw)
        {
            var rotation = Quaternion.Euler(0, yaw, 0);
            Body.position = position;
            Body.rotation = rotation;
            transform.SetPositionAndRotation(position, rotation);
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            Physics.SyncTransforms();
            SteerAngle = Speed = 0;
            Holding = false;
            foreach (var wheel in wheels) wheel.Anchored = false;
        }
    }
}
