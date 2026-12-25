using UnityEngine;

namespace Meadow.Demo
{
    /// <summary>
    /// The forces on the box during one physics step, in newtons. Nothing is scripted for the arrows:
    /// the total contact force follows from the measured change in velocity (m a = m g + push + contact),
    /// and the contact impulses say which part of it came from the explorer and which way the ground faces.
    /// </summary>
    public struct BoxForces
    {
        public Vector3 Acceleration, Weight, Push, Support, Friction;

        /// <summary>Equals mass times acceleration.</summary>
        public Vector3 Total => Weight + Push + Support + Friction;

        /// <param name="applied">Force the demo added to the box during the step.</param>
        /// <param name="bodies">Force from the explorer's body, from contact impulses.</param>
        /// <param name="surface">Contact normal of the ground and rocks, zero when the box touches neither.</param>
        public static BoxForces Split(float mass, Vector3 gravity, Vector3 before, Vector3 after, float dt,
            Vector3 applied, Vector3 bodies, Vector3 surface)
        {
            var forces = new BoxForces { Acceleration = (after - before) / dt, Weight = gravity * mass };
            var world = forces.Acceleration * mass - forces.Weight - applied - bodies;
            forces.Push = applied + bodies;
            if (surface.sqrMagnitude > .0001f)
            {
                var normal = surface.normalized;
                forces.Support = normal * Vector3.Dot(world, normal);
                forces.Friction = world - forces.Support;
            }
            return forces;
        }

        /// <summary>Evens out solver jitter. All vectors share one weight, so the sum still holds.</summary>
        public static BoxForces Blend(BoxForces from, BoxForces to, float share) => new BoxForces
        {
            Acceleration = Vector3.Lerp(from.Acceleration, to.Acceleration, share),
            Weight = to.Weight,
            Push = Vector3.Lerp(from.Push, to.Push, share),
            Support = Vector3.Lerp(from.Support, to.Support, share),
            Friction = Vector3.Lerp(from.Friction, to.Friction, share)
        };
    }
}
