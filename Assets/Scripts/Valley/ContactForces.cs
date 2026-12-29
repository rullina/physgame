using UnityEngine;

namespace Meadow.Movement
{
    [DisallowMultipleComponent, RequireComponent(typeof(CarryProp), typeof(Rigidbody))]
    [DefaultExecutionOrder(1000)] // Sample after MeadowGrip and MeadowPair, before simulation.
    internal sealed class ContactForces : MonoBehaviour
    {
        struct Reading
        {
            internal Vector3 Support, Friction, Actor, Up;
            internal Collider Floor;
        }

        CarryProp prop;
        Rigidbody body;
        Reading step, rest;
        Vector3 before, applied, plane, reportedFriction;
        float massOverDt;
        int returns;
        bool touched, singlePlane;

        bool Dynamic => !body.isKinematic && body.detectCollisions;

        // Update can run zero or many times per physics step. Reading never consumes it.
        Reading Latest
        {
            get
            {
                if (!isActiveAndEnabled || !prop || !Dynamic || returns != prop.Returns) return default;
                if (!touched && rest.Floor && body.IsSleeping() && rest.Floor.enabled &&
                    rest.Floor.gameObject.activeInHierarchy) return rest;
                return step;
            }
        }

        internal Vector3 Support => Latest.Support;
        internal Vector3 Friction => Latest.Friction;
        internal Vector3 Actor => Latest.Actor;
        internal Vector3 Normal => Latest.Up.normalized;
        internal bool Supported => Latest.Up.sqrMagnitude > 1e-10f;

        void Awake()
        {
            prop = GetComponent<CarryProp>();
            body = GetComponent<Rigidbody>();
        }

        void OnEnable()
        {
            // A late attachment has no measured rest sample. Request one solver pass.
            if (Dynamic && body.IsSleeping()) body.WakeUp();
        }

        void OnDisable() => Clear();

        internal void Clear()
        {
            step = rest = default;
            touched = singlePlane = false;
            returns = prop ? prop.Returns : 0;
        }

        void FixedUpdate()
        {
            if (!Dynamic) { Clear(); return; }
            if (returns != prop.Returns) Clear();

            // Stay stops during sleep, including the transition step. Never retain a shove.
            if (touched)
            {
                rest = step;
                rest.Actor = Vector3.zero;
            }
            else if (!body.IsSleeping()) rest = default;
            step = default;
            touched = false;
            plane = reportedFriction = Vector3.zero;
            singlePlane = !prop.Held && !body.IsSleeping() && body.linearDamping == 0f &&
                body.constraints == RigidbodyConstraints.None;
            if (!singlePlane) return;
            before = body.linearVelocity;
            massOverDt = body.mass / Time.fixedDeltaTime;
            applied = body.GetAccumulatedForce(Time.fixedDeltaTime);
            if (body.useGravity) applied += body.mass * Physics.gravity;
        }

        void OnCollisionEnter(Collision collision) => Collect(collision);
        void OnCollisionStay(Collision collision) => Collect(collision);

        void OnCollisionExit(Collision collision)
        {
            if (rest.Floor == collision.collider) rest = default;
        }

        void Collect(Collision collision)
        {
            if (!isActiveAndEnabled || !Dynamic || collision.contactCount == 0) return;

            // Unity 6000.7 flips the normal for the receiver, but neither impulse.
            // The strongest signed projection orients the WHOLE pair, including shear.
            Vector3 impulse = collision.impulse;
            Vector3 normalImpulse = Vector3.zero;
            Vector3 up = Vector3.zero;
            float strongest = 0f;
            for (int i = 0; i < collision.contactCount; ++i)
            {
                var point = collision.GetContact(i);
                var n = point.normal;
                float signed = Vector3.Dot(collision.contactCount == 1 ? impulse : point.impulse, n);
                if (signed == 0f) continue;
                if (Mathf.Abs(signed) > Mathf.Abs(strongest)) strongest = signed;
                var load = Mathf.Abs(signed) * n;
                normalImpulse += load;
                if (n.y > .001f) up += load;
                if (plane.sqrMagnitude == 0f) plane = n;
                else if (Vector3.Dot(plane, n) < .99999f) singlePlane = false;
            }
            if (strongest == 0f) return; // Speculative overlap without a solver impulse.
            if (strongest < 0f) impulse = -impulse;
            touched = true;
            var other = collision.rigidbody;
            if (other && other.GetComponentInParent<ExplorerRagdoll>())
            {
                singlePlane = false;
                step.Friction = reportedFriction; // An actor can arrive after the ground.
                step.Actor += impulse / Time.fixedDeltaTime;
                return;
            }

            step.Support += normalImpulse / Time.fixedDeltaTime;
            reportedFriction += (impulse - normalImpulse) / Time.fixedDeltaTime;
            step.Friction = reportedFriction;
            if (up.sqrMagnitude > 0f)
            {
                step.Up += up;
                step.Floor = collision.collider;
            }

            // PhysX may report normal impulses only. Resolve the missing tangent from
            // momentum only for one free, undamped plane with no competing actor.
            if (singlePlane && step.Friction.sqrMagnitude <= 1e-10f * step.Support.sqrMagnitude)
            {
                var residual = (body.linearVelocity - before) * massOverDt - applied - step.Support;
                if (Mathf.Abs(Vector3.Dot(residual, plane)) <= .001f * step.Support.magnitude)
                    step.Friction = Vector3.ProjectOnPlane(residual, plane);
            }
        }
    }
}
