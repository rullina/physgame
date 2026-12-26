using UnityEngine;

namespace Meadow.Vehicle
{
    /// <summary>Truck math with no scene dependencies. Units: meters, seconds, newtons.</summary>
    public static class TruckMath
    {
        /// <summary>Spring and damper of one wheel. It can push the truck away, never pull it down.</summary>
        public static float Suspension(float compression, float closingSpeed, float spring, float damper) =>
            Mathf.Max(0, spring * compression + damper * closingSpeed);

        /// <summary>Engine pull falls off with speed and reaches zero at the limit.</summary>
        public static float EngineForce(float speed, float force, float limit)
        {
            float share = Mathf.Clamp01(Mathf.Abs(speed) / limit);
            return force * (1 - share * share);
        }

        /// <summary>
        /// A tyre has one grip budget for both directions: the forward (x) and sideways (y) force
        /// together cannot be longer than the limit, friction coefficient times load.
        /// </summary>
        public static Vector2 FrictionCircle(float forward, float side, float limit)
        {
            var force = new Vector2(forward, side);
            float length = force.magnitude;
            return length > limit ? force * (limit / length) : force;
        }

        /// <summary>
        /// Front wheel angle limit in degrees. Full lock when slow. Fast driving narrows it to about
        /// the angle that asks for the given cornering acceleration, so keys do not throw the truck around.
        /// </summary>
        public static float SteerLimit(float speed, float fullLock, float wheelbase, float cornering)
        {
            float squared = Mathf.Max(1, speed * speed);
            float needed = Mathf.Atan(wheelbase * cornering / squared) * Mathf.Rad2Deg;
            return Mathf.Min(fullLock, needed + 2);
        }
    }
}
