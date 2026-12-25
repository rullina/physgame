using UnityEngine;

namespace Meadow.Movement
{
    /// <summary>Tuning for one movement feel. Units: meters, seconds, degrees.</summary>
    public sealed class MovementProfile
    {
        public string Name;
        public float Mass, WalkSpeed, SprintSpeed;
        // Traction limits in m/s^2. Braking below the downhill pull of a slope means sliding.
        public float Acceleration, Braking, AirAcceleration;
        public float TurnRate, JumpHeight, LeanPerAcceleration;
        // Ragdoll: balance assist on the torso, joint drive scale, and the impact that knocks it over.
        public float UprightSpring, UprightDamping, Stiffness, FlopSpeed, HitSpeed;

        public static MovementProfile Nimble() => new MovementProfile
        {
            Name = "Nimble", Mass = 56, WalkSpeed = 3.4f, SprintSpeed = 6.4f,
            Acceleration = 16, Braking = 14, AirAcceleration = 3.5f,
            TurnRate = 540, JumpHeight = .9f, LeanPerAcceleration = .8f,
            UprightSpring = 350, UprightDamping = 35, Stiffness = 1, FlopSpeed = 7.5f, HitSpeed = 8.5f
        };

        public static MovementProfile Heavy() => new MovementProfile
        {
            Name = "Heavy", Mass = 80, WalkSpeed = 2.8f, SprintSpeed = 5.6f,
            Acceleration = 8, Braking = 8, AirAcceleration = 1.5f,
            TurnRate = 300, JumpHeight = .65f, LeanPerAcceleration = 1.4f,
            UprightSpring = 160, UprightDamping = 19, Stiffness = .45f, FlopSpeed = 6, HitSpeed = 7.5f
        };
    }

    /// <summary>Movement math with no scene dependencies.</summary>
    public static class MovementCore
    {
        public const float RideHeight = .9f;      // Probe origin height above the ground at rest.
        public const float SnapDistance = .3f;    // Keeps contact while running downhill.
        public const float SpringStrength = 220;  // 1/s^2
        public const float SpringDamping = 29.7f; // 2 * sqrt(strength): critical, so no bounce.
        public const float MaxSlope = 48;
        const float SlopeSpeedEffect = .5f;

        public static bool Walkable(Vector3 normal) => normal.y >= Mathf.Cos(MaxSlope * Mathf.Deg2Rad);

        /// <summary>Horizontal part of gravity along the slope, g sin(a) cos(a), pointing downhill.</summary>
        public static Vector3 SlopePull(Vector3 normal, float gravity) =>
            new Vector3(normal.x, 0, normal.z) * (normal.y * gravity);

        /// <summary>Vertical speed needed to follow the ground at this horizontal velocity.</summary>
        public static float FollowSpeed(Vector3 velocity, Vector3 normal) =>
            -(normal.x * velocity.x + normal.z * velocity.z) / Mathf.Max(.2f, normal.y);

        /// <summary>
        /// Horizontal acceleration on walkable ground. Feet supply at most the traction limit,
        /// including the part spent resisting the slope. Braking is therefore longer downhill.
        /// </summary>
        public static Vector3 GroundAcceleration(Vector3 velocity, Vector3 wish, bool sprint, Vector3 normal,
            MovementProfile profile, float grip, float gravity, float dt)
        {
            velocity.y = 0;
            var pull = SlopePull(normal, gravity);
            var target = Vector3.zero;
            float amount = Mathf.Min(1, wish.magnitude);
            if (amount > .01f)
            {
                var direction = wish.normalized;
                var downhill = new Vector3(normal.x, 0, normal.z);
                float grade = Vector3.Dot(direction, downhill); // sin(a), positive downhill
                float speed = sprint ? profile.SprintSpeed : profile.WalkSpeed;
                target = direction * (speed * amount * (1 + SlopeSpeedEffect * grade));
            }
            bool braking = amount <= .01f || Vector3.Dot(target, velocity) < 0;
            float limit = (braking ? profile.Braking : profile.Acceleration) * grip;
            var feet = Vector3.ClampMagnitude((target - velocity) / dt - pull, limit);
            return feet + pull;
        }

        /// <summary>Air steering only redirects. It never brakes a jump without input.</summary>
        public static Vector3 AirAcceleration(Vector3 velocity, Vector3 wish, MovementProfile profile, float dt)
        {
            velocity.y = 0;
            if (wish.sqrMagnitude < .0001f) return Vector3.zero;
            float speed = Mathf.Max(velocity.magnitude, profile.WalkSpeed);
            var target = Vector3.ClampMagnitude(wish, 1) * speed;
            return Vector3.ClampMagnitude((target - velocity) / dt, profile.AirAcceleration);
        }

        /// <summary>Vertical acceleration that holds the body at ride height. Replaces gravity on the ground.</summary>
        public static float SpringAcceleration(float height, float verticalSpeed, float followSpeed) =>
            Mathf.Max(-40, (RideHeight - height) * SpringStrength - (verticalSpeed - followSpeed) * SpringDamping);

        public static float JumpSpeed(float height, float gravity) => Mathf.Sqrt(2 * gravity * height);

        /// <summary>Share of traction left right after a landing with this impact speed.</summary>
        public static float LandingGrip(float impactSpeed) => 1 - Mathf.Clamp((impactSpeed - 2) * .15f, 0, .6f);
    }
}
