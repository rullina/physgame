using UnityEngine;

namespace Meadow.Movement
{
    public enum PropKind { Ball, Crate, Plank, Barrel, Stone }

    [RequireComponent(typeof(Rigidbody))]
    public sealed class CarryProp : MonoBehaviour
    {
        public Rigidbody Body { get; private set; }
        public Collider Shape { get; private set; }
        public float Radius { get; private set; }
        public PropKind Kind { get; private set; }
        internal int Collisions { get; private set; }
        public int GroundContacts { get; private set; }
        public float GroundTime { get; private set; }
        public float GroundSpeed { get; private set; }
        public float GroundY { get; private set; }
        internal Vector3 GroundPoint { get; private set; }
        internal Collider LandedOn { get; private set; }
        public int Returns { get; private set; }
        public bool Held { get; internal set; }
        public Vector3 Centre => Body.worldCenterOfMass;
        public Vector3 Home { get; private set; }
        Quaternion homeTurn;
        PhysicsMaterial surface;
        internal MeadowSound Sound;
        internal float ImpactPitch = 1;
        float nextHit;
        Vector3 incoming, previous;
        float recentSpeed, lastKnock;

        public void Prepare(PropKind kind, float radius, float bounce, float friction, float rolling)
        {
            Body = GetComponent<Rigidbody>();
            Shape = GetComponentInChildren<Collider>();
            Kind = kind;
            Radius = radius;
            Home = Body.position;
            homeTurn = Body.rotation;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.collisionDetectionMode = Shape is MeshCollider
                ? CollisionDetectionMode.ContinuousSpeculative : CollisionDetectionMode.ContinuousDynamic;
            Body.linearDamping = 0;
            Body.angularDamping = rolling;
            Body.maxDepenetrationVelocity = 5;
            Body.solverIterations = 12;
            if (kind == PropKind.Plank)
            {
                // Sweep the thin box against the grass triangles. The raised nail heads and
                // uneven plank edges need a little more contact area than the timber core.
                Body.solverVelocityIterations = 6;
                // A board resting across several pasture triangles can keep rocking a few
                // millimetres across the grain. Let PhysX sleep it once that energy subsides.
                Body.sleepThreshold = .032f;
                if (Shape is BoxCollider box)
                {
                    box.size += new Vector3(0, .018f, 0);
                    box.center += Vector3.up * .004f;
                }
            }
            surface = new PhysicsMaterial(name)
            {
                bounciness = bounce,
                dynamicFriction = friction,
                staticFriction = Mathf.Min(1, friction * 1.2f),
                bounceCombine = PhysicsMaterialCombine.Maximum,
                frictionCombine = PhysicsMaterialCombine.Average
            };
            Shape.sharedMaterial = surface;
        }

        public void ReturnHome()
        {
            Returns++;
            nextHit = Time.fixedTime + .24f;
            incoming = previous = Vector3.zero;
            Body.position = Home;
            Body.rotation = homeTurn;
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            Body.WakeUp();
        }

        void FixedUpdate()
        {
            if (Held) return;
            previous = incoming;
            incoming = Body.linearVelocity + Physics.gravity * Time.fixedDeltaTime;
            recentSpeed = Mathf.Max(incoming.sqrMagnitude, previous.sqrMagnitude);
            var at = Body.position;
            if (at.y < -3.1f || Mathf.Abs(at.x) > 17.6f || at.z < -13 || at.z > 15) ReturnHome();
        }

        void OnCollisionEnter(Collision collision)
        {
            if (Held || collision.contactCount == 0) return;
            Collisions++;
            ContactSound(collision);
            if (collision.rigidbody) return;
            for (int i = 0; i < collision.contactCount; ++i)
            {
                var c = collision.GetContact(i);
                if (c.normal.y < .65f) continue;
                GroundContacts++;
                GroundTime = Time.fixedTime;
                GroundSpeed = Body.linearVelocity.y;
                GroundY = Centre.y;
                GroundPoint = c.point;
                LandedOn = collision.collider;
                break;
            }
        }

        // The swept hulls may first enter a speculative contact with no impulse.
        // Listen for the actual stop, which can arrive on a later solver step.
        void OnCollisionStay(Collision collision)
        {
            if (!Held && Shape is MeshCollider) ContactSound(collision);
        }

        void ContactSound(Collision collision)
        {
            if (!Sound || Time.fixedTime < nextHit || collision.contactCount == 0) return;
            var other = collision.rigidbody ? collision.rigidbody.GetComponent<CarryProp>() : null;
            if (other && !other.Held && Kind > other.Kind) return;
            float approach = collision.relativeVelocity.sqrMagnitude;
            var point = collision.GetContact(0);
            float impulse = collision.impulse.magnitude;
            if (!collision.rigidbody && Shape is MeshCollider)
            {
                float closing = Mathf.Max(-Vector3.Dot(point.normal, incoming), -Vector3.Dot(point.normal, previous));
                float stop = closing + Vector3.Dot(point.normal, Body.linearVelocity);
                if (recentSpeed < .64f || closing < .66f || stop < .46f) return;
                // Use the change in normal momentum if PhysX applied its impulse
                // before the overlapping-contact callback.
                if (impulse < Body.mass * .38f) impulse = Body.mass * stop;
            }
            else if (approach < .64f) return;
            // The hoop rolls across adjacent triangles. Don't replay one thud on every seam.
            if (Kind == PropKind.Barrel && Time.fixedTime - lastKnock < .40f && impulse < Body.mass * .96f) return;
            if (impulse < Mathf.Max(1.5f, Body.mass * .14f)) return;
            lastKnock = Time.fixedTime;
            Sound.Impact(this, point.point, impulse);
            nextHit = Time.fixedTime + (Kind == PropKind.Ball ? .095f : .15f);
        }

        internal void Steady(float yaw)
        {
            if (Kind == PropKind.Ball) return;
            var target = Quaternion.Euler(0, yaw, 0);
            if (Kind == PropKind.Plank && Vector3.Dot(Body.rotation * Vector3.right, target * Vector3.right) < 0)
                target *= Quaternion.Euler(0, 180, 0);
            var diff = target * Quaternion.Inverse(Body.rotation);
            diff.ToAngleAxis(out float degrees, out var axis);
            if (degrees > 180) degrees -= 360;
            var torque = axis * (Mathf.Deg2Rad * degrees * 88) - Body.angularVelocity * 15;
            if (float.IsFinite(torque.sqrMagnitude))
                Body.AddTorque(Vector3.ClampMagnitude(torque, 60), ForceMode.Acceleration);
        }

        void OnDestroy()
        {
            if (surface) Destroy(surface);
        }
    }
}
