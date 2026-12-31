using UnityEngine;

namespace Meadow.Movement
{
    public sealed partial class ExplorerRagdoll
    {
        const float BootStrike = .21f, BootEnd = .46f;
        CarryProp bootBall;
        Vector3 bootHeading;
        float bootTime;
        int bootSide, bootReturns;
        internal int BootHits { get; private set; }
        double strikeStep = -1;
        Vector3 strikeForce;
        internal Vector3 BootForce(CarryProp prop) =>
            bootBall == prop && strikeStep == Time.fixedTimeAsDouble ? strikeForce : Vector3.zero;

        bool BootReady => Grounded && !Limp && !Rising && jumpRequest <= 0 && !(Grip && Grip.PoseArms);

        // True starts a windup. Count a hit only when the impulse lands.
        internal bool TryBootKick(CarryProp ball)
        {
            if (bootBall || !BootReady || !BootTarget(ball, out bootHeading)) return false;
            bootBall = ball;
            bootReturns = ball.Returns;
            bootTime = 0;
            bootSide = Vector3.Dot(torso.Body.rotation * Vector3.right, bootHeading) < 0 ? -1 : 1;
            return true;
        }

        bool BootTarget(CarryProp ball, out Vector3 heading)
        {
            heading = Vector3.zero;
            if (!ball || !ball.isActiveAndEnabled || ball.Kind != PropKind.Ball || ball.Held ||
                !ball.Body || ball.Body.isKinematic || !ball.Shape || !ball.Shape.enabled ||
                Mathf.Abs(ball.Body.linearVelocity.y) > .9f) return false;

            var origin = torso.Body.position;
            var delta = ball.Centre - origin;
            var flat = new Vector3(delta.x, 0, delta.z);
            float distance = flat.magnitude;
            if (ball.Radius <= 0 || distance < ball.Radius || distance > ball.Radius + .80f ||
                Mathf.Abs(delta.y + HipHeight - ball.Radius) > .28f) return false;
            heading = flat / distance;
            if (Vector3.Dot(torso.Body.rotation * Vector3.forward, heading) <= 0) return false;

            // GroundContacts records past landings. Check support now, even for a sleeping ball.
            if (!Physics.Raycast(ball.Centre, Vector3.down, out var floor, ball.Radius + .05f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                floor.rigidbody || !MovementCore.Walkable(floor.normal)) return false;
            int count = Physics.RaycastNonAlloc(origin, delta.normalized, hits, delta.magnitude - ball.Radius,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; ++i)
                if (hits[i].rigidbody != ball.Body && !own.Contains(hits[i].rigidbody)) return false;
            return true;
        }

        // Turn calls this once per physics step, before it rate-limits the facing angle.
        void StepBootKick(ref Vector3 heading, float dt)
        {
            if (!bootBall) return;
            float previous = bootTime;
            bootTime += dt;
            if (!BootReady || bootTime >= BootEnd || bootBall.Returns != bootReturns || bootBall.Held)
            {
                bootBall = null;
                return;
            }

            if (previous < BootStrike && bootTime >= BootStrike)
            {
                if (!BootTarget(bootBall, out bootHeading) ||
                    Vector3.Dot(torso.Body.rotation * Vector3.forward, bootHeading) < .80f)
                {
                    bootBall = null;
                    return;
                }
                float run = Mathf.Clamp(Vector3.Dot(Velocity, bootHeading), 0, 6);
                float impulse = 39 + 3 * run;
                Vector3 applied = bootHeading * impulse + Vector3.up * 12;
                bootBall.Body.AddForce(applied, ForceMode.Impulse);
                strikeForce = applied / dt;
                strikeStep = Time.fixedTimeAsDouble;
                Recoil(-bootHeading * Mathf.Min(.32f, .35f * impulse / Profile.Mass));
                BootHits++;
            }
            heading = bootHeading;
        }

        internal void PoseBootKick(int side, bool shin, ref Quaternion pose)
        {
            if (!bootBall || side != bootSide) return;
            float swing = Mathf.SmoothStep(0, 1, (bootTime - .10f) / (BootStrike - .10f));
            float weight = Mathf.SmoothStep(0, 1, bootTime / .10f) *
                           Mathf.SmoothStep(1, 0, (bootTime - .26f) / (BootEnd - .26f));
            float pitch = shin ? Mathf.Lerp(52, 3, swing) : Mathf.Lerp(22, -58, swing);
            pose = Quaternion.Slerp(pose, Quaternion.AngleAxis(pitch, Vector3.right), weight);
        }
    }
}
