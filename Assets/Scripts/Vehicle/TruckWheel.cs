using UnityEngine;

namespace Meadow.Vehicle
{
    /// <summary>State of one wheel. Read it to draw force arrows or to explain what the truck does.</summary>
    public sealed class TruckWheel
    {
        public string Name { get; internal set; }
        /// <summary>Wheel center at rest, in truck space.</summary>
        public Vector3 Home { get; internal set; }
        public bool Front { get; internal set; }

        public bool Grounded { get; internal set; }
        /// <summary>Spring travel from fully hanging, in meters.</summary>
        public float Compression { get; internal set; }
        /// <summary>Force the ground pushes with, in newtons.</summary>
        public float Load { get; internal set; }
        /// <summary>Share of the grip budget in use, 0 to 1.</summary>
        public float GripUse { get; internal set; }
        /// <summary>Speed at which the tyre scrubs over the ground, m/s.</summary>
        public float Slip { get; internal set; }
        public Vector3 Contact { get; internal set; }
        public Vector3 Normal { get; internal set; }
        /// <summary>Force the tyre applies along the ground, in newtons.</summary>
        public Vector3 TyreForce { get; internal set; }
        /// <summary>Wheel center height in truck space, for the visuals.</summary>
        public float Height { get; internal set; }
        public float SteerAngle { get; internal set; }
        /// <summary>Rolling rate in radians per second, positive forward.</summary>
        public float SpinRate { get; internal set; }

        internal Rigidbody Ground;
        internal Vector3 Anchor;    // Where a resting tyre first gripped.
        internal bool Anchored;
    }
}
