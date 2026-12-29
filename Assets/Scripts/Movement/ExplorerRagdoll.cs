using System.Collections.Generic;
using UnityEngine;

namespace Meadow.Movement
{
    /// <summary>
    /// The explorer as a floppy active ragdoll of rigid bodies: torso, head, arms and legs, and with the
    /// rigged model also forearms and shins. Joint drives move the limbs. A hidden hip spring carries the
    /// weight and a torque keeps balance. The legs swing and collide but do not balance the body on their own.
    /// </summary>
    public sealed partial class ExplorerRagdoll : MonoBehaviour
    {
        const float HipHeight = .45f, ProbeAboveHips = .43f;
        const float CoyoteTime = .1f, JumpBuffer = .12f, GripRecovery = .35f;
        const float LimpTime = 1.2f, RiseTime = .7f;
        const float StumbleAngle = 25; // Degrees of lean that the plain assist handles.
        const float StuckTime = 2.5f, HopUp = 3.5f, HopAcross = 2, HopTurn = 137;

        public MovementProfile Profile { get; private set; } = MovementProfile.Nimble();
        /// <summary>Velocity of the whole body's center of mass.</summary>
        public Vector3 Velocity { get; private set; }
        public bool Grounded { get; private set; }
        public bool Limp => limp > 0;
        public bool Rising => limp <= 0 && recovering;
        public float SlopeAngle { get; private set; }
        public float LastImpact { get; private set; }
        public float Facing { get; private set; }
        internal bool Meadow { get; set; }
        internal MeadowSound Sound;
        internal Vector3 Chest => torso.Body.transform.TransformPoint(0, .2f, 0);
        internal Vector3 Skull => head.Body.transform.TransformPoint(0, .21f, 0);
        public bool Lean { get; set; } = true;
        /// <summary>Point under the hips, interpolated for the camera.</summary>
        public Vector3 Feet => torso.Body.transform.position + Vector3.down * HipHeight;

        /// <summary>World-space horizontal input, length 0 to 1.</summary>
        public Vector3 Wish { get; set; }
        public bool Sprint { get; set; }

        sealed class Part
        {
            public Rigidbody Body;
            public Vector3 Rest;           // Pivot relative to the feet in the standing pose.
            public float Mass, Spring, Damper;
            public int Side;               // -1 left, 1 right, 0 middle.
            public bool Leg;
            public bool Lower;             // Forearm or shin.
            public Part Parent;            // The part this one hangs from.
            public ConfigurableJoint Joint;
        }

        static readonly Vector3[] Probes =
        {
            Vector3.zero, new Vector3(.2f, 0, 0), new Vector3(-.2f, 0, 0),
            new Vector3(0, 0, .2f), new Vector3(0, 0, -.2f)
        };
        readonly List<Part> parts = new List<Part>();
        readonly List<Collider> shapes = new List<Collider>();
        readonly HashSet<Rigidbody> own = new HashSet<Rigidbody>();
        readonly RaycastHit[] hits = new RaycastHit[16];
        Part torso, head;
        PhysicsMaterial skin;
        float jumpRequest, coyote, jumpLock, limp, strength = 1, grip = 1, step, stuck, hop;
        bool recovering;
        float tumble;
        int stumbleSide = 1;

        /// <summary>
        /// Builds the bodies for the rigged model, which takes the hero's place. Without that model the
        /// saved explorer meshes are split onto rigid bodies. The hero must stand unrotated at feet.
        /// </summary>
        public void Build(Transform hero, Vector3 feet)
        {
            skin = new PhysicsMaterial("Explorer")
            {
                dynamicFriction = 0, staticFriction = 0, bounciness = 0,
                frictionCombine = PhysicsMaterialCombine.Average,
                bounceCombine = PhysicsMaterialCombine.Minimum
            };

            if (!BuildRigged(hero, feet)) BuildPieces(hero, feet);

            // The parts overlap by design and must not push each other apart.
            for (int i = 0; i < shapes.Count; i++)
                for (int j = i + 1; j < shapes.Count; j++)
                    Physics.IgnoreCollision(shapes[i], shapes[j]);
            torso.Body.gameObject.AddComponent<HardHit>().Owner = this;
            head.Body.gameObject.AddComponent<HardHit>().Owner = this;
            Use(Profile);
        }

        // Torso and head are the same for both models.
        void BuildTrunk(Transform hero, Vector3 feet, string[] torsoMeshes, string[] headMeshes)
        {
            torso = Add(hero, feet, "Torso", new Vector3(0, HipHeight, 0), 28, 0, torsoMeshes);
            Capsule(torso, new Vector3(0, .27f, 0), Quaternion.identity, .28f, .62f);

            head = Add(hero, feet, "Head", new Vector3(0, .97f, 0), 5, 0, headMeshes);
            var skull = head.Body.gameObject.AddComponent<SphereCollider>();
            skull.center = new Vector3(0, .23f, 0);
            skull.radius = .27f;
            Register(skull);
            Join(head, Meadow ? 116 : 90, Meadow ? 12 : 9, 35, 40, Meadow ? 24 : 30);
        }

        void BuildPieces(Transform hero, Vector3 feet)
        {
            BuildTrunk(hero, feet, new[] { "Parka", "Climbing rope" }, new[] { "Face", "Buff", "Helmet" });
            for (int side = -1; side <= 1; side += 2)
            {
                string letter = side < 0 ? "L" : "R";
                var arm = Add(hero, feet, "Arm " + letter, new Vector3(.29f * side, .88f, 0), 3.5f, side,
                    "Sleeve and hand " + letter);
                var reach = new Vector3(.19f * side, -.34f, .03f);
                Capsule(arm, reach * .5f, Quaternion.FromToRotation(Vector3.up, reach), .1f, reach.magnitude + .2f);
                Join(arm, 30, 2.5f, 150, 45, 100);

                var leg = Add(hero, feet, "Leg " + letter, new Vector3(.17f * side, HipHeight, 0), 8, side,
                    "Boot and leg " + letter);
                leg.Leg = true;
                Capsule(leg, new Vector3(.015f * side, -.23f, .02f), Quaternion.identity, .12f, .4f);
                Join(leg, 600, 28, 70, 20, 30);
            }
        }

        Part Add(Transform hero, Vector3 feet, string label, Vector3 rest, float mass, int side,
            params string[] meshes)
        {
            var item = new GameObject(label);
            item.transform.SetParent(transform, false);
            item.transform.position = feet + rest;
            foreach (var name in meshes)
            {
                var mesh = hero.Find(name);
                if (mesh) mesh.SetParent(item.transform, true);
                else Debug.LogError("Explorer part not found: " + name);
            }
            var body = item.AddComponent<Rigidbody>();
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.Continuous;
            body.solverIterations = 16;
            body.solverVelocityIterations = 8;
            body.maxDepenetrationVelocity = 3;
            body.maxAngularVelocity = 20;
            var part = new Part { Body = body, Rest = rest, Mass = mass, Side = side };
            parts.Add(part);
            own.Add(body);
            return part;
        }

        void Capsule(Part part, Vector3 center, Quaternion turn, float radius, float height)
        {
            var holder = new GameObject("Shape");
            holder.transform.SetParent(part.Body.transform, false);
            holder.transform.localPosition = center;
            holder.transform.localRotation = turn;
            var capsule = holder.AddComponent<CapsuleCollider>();
            capsule.radius = radius;
            capsule.height = height;
            Register(capsule);
        }

        void Register(Collider shape)
        {
            shape.material = skin;
            shapes.Add(shape);
        }

        void Join(Part part, float spring, float damper, float swing, float twist, float side) =>
            Join(part, torso, spring, damper, -swing, swing, twist, side);

        // All parts are unrotated here, so joint space equals local space. Unity measures the X limits
        // opposite to the part's own rotation: rotating the part by +a about X reads as -a here.
        void Join(Part part, Part parent, float spring, float damper, float low, float high, float twist, float side)
        {
            var joint = part.Body.gameObject.AddComponent<ConfigurableJoint>();
            joint.connectedBody = parent.Body;
            joint.anchor = Vector3.zero;
            joint.axis = Vector3.right;
            joint.secondaryAxis = Vector3.up;
            joint.xMotion = joint.yMotion = joint.zMotion = ConfigurableJointMotion.Locked;
            joint.angularXMotion = joint.angularYMotion = joint.angularZMotion = ConfigurableJointMotion.Limited;
            joint.lowAngularXLimit = new SoftJointLimit { limit = low };
            joint.highAngularXLimit = new SoftJointLimit { limit = high };
            joint.angularYLimit = new SoftJointLimit { limit = twist };
            joint.angularZLimit = new SoftJointLimit { limit = side };
            joint.rotationDriveMode = RotationDriveMode.Slerp;
            joint.enablePreprocessing = false;
            joint.projectionMode = JointProjectionMode.PositionAndRotation;
            if (Meadow)
            {
                // Pull a snagged limb back before the skinned mesh stretches across the opening.
                joint.projectionDistance = .065f;
                joint.projectionAngle = 30;
            }
            part.Joint = joint;
            part.Parent = parent;
            part.Spring = spring;
            part.Damper = damper;
        }

        public void Use(MovementProfile profile)
        {
            Profile = profile;
            float total = 0;
            foreach (var part in parts) total += part.Mass;
            foreach (var part in parts) part.Body.mass = part.Mass * profile.Mass / total;
        }

        public void RequestJump() => jumpRequest = JumpBuffer;

        // A missed step shifts the shoulders past the boots, even from a stationary start.
        internal void Trip()
        {
            if (recovering) return;
            Flop();
            stumbleSide *= -1;
            var axis = Quaternion.Euler(0, Facing, 0) * new Vector3(.50f, 0, .87f * stumbleSide);
            torso.Body.AddTorque(axis * 5.3f, ForceMode.VelocityChange);
            head.Body.AddForce(Vector3.Cross(axis, Vector3.up) * 1.85f, ForceMode.VelocityChange);
        }

        /// <summary>Goes fully floppy, then gets up after the body settles.</summary>
        public void Flop()
        {
            if (Meadow && recovering) return;
            bootBall = null;
            tumble = 0;
            limp = LimpTime;
            if (Sound) Sound.Effort(1.11f);
            strength = 0;
            recovering = true;
            jumpRequest = coyote = stuck = 0;
            Friction(.6f);
        }

        void Friction(float amount) => skin.dynamicFriction = skin.staticFriction = amount;

        public void Teleport(Vector3 feet, float facing)
        {
            bootBall = null;
            var turn = Quaternion.Euler(0, facing, 0);
            foreach (var part in parts)
            {
                var position = feet + turn * part.Rest;
                part.Body.position = position;
                part.Body.rotation = turn;
                part.Body.transform.SetPositionAndRotation(position, turn);
                part.Body.linearVelocity = Vector3.zero;
                part.Body.angularVelocity = Vector3.zero;
            }
            Physics.SyncTransforms();
            Facing = facing;
            Velocity = Vector3.zero;
            Grounded = false;
            recovering = false;
            jumpRequest = coyote = jumpLock = limp = LastImpact = step = stuck = 0;
            strength = grip = 1;
            Friction(0);
        }

        void FixedUpdate()
        {
            if (torso == null) return;
            float dt = Time.fixedDeltaTime, gravity = -Physics.gravity.y;
            if (Rigged) Reattach();
            float mass = 0;
            var momentum = Vector3.zero;
            foreach (var part in parts)
            {
                mass += part.Body.mass;
                momentum += part.Body.linearVelocity * part.Body.mass;
            }
            var velocity = Velocity = momentum / mass;

            if (Meadow) StayOnPasture(velocity);
            bool wasGrounded = Grounded;
            jumpLock -= dt;
            jumpRequest -= dt;
            grip = Mathf.MoveTowards(grip, 1, dt / GripRecovery);
            if (limp > 0)
            {
                tumble += dt;
                limp -= dt;
                // Stay down while still sliding or tumbling.
                if (limp <= 0 && velocity.magnitude > 1.5f && (!Meadow || tumble < 1.88f)) limp = .1f;
            }
            else strength = Mathf.MoveTowards(strength, 1, dt / RiseTime);

            Grounded = false;
            SlopeAngle = 0;
            var normal = Vector3.up;
            float height = 0, follow = 0;
            if (jumpLock <= 0 && Probe(out float groundY, out normal))
            {
                height = torso.Body.position.y + ProbeAboveHips - groundY;
                follow = MovementCore.FollowSpeed(velocity, normal);
                float reach = MovementCore.RideHeight + (wasGrounded ? MovementCore.SnapDistance : .02f);
                Grounded = height <= reach && (wasGrounded || velocity.y - follow <= .1f);
                if (Grounded) SlopeAngle = Mathf.Acos(Mathf.Clamp(normal.y, -1, 1)) * Mathf.Rad2Deg;
            }
            bool walkable = Grounded && MovementCore.Walkable(normal);
            if (walkable && !wasGrounded && limp <= 0)
            {
                LastImpact = Mathf.Max(0, follow - velocity.y);
                grip = MovementCore.LandingGrip(LastImpact);
                if (Sound) Sound.Land(LastImpact);
                if (LastImpact > Profile.FlopSpeed) Flop();
            }
            if (limp <= 0 && !recovering && Vector3.Angle(torso.Body.transform.up, Vector3.up) > 75) Flop();

            var push = Vector3.zero;
            if (limp <= 0)
            {
                if (recovering && walkable && height > MovementCore.RideHeight - .1f &&
                    Vector3.Angle(torso.Body.transform.up, Vector3.up) < 30)
                {
                    recovering = false;
                    Friction(0);
                }
                Unstick(velocity, dt);
                coyote = walkable && !recovering ? CoyoteTime : coyote - dt;
                if (jumpRequest > 0 && coyote > 0)
                {
                    var kick = Vector3.up * (MovementCore.JumpSpeed(Profile.JumpHeight, gravity) - velocity.y);
                    foreach (var part in parts) part.Body.AddForce(kick, ForceMode.VelocityChange);
                    jumpRequest = coyote = 0;
                    jumpLock = .15f;
                    if (Sound) Sound.Effort(1.04f);
                    Grounded = false;
                }
                else if (walkable)
                {
                    var command = Grip && Grip.Active ? Wish * Grip.Pace : Wish;
                    if (Grip && Grip.State == MeadowGrip.Phase.Reaching && command.sqrMagnitude < .01f)
                        command = Grip.Approach;
                    push = MovementCore.GroundAcceleration(velocity, command, Sprint, normal, Profile, grip, gravity, dt);
                    // Settle the boots into slopes instead of carrying their downhill side in midair.
                    float sole = Meadow ? .018f + .042f * Mathf.InverseLerp(6, 28, SlopeAngle) : 0;
                    float lift = MovementCore.SpringAcceleration(height + sole + (Grip ? Grip.Crouch : 0), torso.Body.linearVelocity.y, follow);
                    // Rising from the ground is capped so the spring does not launch the body.
                    lift = gravity + Mathf.Min(lift, recovering ? 10 : 60);
                    torso.Body.AddForce((push + Vector3.up * lift) * (mass * strength), ForceMode.Force);
                }
                else
                {
                    Grounded = false;
                    var drift = MovementCore.AirAcceleration(velocity, Wish, Profile, dt);
                    torso.Body.AddForce(drift * (mass * strength), ForceMode.Force);
                }
                Turn(velocity, dt);
                Balance(push);
            }
            MoveLimbs(velocity, dt);
        }

        // The authored terrain ends at the water and the back ridge. Brake uphill before
        // the last triangle, preserving both tangential motion and the body's angular momentum.
        void StayOnPasture(Vector3 velocity)
        {
            var at = torso.Body.position;
            float Resist(float edge, float speed) =>
                edge <= 0 ? 0 : Mathf.Min(58, 21 * edge + Mathf.Max(0, speed) * 4.8f);
            float x = Resist(-15.6f - at.x, -velocity.x) - Resist(at.x - 15.6f, velocity.x);
            float z = Resist(-10.5f - at.z, -velocity.z) - Resist(at.z - 11.6f, velocity.z);
            if (x == 0 && z == 0) return;
            var brake = new Vector3(x, 0, z);
            foreach (var part in parts) part.Body.AddForce(brake, ForceMode.Acceleration);
        }

        // Draped over a rock or wedged under branches, the legs find no ground to push up from.
        // After lying still for a while, hop free. Each try goes a different way unless the player steers.
        void Unstick(Vector3 velocity, float dt)
        {
            stuck = recovering && velocity.sqrMagnitude < .25f ? stuck + dt : 0;
            if (stuck < (Meadow ? 1f : StuckTime)) return;
            stuck = 0;
            hop += HopTurn;
            var across = Wish.sqrMagnitude > .01f ? Wish.normalized : Quaternion.Euler(0, hop, 0) * Vector3.forward;
            var kick = Vector3.up * HopUp + across * HopAcross;
            foreach (var part in parts) part.Body.AddForce(kick, ForceMode.VelocityChange);
            jumpLock = .3f;
        }

        void Turn(Vector3 velocity, float dt)
        {
            // Face the input while pressing, the travel direction while coasting.
            var heading = Grip && Grip.Active ? Grip.Heading : Wish;
            StepBootKick(ref heading, dt);
            if (heading.sqrMagnitude <= .01f)
            {
                heading = new Vector3(velocity.x, 0, velocity.z);
                if (heading.sqrMagnitude < .25f) return;
            }
            float target = Mathf.Atan2(heading.x, heading.z) * Mathf.Rad2Deg;
            Facing = Mathf.MoveTowardsAngle(Facing, target, Profile.TurnRate * dt);
        }

        // Turns the torso upright and toward the facing direction, leaning into the effort.
        void Balance(Vector3 push)
        {
            var tilt = Lean && Grounded
                ? Vector3.ClampMagnitude(new Vector3(push.x, 0, push.z) * Profile.LeanPerAcceleration, 14)
                : Vector3.zero;
            if (Grip && Grip.PoseArms)
                tilt = tilt * .55f + Grip.Heading * Grip.Effort;
            var lean = tilt.sqrMagnitude > .0001f
                ? Quaternion.AngleAxis(tilt.magnitude, Vector3.Cross(Vector3.up, tilt.normalized))
                : Quaternion.identity;
            var error = lean * Quaternion.Euler(0, Facing, 0) * Quaternion.Inverse(torso.Body.rotation);
            error.ToAngleAxis(out float angle, out Vector3 axis);
            if (angle > 180) angle -= 360;
            if (float.IsNaN(axis.x) || float.IsInfinity(axis.x)) return;
            // Past a stumble the assist grows, so running over rough ground does not turn the explorer over.
            // Not while getting up, where the large angle would fling the body.
            float inclination = Meadow ? Vector3.Angle(torso.Body.rotation * Vector3.up, Vector3.up) : Mathf.Abs(angle);
            float firm = recovering || !Grounded ? 1 : 1 + Mathf.Max(0, inclination - StumbleAngle) / 10;
            var turn = axis * (angle * Mathf.Deg2Rad * Profile.UprightSpring * firm) -
                       torso.Body.angularVelocity * (Profile.UprightDamping * Mathf.Sqrt(firm));
            torso.Body.AddTorque(turn * (strength * (Grounded ? 1 : .4f)), ForceMode.Acceleration);
        }

        // Stepping, arm swing and air flail are joint targets. Physics decides what the limbs really do.
        void MoveLimbs(Vector3 velocity, float dt)
        {
            float speed = new Vector2(velocity.x, velocity.z).magnitude;
            float swing = Grounded && speed > .2f ? Mathf.Min(42, speed * 8) : 0;
            if (swing > 0)
            {
                float stride = (Meadow ? 2.55f : 1.8f) * Mathf.Sin(Mathf.Max(swing, 8) * Mathf.Deg2Rad);
                // Without a speed-dependent cap even a walk hits the sprint cadence.
                float cadence = Meadow ? Mathf.Lerp(1.35f, 2.48f, Mathf.InverseLerp(.5f, 6.16f, speed)) : 3.5f;
                cadence = Mathf.Min(cadence, speed / stride);
                int previous = Mathf.FloorToInt(step / Mathf.PI + .16f);
                step += dt * cadence * 2 * Mathf.PI;
                if (Sound && Mathf.FloorToInt(step / Mathf.PI + .16f) != previous)
                    Sound.Step(speed, previous % 2 == 0 ? -1 : 1);
            }
            PoseGrips();
            float cycle = Mathf.Sin(step) * swing;
            float drive = Mathf.Lerp(Meadow ? .055f : .12f, 1, strength) * Profile.Stiffness;
            foreach (var part in parts)
            {
                if (!part.Joint) continue;
                var pose = Quaternion.identity;
                if (part.Lower && !Limp)
                {
                    // Knees fold while their leg swings forward, elbows fold with speed. Both fold in the air.
                    float bend;
                    if (!Grounded) bend = part.Leg ? 45 : 35;
                    else if (!part.Leg) bend = Mathf.Clamp(speed * 10, 12, 65); // Never stiff-armed.
                    else bend = swing > 0 ? 6 + Mathf.Max(0, -part.Side * Mathf.Cos(step)) * swing * 1.4f : Meadow ? 9 : 0;
                    // Positive X folds a shin backward, negative X folds a forearm forward.
                    pose = Quaternion.AngleAxis(part.Leg ? bend : -bend, Vector3.right);
                }
                else if (part.Side != 0 && !Limp)
                {
                    float forward, outward = 0;
                    if (!Grounded)
                    {
                        forward = part.Leg ? -part.Side * 18 : 20;
                        if (!part.Leg) outward = 70;
                    }
                    else
                    {
                        forward = -part.Side * cycle * (part.Leg ? 1 : -.8f);
                        if (!part.Leg) outward = Mathf.Min(20, speed * 3);
                        if (Meadow && part.Leg) forward += 5;
                        else if (Meadow) outward += Mathf.Abs(cycle) * .17f;
                    }
                    // Negative X swings a hanging limb forward. Positive Z raises the right arm.
                    pose = Quaternion.AngleAxis(part.Side * outward, Vector3.forward) *
                           Quaternion.AngleAxis(-forward, Vector3.right);
                }
                bool grasp = Grip && Grip.PoseArms && !part.Leg && part.Side != 0 && !Limp;
                var hand = grasp ? hands[part.Side > 0 ? 1 : 0] : null;
                if (hand != null) pose = part.Lower ? hand.LowerPose : hand.UpperPose;
                if (part.Leg) PoseBootKick(part.Side, part.Lower, ref pose);
                part.Joint.targetRotation = Quaternion.Inverse(pose);
                part.Joint.slerpDrive = new JointDrive
                {
                    positionSpring = hand != null ? (part.Lower ? 66 : 172) : part.Spring * drive,
                    positionDamper = hand != null ? (part.Lower ? 3.4f : 8) : part.Damper * Mathf.Sqrt(drive),
                    maximumForce = 10000
                };
            }
        }

        // Averages five rays under the hips so one mesh facet does not jerk the body.
        bool Probe(out float groundY, out Vector3 normal)
        {
            groundY = 0;
            normal = Vector3.zero;
            var origin = torso.Body.position + Vector3.up * ProbeAboveHips;
            float length = MovementCore.RideHeight + MovementCore.SnapDistance + .25f;
            float center = float.NaN;
            int count = 0;
            foreach (var offset in Probes)
            {
                int found = Physics.RaycastNonAlloc(origin + offset, Vector3.down, hits, length,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                int best = -1;
                for (int i = 0; i < found; i++)
                    if (!own.Contains(hits[i].rigidbody) && (best < 0 || hits[i].distance < hits[best].distance))
                        best = i;
                if (best < 0) continue;
                float y = hits[best].point.y;
                if (float.IsNaN(center)) center = y;
                else if (Mathf.Abs(y - center) > .35f) continue; // A rock face or ledge, not this surface.
                groundY += y;
                normal += hits[best].normal;
                count++;
            }
            if (count == 0) return false;
            groundY /= count;
            normal.Normalize();
            return true;
        }

        // Crashing into something with the torso or head knocks the explorer over. Running must never do it.
        sealed class HardHit : MonoBehaviour
        {
            public ExplorerRagdoll Owner;

            void OnCollisionEnter(Collision collision)
            {
                if (Owner.limp > 0 || Owner.own.Contains(collision.rigidbody)) return;
                // Only the speed into the surface counts, so brushing past a tree or rock is not a crash.
                float into = Mathf.Abs(Vector3.Dot(collision.relativeVelocity, collision.GetContact(0).normal));
                if (into > Owner.Profile.HitSpeed) Owner.Flop();
            }
        }
    }
}
