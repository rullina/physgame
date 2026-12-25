using UnityEngine;

namespace Meadow.Catapult
{
    /// <summary>
    /// The catapult's physics, with no scene dependencies. A counterweight falls on the short end of a rigid
    /// arm and the explorer leaves the long end. Speed comes from energy conservation: what the counterweight
    /// gives up, minus what lifting the explorer costs, becomes motion of both. No friction or air.
    /// Angles are degrees in the vertical plane of the aim: 0 points forward, 90 up.
    /// </summary>
    public static class CatapultCore
    {
        public const float LongArm = 4.9f, ShortArm = 1.4f, RestAngle = 215;
        public const float BasketMass = 100, StoneMass = 150, ArmMass = 20;
        /// <summary>The explorer's center of mass sits this far above the end of the arm.</summary>
        public const float SeatHeight = .55f;
        public const int MaxStones = 6;
        public const float MinRelease = 30, MaxRelease = 60, ReleaseStep = 5, MaxAim = 30;

        public static readonly Vector3 Pivot = new Vector3(0, 2.9f, 8);

        public static float Counterweight(int stones) => BasketMass + StoneMass * stones;

        /// <summary>Speed of the explorer leaving the arm, or 0 if the counterweight cannot swing it there.</summary>
        public static float LaunchSpeed(int stones, float release, float mass, float gravity)
        {
            float weight = Counterweight(stones);
            // Height the counterweight loses per meter of arm, over the swing from rest to release.
            float swing = Mathf.Sin((release + 90) * Mathf.Deg2Rad) - Mathf.Sin(RestAngle * Mathf.Deg2Rad);
            float energy = gravity * swing * (weight * ShortArm - mass * LongArm);
            if (energy <= 0) return 0;
            float ratio = ShortArm / LongArm;
            return Mathf.Sqrt(2 * energy / (mass + ArmMass + weight * ratio * ratio));
        }

        public static Vector3 Forward(float aim) =>
            new Vector3(Mathf.Sin(aim * Mathf.Deg2Rad), 0, Mathf.Cos(aim * Mathf.Deg2Rad));

        static Vector3 Around(float angle, float aim, float radius) =>
            Forward(aim) * (radius * Mathf.Cos(angle * Mathf.Deg2Rad)) +
            Vector3.up * (radius * Mathf.Sin(angle * Mathf.Deg2Rad));

        public static Vector3 Tip(float angle, float aim) => Pivot + Around(angle, aim, LongArm);

        public static Vector3 ShortEnd(float angle, float aim) => Pivot - Around(angle, aim, ShortArm);

        /// <summary>Center of mass at the moment of release.</summary>
        public static Vector3 ReleasePoint(float release, float aim) =>
            Tip(release + 90, aim) + Vector3.up * SeatHeight;

        public static Vector3 LaunchVelocity(float release, float aim, float speed) =>
            Forward(aim) * (speed * Mathf.Cos(release * Mathf.Deg2Rad)) +
            Vector3.up * (speed * Mathf.Sin(release * Mathf.Deg2Rad));

        public static Vector3 Flight(Vector3 start, Vector3 velocity, float time, float gravity) =>
            start + velocity * time + Vector3.down * (.5f * gravity * time * time);

        /// <summary>The arm speeds up evenly and lets go when its end moves at the launch speed.</summary>
        public static float SwingTime(float release, float speed) =>
            2 * (RestAngle - release - 90) * Mathf.Deg2Rad * LongArm / speed;

        public static float SwingAngle(float release, float speed, float time)
        {
            float part = Mathf.Clamp01(time / SwingTime(release, speed));
            return Mathf.Lerp(RestAngle, release + 90, part * part);
        }
    }
}
